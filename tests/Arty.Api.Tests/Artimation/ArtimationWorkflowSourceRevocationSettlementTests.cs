using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationWorkflowSourceRevocationSettlementTests
{
    [Theory]
    [InlineData("source-token")]
    [InlineData("source-version")]
    [InlineData("source-disabled")]
    [InlineData("idp-disabled")]
    [InlineData("idp-issuer")]
    [InlineData("idp-tenant")]
    [InlineData("organization-disabled")]
    [InlineData("anchor-disabled")]
    [InlineData("anchor-version")]
    public async Task Failed_workflow_completion_returns_its_durable_receipt_after_source_revocation(string change)
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var version = await f.PublishAsync();
        var (service, lease) = await SeedWorkflowAsync(f, version, f.Authority);
        var action = Assert.Single((await service.AdmitNextAsync(f.Db, f.Target, lease)).Actions);
        await f.RevokeAsync(change);
        var failure = new ArtimationNativeActionResult(action.Request.InvocationId,
            action.Request.InvocationConcurrencyToken, false, "{}", "collection.failed", "Synthetic collection failed.");

        var completion = await service.CompleteAsync(f.Db, f.Target, lease, failure);

        Assert.Equal(ArtimationInvocationStates.Failed, completion.Receipt.State);
        Assert.Equal(ArtimationScheduleStates.Failed, completion.Decision.State);
        Assert.Equal("artimation.workflow.execution.connection.source_denied", completion.Decision.ReasonCode);
        Assert.Empty(completion.Decision.Actions);
        Assert.Empty(completion.Decision.Reviews);
        Assert.Equal(0, completion.Decision.ActiveInvocationCount);
        Assert.False(f.Db.ChangeTracker.HasChanges());
        await using var restarted = f.Open();
        var persisted = await restarted.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        Assert.Equal(completion.Receipt.OutcomeFingerprint, persisted.OutcomeFingerprint);
        Assert.Equal(ArtimationInvocationStates.Failed, persisted.State);
        Assert.Equal(2, await restarted.ArtimationInvocationEvents.CountAsync());
        Assert.Empty(await restarted.ArtimationHumanReviewRequests.ToArrayAsync());

        // A lost completion response can be replayed despite the same revoked source.
        var replay = await service.CompleteAsync(f.Db, f.Target, lease, failure);
        Assert.Equal(completion.Receipt.OutcomeFingerprint, replay.Receipt.OutcomeFingerprint);
        Assert.Equal(2, await restarted.ArtimationInvocationEvents.CountAsync());
        var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            service.AdmitNextAsync(f.Db, f.Target, lease));
        Assert.Equal(409, denied.StatusCode);
        Assert.Equal("artimation.workflow.execution.connection.source_denied", denied.Code);
        Assert.Equal(1, await restarted.ArtimationActionInvocations.CountAsync());
    }

    [Fact]
    public async Task Failed_completion_preserves_receipt_and_waits_during_a_transient_authority_outage()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var version = await f.PublishAsync();
        var authority = new OutageAuthority(f.Authority);
        var (service, lease) = await SeedWorkflowAsync(f, version, authority);
        var action = Assert.Single((await service.AdmitNextAsync(f.Db, f.Target, lease)).Actions);
        authority.IsUnavailable = true;

        var completion = await service.CompleteAsync(f.Db, f.Target, lease,
            new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken,
                false, "{}", "collection.failed", "Synthetic collection failed."));

        Assert.Equal(ArtimationInvocationStates.Failed, completion.Receipt.State);
        Assert.Equal(ArtimationScheduleStates.Waiting, completion.Decision.State);
        Assert.Equal("artimation.workflow.execution.connection.source_unavailable", completion.Decision.ReasonCode);
        Assert.Empty(completion.Decision.Actions);
        Assert.Empty(completion.Decision.Reviews);
        Assert.Equal(ArtimationJobStates.Running, (await f.Db.ArtimationJobs.AsNoTracking().SingleAsync()).State);
        var unavailable = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            service.AdmitNextAsync(f.Db, f.Target, lease));
        Assert.Equal(503, unavailable.StatusCode);
        Assert.Equal("artimation.workflow.execution.connection.source_unavailable", unavailable.Code);
        Assert.Equal(1, await f.Db.ArtimationActionInvocations.CountAsync());
        Assert.Empty(await f.Db.ArtimationHumanReviewRequests.ToArrayAsync());
        authority.IsUnavailable = false;
        Assert.Equal(ArtimationScheduleStates.Failed, (await service.PlanAsync(f.Db, f.Target, lease)).State);
    }

    [Fact]
    public async Task Revocation_does_not_let_a_foreign_target_settle_the_invocation()
    {
        await using var f = await ArtimationApprovedSourceFixture.CreateAsync();
        var version = await f.PublishAsync();
        var (service, lease) = await SeedWorkflowAsync(f, version, f.Authority);
        var action = Assert.Single((await service.AdmitNextAsync(f.Db, f.Target, lease)).Actions);
        await f.RevokeAsync("source-disabled");

        var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            service.CompleteAsync(f.Db, f.ForeignTarget, lease,
                new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken,
                    false, "{}", "collection.failed", "Synthetic collection failed.")));

        Assert.Equal(404, denied.StatusCode);
        Assert.Equal(ArtimationInvocationStates.Running,
            (await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
        Assert.Equal(1, await f.Db.ArtimationInvocationEvents.CountAsync());
    }

    private static async Task<(ArtimationWorkflowExecutionTenantService Service, ArtimationInvocationLease Lease)>
        SeedWorkflowAsync(ArtimationApprovedSourceFixture f, ArtimationConnectionVersionDescriptor version,
            IArtimationConnectionExecutionAuthority authority)
    {
        var clock = new FixedClock(DateTimeOffset.UtcNow);
        var now = clock.GetUtcNow().UtcDateTime;
        var compiled = ArtimationWorkflowCompiler.CompileForPublication(2,
            """
            {"graphVersion":2,"entryNodeId":"first","nodes":[
              {"id":"first","type":"action","actionType":"windows.system-info","actionVersion":1,"next":["second"]},
              {"id":"second","type":"action","actionType":"windows.system-info","actionVersion":1}
            ]}
            """, ArtimationRunnerTypes.Windows, version.ServiceType);
        var runtime = ArtimationRuntimeContextRules.Pin(compiled.Plan, "{}");
        var planJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(compiled.Plan,
            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var binding = new ArtimationExecutionBinding
        {
            ExecutionId = Guid.NewGuid(), CorrelationId = Guid.NewGuid(),
            RequestedByUserId = f.ProviderActor.UserId!.Value,
            ActorOrganizationId = f.ProviderActor.ActorOrganizationId, TargetOrganizationId = f.Target,
            AccessPath = f.ProviderActor.AccessPath, Designation = f.ProviderActor.Designation,
            AccessGrantId = f.ProviderActor.AccessGrantId,
            ArtifactDefinitionId = Guid.NewGuid(), ArtifactDefinitionVersionId = Guid.NewGuid(),
            ArtifactDefinitionFingerprint = new string('a', 64), ArtifactMappingFingerprint = new string('b', 64),
            ArtimationDefinitionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid(),
            RecipeSourceType = ArtimationRecipeSourceTypes.Organization, RecipeOwnerOrganizationId = f.Target,
            RecipeFingerprint = new string('c', 64),
            ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion, ExecutablePlanJson = planJson,
            ExecutablePlanFingerprint = compiled.Plan.Fingerprint, WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
            RunnerType = ArtimationRunnerTypes.Windows, ServiceType = version.ServiceType,
            ConnectionId = version.ConnectionId, ConnectionVersionId = version.ConnectionVersionId,
            ConnectionFingerprint = version.Fingerprint, CloudEnvironment = version.CloudEnvironment,
            DestinationProfileFingerprint = new string('e', 64), BindingFingerprint = new string('f', 64), AuthorizedAtUtc = now
        };
        var job = new ArtimationJob
        {
            ExecutionBindingId = binding.Id, ExecutionBinding = binding,
            ExecutionId = binding.ExecutionId, CorrelationId = binding.CorrelationId, TargetOrganizationId = f.Target,
            IdempotencyKey = "source-settlement:" + Guid.NewGuid().ToString("N"), BindingFingerprint = binding.BindingFingerprint,
            ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion, ExecutablePlanJson = planJson,
            ExecutablePlanFingerprint = compiled.Plan.Fingerprint, WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
            RunnerType = binding.RunnerType, CloudEnvironment = binding.CloudEnvironment, State = ArtimationJobStates.Running,
            MaxAttempts = 3, AttemptCount = 1, RetryBaseDelaySeconds = 5, TimeoutSeconds = 600,
            CreatedAtUtc = now, QueuedAtUtc = now, StartedAtUtc = now,
            SchedulingContractVersion = runtime.SchedulingContractVersion, SchedulingLimitsJson = runtime.SchedulingLimitsJson,
            InitialVariablesJson = runtime.InitialVariablesJson, ExecutionContractFingerprint = runtime.ExecutionContractFingerprint,
            RuntimeContextFingerprint = runtime.RuntimeContextFingerprint
        };
        var attempt = new ArtimationJobAttempt
        {
            JobId = job.Id, Job = job, AttemptNumber = 1, RunnerInstanceId = Guid.NewGuid(),
            RunnerApplicationVersion = "source-settlement.test", RunnerBuildSha256 = new string('8', 64),
            State = ArtimationAttemptStates.Running, LeaseToken = Guid.NewGuid(), LeaseAcquiredAtUtc = now,
            LeaseExpiresAtUtc = now.AddMinutes(5), LastHeartbeatAtUtc = now, StartedAtUtc = now
        };
        f.Db.ArtimationExecutionBindings.Add(binding);
        f.Db.ArtimationJobs.Add(job);
        f.Db.ArtimationJobAttempts.Add(attempt);
        await f.Db.SaveChangesAsync();
        var journal = new ArtimationInvocationJournalTenantService(authority, clock);
        var service = new ArtimationWorkflowExecutionTenantService(journal, clock, null, null, authority);
        return (service, new(job.Id, attempt.Id, attempt.RunnerInstanceId, attempt.LeaseToken));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class OutageAuthority(IArtimationConnectionExecutionAuthority inner) : IArtimationConnectionExecutionAuthority
    {
        internal bool IsUnavailable { get; set; }
        public Task<ArtimationConnectionRuntimeState> RequireAsync(TenantDbContext db, Guid targetOrganizationId,
            Guid connectionId, Guid connectionVersionId, string? expectedFingerprint = null,
            CancellationToken cancellationToken = default) => IsUnavailable
                ? throw new ArtimationConnectionAuthorityUnavailableException()
                : inner.RequireAsync(db, targetOrganizationId, connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
        public Task<ArtimationConnectionAuthorityLease> AcquireAsync(TenantDbContext db, Guid targetOrganizationId,
            Guid connectionId, Guid connectionVersionId, string? expectedFingerprint = null,
            CancellationToken cancellationToken = default) => IsUnavailable
                ? throw new ArtimationConnectionAuthorityUnavailableException()
                : inner.AcquireAsync(db, targetOrganizationId, connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
        public Task<ArtimationConnectionRuntimeState> ReloadAsync(Guid targetOrganizationId, Guid connectionId,
            Guid connectionVersionId, string? expectedFingerprint = null, CancellationToken cancellationToken = default) => IsUnavailable
                ? throw new ArtimationConnectionAuthorityUnavailableException()
                : inner.ReloadAsync(targetOrganizationId, connectionId, connectionVersionId, expectedFingerprint, cancellationToken);
    }
}