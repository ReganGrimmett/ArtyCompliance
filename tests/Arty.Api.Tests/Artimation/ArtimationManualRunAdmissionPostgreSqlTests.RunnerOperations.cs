using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_original_workload_executes_observation_then_server_proven_success_and_exact_replay() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerOperationHarness.CreateAsync(f, false, false, null, ct);
        var action = await run.ObserveSuccessfulWorkflowAsync(ct);
        await using (var outside = f.OpenTenant())
        {
            Assert.Equal(ArtimationJobStates.Running, (await outside.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
            Assert.Equal(ArtimationInvocationStates.Succeeded, (await outside.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct)).State);
        }
        var completed = await run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        Assert.Equal(ArtimationJobStates.Succeeded, completed.State);
        var history = await RunnerOperationHistoryAsync(f, ct);
        await using (var restart = f.OpenTenant())
        {
            var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
            Assert.Equal(run.BindingId, attempt.WorkloadBindingId); Assert.Equal(run.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
            Assert.Equal(run.Lease.LeaseToken, attempt.LeaseToken); Assert.Equal(run.Lease.AttemptId, attempt.Id);
            Assert.Equal(run.Lease.RunnerInstanceId, attempt.RunnerInstanceId);
            var proof = Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking()
                .Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync(ct));
            Assert.Equal(attempt.Id, proof.AttemptId); Assert.Equal(run.Lease.RunnerInstanceId, proof.RunnerInstanceId);
            Assert.Equal(2, await restart.ArtimationInvocationEvents.CountAsync(ct));
            Assert.Equal(action.Request.InvocationId, (await restart.ArtimationActionInvocations.AsNoTracking().SingleAsync(ct)).Id);
        }
        var replay = await run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        Assert.Equal(completed, replay); Assert.Equal(history, await RunnerOperationHistoryAsync(f, ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var capacity = await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct);
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal(run.Lease.LeaseToken, capacity.LeaseToken);
        Assert.Equal(run.Lease.AttemptId, capacity.AttemptId); Assert.Equal(f.Target, capacity.TargetOrganizationId);
    });

    [Fact]
    public Task PostgreSql_grant_revocation_during_completion_transition_await_rolls_back_all_success_state() => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerSuccessTransitionGate();
        await using var run = await RunnerOperationHarness.CreateAsync(f, false, false, gate, ct);
        await run.ObserveSuccessfulWorkflowAsync(ct);
        var before = await RunnerOperationHistoryAsync(f, ct);
        var completion = run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        try
        {
            await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var writer = await f.ControlPlanes.OpenAsync(ct);
            var grant = await writer.Db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.AccessGrantId, ct);
            grant.IsActive = false; grant.RevokedAtUtc = DateTime.UtcNow; await writer.Db.SaveChangesAsync(ct);
            gate.Release.TrySetResult(true);
            var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => completion);
            Assert.Equal(403, denied.StatusCode);
        }
        finally { gate.Release.TrySetResult(true); if (!completion.IsCompleted) await completion; }
        Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
        await using var restart = f.OpenTenant();
        Assert.Equal(ArtimationJobStates.Running, (await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
        Assert.Empty(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync(ct));
        // No false terminal success/release: the existing reservation remains bounded for recovery.
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        Assert.Null((await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct)).ReleasedAtUtc);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_source_or_legacy_connection_revocation_waits_for_server_success_commit_then_replay_denies(bool legacy) => RunAsync(async (f, ct) =>
    {
        var gate = new RunnerSuccessSaveGate();
        await using var run = await RunnerOperationHarness.CreateAsync(f, legacy, false, gate, ct);
        await run.ObserveSuccessfulWorkflowAsync(ct);
        var completion = run.Service.CompleteAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
        Task<int>? revoke = null;
        try
        {
            await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var writer = await f.OpenConnectionAsync(legacy, ct);
            await using var mutation = writer.CreateCommand(); mutation.CommandTimeout = 15;
            mutation.CommandText = legacy
                ? "UPDATE artimation_connections SET \"Status\" = 'Disabled', \"ConcurrencyToken\" = @token WHERE \"Id\" = @id"
                : "UPDATE application_user_sync_sources SET \"ConcurrencyToken\" = @token WHERE \"Id\" = @id";
            mutation.Parameters.AddWithValue("token", Guid.NewGuid()); mutation.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId);
            revoke = mutation.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revoke.IsCompleted);
            gate.Release.TrySetResult(true);
            Assert.Equal(ArtimationJobStates.Succeeded, (await completion.WaitAsync(TimeSpan.FromSeconds(20), ct)).State);
            Assert.Equal(1, await revoke.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
        finally { gate.Release.TrySetResult(true); if (!completion.IsCompleted) await completion; }
        var history = await RunnerOperationHistoryAsync(f, ct);
        var denied = await Assert.ThrowsAsync<ArtimationDispatchException>(() => run.Service.CompleteAsync(run.Request,
            f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
        Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.dispatch.connection.source_denied", denied.Code);
        Assert.Equal(history, await RunnerOperationHistoryAsync(f, ct));
        await using var restart = f.OpenTenant();
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync(ct));
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        Assert.NotNull((await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct)).ReleasedAtUtc);
    });

    [Fact]
    public Task PostgreSql_historical_unpinned_attempt_cannot_be_inferred_from_current_workload_binding() => RunAsync(async (f, ct) =>
    {
        await using var run = await RunnerOperationHarness.CreateAsync(f, true, true, null, ct);
        var before = await RunnerOperationHistoryAsync(f, ct);
        var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => run.Service.StartAsync(run.Request,
            f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
        Assert.Equal(403, denied.StatusCode); Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
        await using var restart = f.OpenTenant();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Null(attempt.WorkloadBindingId); Assert.Null(attempt.WorkloadIdentityFingerprint);
        Assert.Equal(ArtimationAttemptStates.Dispatching, attempt.State);
    });

    private static async Task<string> RunnerOperationHistoryAsync(Fixture f, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        return ArtimationFingerprint.ComputeObject(new
        {
            Jobs = await db.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Attempts = await db.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Invocations = await db.ArtimationActionInvocations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Events = await db.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Transitions = await db.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)
        });
    }

    private sealed partial class RunnerOperationHarness : IAsyncDisposable
    {
        private readonly Fixture _fixture;
        private readonly ArtimationConnectionControlPlaneScope _central;
        internal ArtimationInvocationLease Lease { get; private set; } = null!;
        internal ArtimationRunnerLeaseRequest Envelope { get; private set; } = null!;
        internal HttpContext Request { get; } = new DefaultHttpContext();
        internal ArtimationRunnerLeaseOperationService Service { get; }
        internal RunnerOperationTenants RuntimeScopes { get; }
        internal Guid BindingId { get; private set; }
        internal string IdentityFingerprint { get; private set; } = string.Empty;
        private RunnerOperationHarness(Fixture fixture, ArtimationConnectionControlPlaneScope central, IInterceptor? gate, IArtimationConnectionControlPlaneScopeFactory? operationControls)
        {
            _fixture = fixture; _central = central;
            var registry = new ArtimationRunnerRegistryService(central.Db);
            var dispatcher = new ArtimationDispatcherTenantService(registry, new(central.Db), fixture.Authority);
            var journal = new ArtimationInvocationJournalTenantService(fixture.Authority);
            var binder = fixture.LiveScript is null ? null : new ArtimationPowerShellRuntimeBinder(fixture.OutputPolicies(), new LiveOutputSyntheticSecrets(), fixture.Authority);
            var workflow = new ArtimationWorkflowExecutionTenantService(journal, TimeProvider.System, null, binder, fixture.Authority);
            RuntimeScopes = new RunnerOperationTenants(fixture, gate);
            var operations = new ArtimationRunnerLeaseOperationAuthority(new(central.Db, registry), operationControls ?? fixture.ControlPlanes, RuntimeScopes);
            Service = new(operations, dispatcher, workflow, fixture.Authority);
        }
        internal static async Task<RunnerOperationHarness> CreateAsync(Fixture f, bool legacy, bool legacyClaim, IInterceptor? gate, CancellationToken ct, IArtimationConnectionControlPlaneScopeFactory? operationControls = null)
        {
            var central = await f.ControlPlanes.OpenAsync(ct);
            var run = new RunnerOperationHarness(f, central, gate, operationControls);
            try
            {
                var workload = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
                await SeedRunnerOperationActorAsync(f, central.Db, ct);
                ArtimationRunnerPrincipalValidator.BindRequest(run.Request, workload.Principal);
                await using var tenant = f.OpenTenant();
                var admission = await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("runner-operation-pg", legacy), f.Current, ct);
                tenant.ChangeTracker.Clear();
                var pin = await WorkloadPinAsync(f, central.Db, workload.Principal, ct);
                var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
                var claim = legacyClaim ? await dispatcher.ClaimNextAsync(tenant, f.Target, workload.Registration.RunnerInstanceId, ct)
                    : await dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct);
                Assert.NotNull(claim); Assert.Equal(admission.Job.Id, claim!.JobId);
                run.Lease = new(claim.JobId, claim.AttemptId, workload.Registration.RunnerInstanceId, claim.LeaseToken);
                run.Envelope = new(claim.LeaseToken, workload.Registration.ProtocolVersion, workload.Registration.ApplicationVersion, workload.Registration.BuildSha256);
                run.BindingId = workload.Binding.Id; run.IdentityFingerprint = pin.IdentityFingerprint;
                return run;
            }
            catch { await run.DisposeAsync(); throw; }
        }
        internal ArtimationRunnerLeaseOperationService WithEvidence(ArtimationInvocationEvidenceMaterializationService evidence) => new(
            new(new(_central.Db,new(_central.Db)),_fixture.ControlPlanes,RuntimeScopes),
            new(new(_central.Db),new(_central.Db),_fixture.Authority),
            new(new(_fixture.Authority),TimeProvider.System,null,null,_fixture.Authority),_fixture.Authority,evidence);
        internal async Task<ArtimationAdmittedAction> ObserveSuccessfulWorkflowAsync(CancellationToken ct)
        {
            var started = await Service.StartAsync(Request, _fixture.Target, Lease.JobId, Lease.AttemptId, Envelope, ct);
            Assert.Equal(ArtimationJobStates.Running, started.JobState);
            await Service.HeartbeatAsync(Request, _fixture.Target, Lease.JobId, Lease.AttemptId, Envelope, ct);
            var next = await Service.AdmitNextAsync(Request, _fixture.Target, Lease.JobId, Lease.AttemptId, Envelope, ct);
            var action = Assert.Single(next.Actions);
            var result = await Service.CompleteInvocationAsync(Request, _fixture.Target, Lease.JobId, Lease.AttemptId, Envelope,
                new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, true, "{\"result\":{\"os\":\"synthetic-pg\"}}", null, null), ct);
            Assert.Equal(ArtimationScheduleStates.Succeeded, result.Decision.State);
            return action;
        }
        public ValueTask DisposeAsync() => _central.DisposeAsync();
    }
    private sealed class RunnerOperationTenants(Fixture fixture, IInterceptor? gate) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        internal List<TenantDbContext> Created { get; } = [];
        internal bool HasSavedInvocationFence => Created.Any(db =>
        {
            try { return db.Database.CurrentTransaction is not null && db.ChangeTracker.Entries<ArtimationActionInvocation>()
                .Any(value => value.State == EntityState.Unchanged && value.Entity.State == ArtimationInvocationStates.Running); }
            catch (ObjectDisposedException) { return false; }
        });
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (targetOrganizationId != fixture.Target) throw new InvalidOperationException("Synthetic canonical Target mismatch.");
            var db = fixture.OpenTenant(gate); Created.Add(db); return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
    private static async Task SeedRunnerOperationActorAsync(Fixture f, ArtyDbContext db, CancellationToken ct)
    {
        // Add only the exact mapped security-consumption tables required by original Actor reconstruction.
        // This remains a synthetic prior-schema fixture, not full central migration/provisioning acceptance.
        var model = db.GetService<IDesignTimeModel>().Model;
        var names = new HashSet<string>(new[] { typeof(User), typeof(ArtyRole), typeof(Permission), typeof(RolePermission),
            typeof(OrganizationMembership), typeof(OrganizationRelationship), typeof(ThirdPartyAccessGrant) }
            .Select(type => model.FindEntityType(type)!.GetTableName()!), StringComparer.Ordinal);
        var operations = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel())
            .Where(value => value is CreateTableOperation table && names.Contains(table.Name) ||
                value is CreateIndexOperation index && names.Contains(index.Table)).ToArray();
        foreach (var command in db.GetService<IMigrationsSqlGenerator>().Generate(operations, model))
            await db.Database.ExecuteSqlRawAsync(command.CommandText, ct);
        var role = new ArtyRole { Name = "Synthetic original Actor", Scope = "Organization" };
        var relationship = new OrganizationRelationship { SourceOrganizationId = f.ActorOrganizationId, TargetOrganizationId = f.Target,
            RelationshipType = OrganizationRelationshipType.ProviderClient };
        db.AddRange(new User { Id = f.UserId.ToString("D"), Email = "pg-operation@example.test", DisplayName = "Synthetic original Actor", IsActive = true },
            new Organization { Id = f.ActorOrganizationId, Name = "Synthetic Provider Actor", Slug = "operation-provider-" + f.ActorOrganizationId.ToString("N") },
            role, relationship, new OrganizationMembership { UserId = f.UserId.ToString("D"), OrganizationId = f.ActorOrganizationId, RoleId = role.Id },
            new ThirdPartyAccessGrant { Id = f.AccessGrantId, UserId = f.UserId.ToString("D"), TargetOrganizationId = f.Target,
                ActorOrganizationId = f.ActorOrganizationId, OrganizationRelationshipId = relationship.Id, RoleId = role.Id,
                AccessPath = AccessPath.ProviderDelegated, Designation = AccessDesignation.Consultant });
        foreach (var name in f.Current.Permissions)
        {
            var permission = new Permission { Name = name, Module = "Artimation", Description = "Synthetic live execution authority." };
            db.AddRange(permission, new RolePermission { RoleId = role.Id, PermissionId = permission.Id });
        }
        await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
    }
    private sealed class RunnerSuccessTransitionGate : DbCommandInterceptor
    {
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            if (command.CommandText.Contains("artimation_job_transitions", StringComparison.Ordinal) &&
                eventData.Context!.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.Entity.State == ArtimationAttemptStates.Succeeded && value.State == EntityState.Modified))
            { Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct); }
            return result;
        }
    }
    private sealed class RunnerSuccessSaveGate : SaveChangesInterceptor
    {
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.Entity.State == ArtimationAttemptStates.Succeeded && value.State == EntityState.Modified))
            { Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct); }
            return result;
        }
    }
}
