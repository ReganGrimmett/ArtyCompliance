using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationNativeRunnerSignedProgramTests
{
    // Admission uses production services with a trusted human context and real
    // central role rows. Signed workload requests use actual Program middleware.
    // The Artifact publication seed and native OS observation alone are synthetic;
    // this does not claim human HTTP admission or deployed OS/storage acceptance.
    [Theory]
    [InlineData(false, "Retry", false)][InlineData(false, "Retry", true)]
    [InlineData(true, "Retry", false)][InlineData(true, "Retry", true)]
    [InlineData(false, "Rerun", false)][InlineData(false, "Rerun", true)]
    [InlineData(true, "Rerun", false)][InlineData(true, "Rerun", true)]
    public async Task Published_manual_admission_and_native_continuation_preserve_independent_immutable_lineage(
        bool legacy, string operation, bool loseOutcome)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        var prepared = await PreparePublishedManualAsync(f);
        var parent = await AdmitPublishedManualAsync(f, prepared);
        var options = Options(f);
        using var wire = new Wire(f, loseOutcome); using var transport = Transport(f, options, wire);
        var parentLease = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(parentLease);
        Assert.Equal(parent.Job.Id, parentLease.JobId);
        var originalNative = new Native(operation == "Rerun");
        var exit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(originalNative), options).RunAsync(parentLease);
        Assert.True(exit.TerminalAcknowledged); Assert.Equal(1, originalNative.Calls);
        await using var scope = f.App.Services.CreateAsyncScope();
        var admissions = scope.ServiceProvider.GetRequiredService<ArtimationRunAdmissionService>();
        await using var db = f.OpenTenant();
        var original = await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == parent.Job.Id);
        var parentSeal = ArtimationFingerprint.ComputeObject(original);
        var parentBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(v => v.Id == original.ExecutionBindingId);
        var originalBindingSeal = ArtimationFingerprint.ComputeObject(parentBinding);
        var child = await ContinueAsync(admissions, db, f.Target, original.Id, original.ConcurrencyToken, operation, prepared.Current);
        db.ChangeTracker.Clear();
        var replay = await ContinueAsync(admissions, db, f.Target, original.Id, original.ConcurrencyToken, operation, prepared.Current);
        Assert.True(replay.WasReplay); Assert.Equal(child.Job.Id, replay.Job.Id); Assert.Equal(child.AdmissionId, replay.AdmissionId);
        Assert.NotEqual(parent.Job.Id, child.Job.Id); Assert.NotEqual(original.ExecutionId, child.Job.ExecutionId);
        Assert.NotEqual(original.ExecutionBindingId, child.Job.ExecutionBindingId);
        var childBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(v => v.Id == child.Job.ExecutionBindingId);
        Assert.Equal(parentBinding.TargetOrganizationId, childBinding.TargetOrganizationId);
        Assert.Equal(parentBinding.ActorOrganizationId, childBinding.ActorOrganizationId);
        Assert.Equal(parentBinding.ArtifactDefinitionVersionId, childBinding.ArtifactDefinitionVersionId);
        Assert.Equal(parentBinding.ArtimationVersionId, childBinding.ArtimationVersionId);
        Assert.Equal(parentBinding.ConnectionVersionId, childBinding.ConnectionVersionId);
        var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(v => v.Id == child.AdmissionId);
        Assert.Equal(operation, receipt.OperationKind); Assert.Equal(original.Id, receipt.ParentJobId);
        Assert.Equal(f.Target, receipt.TargetOrganizationId);
        var childLease = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(childLease);
        Assert.Equal(child.Job.Id, childLease.JobId); Assert.NotEqual(parentLease.AttemptId, childLease.AttemptId);
        var childNative = new Native(true);
        var childExit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(childNative), options).RunAsync(childLease);
        Assert.True(childExit.TerminalAcknowledged); Assert.Equal(1, childNative.Calls); Assert.Equal(1, childNative.Disposals);
        db.ChangeTracker.Clear();
        Assert.Equal(ArtimationJobStates.Succeeded, (await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == child.Job.Id)).State);
        Assert.Equal(parentSeal, ArtimationFingerprint.ComputeObject(await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == original.Id)));
        Assert.Equal(originalBindingSeal, ArtimationFingerprint.ComputeObject(await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(v => v.Id == parentBinding.Id)));
        Assert.Equal(2, await db.ArtimationRunAdmissions.CountAsync());
        Assert.Equal(2, await db.ArtimationJobAttempts.CountAsync());
        var beforeReplay = await AdmissionHistoryAsync(f);
        var finalReplay = await ContinueAsync(admissions, db, f.Target, original.Id, original.ConcurrencyToken, operation, prepared.Current);
        Assert.True(finalReplay.WasReplay); Assert.Equal(child.Job.Id, finalReplay.Job.Id);
        Assert.Equal(beforeReplay, await AdmissionHistoryAsync(f));
        var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var capacity = await central.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync();
        Assert.Equal(2, capacity.Length); Assert.All(capacity, v => Assert.NotNull(v.ReleasedAtUtc));
    }

    [Theory]
    [InlineData(false, false)][InlineData(true, false)]
    [InlineData(false, true)][InlineData(true, true)]
    public async Task Published_manual_native_cancellation_requires_server_acknowledgment_before_capacity_release(bool legacy, bool inFlight)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        var prepared = await PreparePublishedManualAsync(f); var admitted = await AdmitPublishedManualAsync(f, prepared);
        var options = Options(f) with { HeartbeatIntervalSeconds = 5 };
        using var wire = new Wire(f, false); using var transport = Transport(f, options, wire);
        var lease = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(lease);
        Assert.Equal(admitted.Job.Id, lease.JobId);
        var completionEntered = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var completionRelease = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (inFlight) wire.BeforeCompletion = async ct => {
            completionEntered.TrySetResult(true);
            await completionRelease.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
        };
        var native = new BlockingAdmissionNative();
        if (!inFlight) await CancelPublishedAsync(f, admitted.Job.Id);
        var pending = new ArtimationRunnerLeaseLifecycle(transport, new AdmissionFactory(native), options).RunAsync(lease);
        if (inFlight)
        {
            await native.Entered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await CancelPublishedAsync(f, admitted.Job.Id);
            await completionEntered.Task.WaitAsync(TimeSpan.FromSeconds(30));
            await using var activeScope = f.App.Services.CreateAsyncScope();
            var activeCentral = activeScope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            Assert.Null((await activeCentral.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync()).ReleasedAtUtc);
            completionRelease.TrySetResult(true);
        }
        var exit = await pending.WaitAsync(TimeSpan.FromSeconds(45));
        Assert.True(exit.TerminalAcknowledged); Assert.Equal("artimation.runner.host.cancelled", exit.ReasonCode);
        Assert.Equal(inFlight ? 1 : 0, native.Calls); Assert.Equal(0, wire.Outcomes);
        if (inFlight) { Assert.True(native.SawCancellation); Assert.Equal(1, native.Disposals); }
        await using var db = f.OpenTenant();
        var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == admitted.Job.Id);
        var attempt = await db.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(ArtimationJobStates.Cancelled, job.State); Assert.Equal(ArtimationAttemptStates.Cancelled, attempt.State);
        Assert.NotNull(job.CancellationRequestedAtUtc); Assert.NotNull(job.CompletedAtUtc);
        Assert.All(await db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(), v => Assert.NotEqual("Succeeded", v.State));
        await using var scope = f.App.Services.CreateAsyncScope();
        var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        Assert.NotNull((await central.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync()).ReleasedAtUtc);
        var before = await AdmissionHistoryAsync(f);
        var late = await new ArtimationRunnerLeaseLifecycle(transport, new AdmissionFactory(native), options).RunAsync(lease);
        Assert.False(late.TerminalAcknowledged); Assert.Equal(inFlight ? 1 : 0, native.Calls);
        Assert.Equal(before, await AdmissionHistoryAsync(f));
    }

    [Theory]
    [InlineData(false, "foreign")][InlineData(true, "foreign")]
    [InlineData(false, "permission")][InlineData(true, "permission")]
    [InlineData(false, "source")][InlineData(true, "source")]
    public async Task Native_settled_manual_run_cannot_admit_continuation_with_changed_target_permission_or_source(bool legacy, string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        var prepared = await PreparePublishedManualAsync(f); var admitted = await AdmitPublishedManualAsync(f, prepared);
        var options = Options(f); using var wire = new Wire(f, false); using var transport = Transport(f, options, wire);
        var lease = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(lease);
        var executor = new Native(true);
        Assert.True((await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), options).RunAsync(lease)).TerminalAcknowledged);
        await using var scope = f.App.Services.CreateAsyncScope(); await using var db = f.OpenTenant();
        var admissions = scope.ServiceProvider.GetRequiredService<ArtimationRunAdmissionService>();
        var parent = await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == admitted.Job.Id);
        var current = prepared.Current;
        if (change == "foreign") current = current with { TargetOrganizationId = Guid.NewGuid() };
        if (change == "permission")
        {
            var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var permission = await central.Permissions.AsNoTracking().SingleAsync(v => v.Name == P.Runs.Rerun);
            central.RemoveRange(await central.RolePermissions.Where(v => v.PermissionId == permission.Id).ToArrayAsync());
            await central.SaveChangesAsync();
            current = (await ArtimationPersistedActorAuthorityReader.ReadAsync(central,
                new(current.UserId, f.Target, f.Target, null, "DirectMember", null, null)))!;
            Assert.NotNull(current); Assert.False(current.HasPermission(P.Runs.Rerun));
        }
        if (change == "source")
        {
            var connection = await db.ArtimationConnections.SingleAsync(v => v.Id == prepared.Command.ConnectionId);
            connection.Status = ArtimationConnectionStatuses.Disabled; await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        }
        var before = await AdmissionHistoryAsync(f);
        var denied = await Record.ExceptionAsync(() => ContinueAsync(admissions, db, f.Target, parent.Id, parent.ConcurrencyToken, "Rerun", current));
        Assert.NotNull(denied);
        Assert.True(denied is UnauthorizedAccessException or ArtimationRunAdmissionException or ArtimationPolicyException,
            denied.GetType().FullName + ": " + denied.Message);
        Assert.Equal(before, await AdmissionHistoryAsync(f)); Assert.Equal(1, executor.Calls);
        Assert.Equal(1, await db.ArtimationRunAdmissions.CountAsync()); Assert.Equal(1, await db.ArtimationJobAttempts.CountAsync());
    }

    private sealed record PublishedManual(ActiveSecurityContext Current, AdmitManualArtimationRunCommand Command);
    private static async Task<PublishedManual> PreparePublishedManualAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using var scope = f.App.Services.CreateAsyncScope();
        var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var role = (await central.OrganizationMemberships.AsNoTracking().SingleAsync()).RoleId;
        foreach (var name in new[] { P.Runs.View, P.Runs.Retry, P.Runs.Rerun, P.Runs.Cancel })
        {
            var permission = new Permission { Name = name, Module = "Artimation", Description = "Synthetic native admission acceptance." };
            central.AddRange(permission, new RolePermission { RoleId = role, PermissionId = permission.Id });
        }
        await central.SaveChangesAsync();
        await using var db = f.OpenTenant();
        var bootstrap = await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == f.JobId);
        await scope.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CancelAsync(db, f.Target,
            new(bootstrap.Id, bootstrap.ConcurrencyToken, f.Actor));
        db.ChangeTracker.Clear();
        var originalBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(v => v.Id == bootstrap.ExecutionBindingId);
        var recipes = new ArtimationRecipeTenantService(db);
        var created = await recipes.CreateAsync(new("native.manual", ArtimationRecipeSourceTypes.Organization, f.Target, f.Target, f.Actor));
        var graph = "{\"graphVersion\":2,\"entryNodeId\":\"root\",\"nodes\":[{\"id\":\"root\",\"type\":\"action\",\"actionType\":\"windows.system-info\",\"actionVersion\":1}]}";
        var saved = await recipes.SaveDraftAsync(new(created.Id, created.ConcurrencyToken,
            new("Native manual acceptance", null, 2, ArtimationRunnerTypes.Windows, "microsoft.graph", graph,
                ["Commercial"], ["graph.microsoft.com"]), f.Actor));
        var published = await recipes.PublishAsync(new(created.Id, saved.ConcurrencyToken, f.Actor));
        var draft = new ArtifactDefinitionDraft("Native manual evidence", null, "evidence", ArtifactRequirementLevels.Required,
            ArtifactCollectionMethods.Automatic, null, "{}", null, null, published.ArtimationDefinitionId, published.ArtimationVersionId, null, null, [], []);
        var validation = ArtifactDefinitionValidator.Validate(draft);
        Assert.True(validation.IsValid, string.Join(",", validation.Errors.Select(v => v.Code)));
        var artifact = new ArtifactDefinition { Key = "native.manual", SourceType = ArtifactDefinitionSourceTypes.Customer,
            SourceOrganizationId = f.Target, Status = "Published", CurrentPublishedVersionNumber = 1 };
        var version = new ArtifactDefinitionVersion { ArtifactDefinitionId = artifact.Id, Definition = artifact, VersionNumber = 1,
            Name = draft.Name, ArtifactType = draft.ArtifactType, RequirementLevel = draft.RequirementLevel, CollectionMethod = draft.CollectionMethod,
            ExpectedEvidenceMetadataJson = draft.ExpectedEvidenceMetadataJson, ArtimationDefinitionId = published.ArtimationDefinitionId,
            ArtimationVersionId = published.ArtimationVersionId, Fingerprint = ArtifactDefinitionFingerprint.Compute(draft), PublishedByUserId = f.Actor.UserId };
        db.AddRange(artifact, version, new ArtifactDefinitionApplicabilityRule { ArtifactDefinitionVersionId = version.Id });
        await db.SaveChangesAsync();
        var current = new ActiveSecurityContext(f.Actor.UserId!.Value, f.Target, f.Target, null, AccessPath.DirectMember, null, null,
            new HashSet<string>([P.Collection.Collect, P.Automation.View, P.Connection.View, ArtyPermissions.Artifact.View,
                P.Runs.View, P.Runs.Retry, P.Runs.Rerun, P.Runs.Cancel], StringComparer.Ordinal));
        return new(current, new(artifact.Id, version.Id, originalBinding.ConnectionId, originalBinding.ConnectionVersionId,
            null, "native-manual", MaxAttempts: 1, RetryBaseDelaySeconds: 5, TimeoutSeconds: 600));
    }
    private static async Task<ArtimationRunAdmissionResult> AdmitPublishedManualAsync(ArtimationRunnerLeaseOperationSignedFixture f, PublishedManual prepared)
    {
        await using var scope = f.App.Services.CreateAsyncScope(); await using var db = f.OpenTenant();
        var service = scope.ServiceProvider.GetRequiredService<ArtimationRunAdmissionService>();
        var admitted = await service.AdmitManualAsync(db, f.Target, prepared.Command, prepared.Current);
        db.ChangeTracker.Clear();
        var replay = await service.AdmitManualAsync(db, f.Target, prepared.Command, prepared.Current);
        Assert.True(replay.WasReplay); Assert.Equal(admitted.AdmissionId, replay.AdmissionId); Assert.Equal(admitted.Job.Id, replay.Job.Id);
        return admitted;
    }
    private static Task<ArtimationRunAdmissionResult> ContinueAsync(ArtimationRunAdmissionService service, TenantDbContext db,
        Guid target, Guid job, Guid token, string operation, ActiveSecurityContext current) => operation == "Retry"
        ? service.AdmitRetryAsync(db, target, new(job, token, "native-continuation"), current)
        : service.AdmitRerunAsync(db, target, new(job, token, "native-continuation"), current);
    private static async Task CancelPublishedAsync(ArtimationRunnerLeaseOperationSignedFixture f, Guid jobId)
    {
        await using var scope = f.App.Services.CreateAsyncScope(); await using var db = f.OpenTenant();
        var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == jobId);
        await scope.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CancelAsync(db, f.Target, new(job.Id, job.ConcurrencyToken, f.Actor));
    }
    private static async Task<string> AdmissionHistoryAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using var db = f.OpenTenant();
        return ArtimationFingerprint.ComputeObject(new {
            Runtime = await f.SnapshotAsync(),
            Bindings = await db.ArtimationExecutionBindings.AsNoTracking().OrderBy(v => v.Id).ToArrayAsync(),
            Receipts = await db.ArtimationRunAdmissions.AsNoTracking().OrderBy(v => v.Id).ToArrayAsync(),
            Audits = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(v => v.Id).ToArrayAsync() });
    }
    private sealed class AdmissionFactory(IArtimationNativeAttemptExecutor executor) : IArtimationNativeAttemptExecutorFactory
    {
        public Task<IArtimationNativeAttemptExecutor> CreateAsync(Arty.Infrastructure.Artimation.Runner.ArtimationRunnerClaimControl lease,
            CancellationToken cancellationToken = default) => Task.FromResult(executor);
    }
    private sealed class BlockingAdmissionNative : IArtimationNativeAttemptExecutor
    {
        internal int Calls, Disposals; internal bool SawCancellation;
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
        {
            Calls++; Entered.TrySetResult(true);
            try { await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken); throw new InvalidOperationException("Native work must be cancelled."); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { SawCancellation = true; throw; }
        }
        public ValueTask DisposeAsync() { Disposals++; return ValueTask.CompletedTask; }
    }
}