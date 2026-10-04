using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationInvocationJournalTests
{
    [Fact]
    public async Task First_start_persists_invocation_and_start_event()
    {
        await using var f = await Fixture.CreateAsync();
        var receipt = await f.Start();
        Assert.Equal(ArtimationInvocationDispositions.Execute, receipt.Disposition);
        Assert.Equal(ArtimationInvocationStates.Running, receipt.State);
        Assert.Equal("{}", receipt.InputsJson);
        Assert.Single(await f.Db.ArtimationActionInvocations.ToArrayAsync());
        Assert.Equal(1, (await f.Db.ArtimationInvocationEvents.SingleAsync()).SequenceNumber);
    }

    [Fact]
    public async Task Duplicate_start_never_authorizes_a_second_execution()
    {
        await using var f = await Fixture.CreateAsync();
        var first = await f.Start();
        var second = await f.Start();
        Assert.Equal(first.InvocationId, second.InvocationId);
        Assert.Equal(ArtimationInvocationDispositions.InProgress, second.Disposition);
        Assert.Single(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Different_frames_preserve_distinct_invocations_of_the_same_node()
    {
        await using var f = await Fixture.CreateAsync();
        var first = await f.Start("root/repeat[0]");
        var second = await f.Start("root/repeat[1]");
        Assert.NotEqual(first.InvocationId, second.InvocationId);
        Assert.Equal(2, await f.Db.ArtimationActionInvocations.CountAsync());
    }

    [Fact]
    public async Task Reusing_a_frame_for_another_node_is_a_conflict()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Start();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.StartAsync(f.Db, f.Target, f.Lease, new("second", "root")));
        Assert.Equal("artimation.invocation.identity.conflict", error.Code);
        Assert.Single(await f.Db.ArtimationActionInvocations.ToArrayAsync());
    }

    [Fact]
    public async Task Completion_appends_an_outcome_and_preserves_input_identity()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        var end = await f.Complete(start);
        Assert.Equal(ArtimationInvocationStates.Succeeded, end.State);
        Assert.Equal(start.InputFingerprint, end.InputFingerprint);
        Assert.NotNull(end.OutcomeFingerprint);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task Identical_completion_replays_without_an_extra_event()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        var first = await f.Complete(start);
        var replay = await f.Complete(start);
        Assert.Equal(first, replay);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task Conflicting_completion_cannot_rewrite_the_outcome()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        await f.Complete(start);
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.CompleteAsync(f.Db, f.Target, f.Lease,
                new(start.InvocationId, start.ConcurrencyToken, true, """{"result":{"os":"different"}}""")));
        Assert.Equal("artimation.invocation.outcome.conflict", error.Code);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task Failed_outcome_is_durable_and_replayed_without_reexecution()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        await f.Service.CompleteAsync(f.Db, f.Target, f.Lease,
            new(start.InvocationId, start.ConcurrencyToken, false, "{}",
                "collection.failed", "Bearer secretvalue"));
        var replay = await f.Start();
        Assert.Equal(ArtimationInvocationDispositions.Replay, replay.Disposition);
        Assert.Equal(ArtimationInvocationStates.Failed, replay.State);
        Assert.DoesNotContain("secretvalue", replay.FailureMessage ?? string.Empty);
    }

    [Fact]
    public async Task Missing_lease_is_denied_before_persistence()
    {
        await using var f = await Fixture.CreateAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.StartAsync(f.Db, f.Target, f.Lease with { LeaseToken = Guid.Empty }, new("root", "root")));
        Assert.Equal(StatusCodes.Status403Forbidden, error.StatusCode);
        Assert.Empty(await f.Db.ArtimationActionInvocations.ToArrayAsync());
    }

    [Fact]
    public async Task Wrong_runner_cannot_begin_work()
    {
        await using var f = await Fixture.CreateAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.StartAsync(f.Db, f.Target, f.Lease with { RunnerInstanceId = Guid.NewGuid() }, new("root", "root")));
        Assert.Equal("artimation.invocation.lease.invalid", error.Code);
        Assert.Empty(await f.Db.ArtimationActionInvocations.ToArrayAsync());
    }

    [Fact]
    public async Task Wrong_lease_token_cannot_begin_work()
    {
        await using var f = await Fixture.CreateAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.StartAsync(f.Db, f.Target, f.Lease with { LeaseToken = Guid.NewGuid() }, new("root", "root")));
        Assert.Equal("artimation.invocation.lease.invalid", error.Code);
        Assert.Empty(await f.Db.ArtimationActionInvocations.ToArrayAsync());
    }

    [Fact]
    public async Task Another_target_cannot_discover_or_mutate_work()
    {
        await using var f = await Fixture.CreateAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.StartAsync(f.Db, Guid.NewGuid(), f.Lease, new("root", "root")));
        Assert.Equal(StatusCodes.Status404NotFound, error.StatusCode);
        Assert.Empty(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Expired_attempt_cannot_start_work()
    {
        await using var f = await Fixture.CreateAsync();
        f.Clock.Now = f.Clock.Now.AddMinutes(6);
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Start());
        Assert.Equal("artimation.invocation.lease.invalid", error.Code);
        Assert.Empty(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Expired_attempt_cannot_complete_work()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        f.Clock.Now = f.Clock.Now.AddMinutes(6);
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Complete(start));
        Assert.Equal("artimation.invocation.lease.invalid", error.Code);
        Assert.Equal(ArtimationInvocationStates.Running, (await f.Db.ArtimationActionInvocations.SingleAsync()).State);
    }

    [Fact]
    public async Task Cancellation_revokes_invocation_writes()
    {
        await using var f = await Fixture.CreateAsync();
        f.Job.CancellationRequestedAtUtc = f.Clock.Now.UtcDateTime;
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Start());
        Assert.Equal("artimation.invocation.lease.invalid", error.Code);
        Assert.Empty(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Disabled_connection_revokes_invocation_writes()
    {
        await using var f = await Fixture.CreateAsync();
        f.Connection.Status = ArtimationConnectionStatuses.Disabled;
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Start());
        Assert.Equal("artimation.invocation.connection.invalid", error.Code);
        Assert.Empty(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Stale_completion_token_cannot_commit_a_result()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.CompleteAsync(f.Db, f.Target, f.Lease,
                new(start.InvocationId, Guid.NewGuid(), true, """{"result":{}}""")));
        Assert.Equal("artimation.invocation.concurrency", error.Code);
        Assert.Single(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task An_unfinished_previous_attempt_becomes_in_doubt_not_execute()
    {
        await using var f = await Fixture.CreateAsync();
        var original = await f.Start();
        await f.NextAttempt();
        var recovered = await f.Start();
        Assert.Equal(original.InvocationId, recovered.InvocationId);
        Assert.Equal(ArtimationInvocationDispositions.InDoubt, recovered.Disposition);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
        Assert.Equal(ArtimationInvocationDispositions.InDoubt, (await f.Start()).Disposition);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task A_durable_previous_attempt_outcome_is_replayed()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        await f.Complete(start);
        await f.NextAttempt();
        var replay = await f.Start();
        Assert.Equal(ArtimationInvocationDispositions.Replay, replay.Disposition);
        Assert.Equal(ArtimationInvocationStates.Succeeded, replay.State);
        Assert.Equal(2, await f.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task Missing_required_outputs_are_not_committed()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.CompleteAsync(f.Db, f.Target, f.Lease,
                new(start.InvocationId, start.ConcurrencyToken, true, "{}")));
        Assert.Equal("artimation.invocation.output.required", error.Code);
        Assert.Single(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Sensitive_output_properties_are_not_committed()
    {
        await using var f = await Fixture.CreateAsync();
        var start = await f.Start();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.CompleteAsync(f.Db, f.Target, f.Lease,
                new(start.InvocationId, start.ConcurrencyToken, true,
                    """{"result":{"clientSecret":"sensitive"}}""")));
        Assert.Equal("artimation.invocation.payload.sensitive", error.Code);
        Assert.Single(await f.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Invocation_ceiling_is_enforced_without_deleting_history()
    {
        await using var f = await Fixture.CreateAsync();
        f.Service = new(f.Clock, new ArtimationInvocationJournalLimits(MaximumInvocationsPerJob: 1));
        await f.Start();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => f.Start("root/retry[1]"));
        Assert.Equal("artimation.invocation.budget.exhausted", error.Code);
        Assert.Single(await f.Db.ArtimationActionInvocations.ToArrayAsync());
    }

    [Fact]
    public async Task Events_cannot_be_modified_or_deleted()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Start();
        var entry = await f.Db.ArtimationInvocationEvents.SingleAsync();
        entry.State = ArtimationInvocationStates.Succeeded;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
        f.Db.ChangeTracker.Clear();
        entry = await f.Db.ArtimationInvocationEvents.SingleAsync();
        f.Db.ArtimationInvocationEvents.Remove(entry);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Terminal_invocations_cannot_be_rewritten()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Complete(await f.Start());
        var entry = await f.Db.ArtimationActionInvocations.SingleAsync();
        entry.FailureMessage = "rewrite";
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Dirty_unit_of_work_is_rejected_before_issuing_a_receipt()
    {
        await using var f = await Fixture.CreateAsync();
        f.Job.State = "Queued";
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Start());
        Assert.Empty(await f.Db.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Ambient_transaction_cannot_receive_an_uncommitted_execute_receipt()
    {
        await using var f = await Fixture.CreateAsync();
        using var scope = new System.Transactions.TransactionScope(
            System.Transactions.TransactionScopeAsyncFlowOption.Enabled);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Start());
        Assert.Empty(await f.Db.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Disabled_automatic_transactions_are_rejected()
    {
        await using var f = await Fixture.CreateAsync();
        f.Db.Database.AutoTransactionBehavior = AutoTransactionBehavior.Never;
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Start());
        Assert.Empty(await f.Db.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync());
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 10, 2, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required Guid Target { get; init; }
        public required ArtimationJob Job { get; init; }
        public required ArtimationConnection Connection { get; init; }
        public required ArtimationJobAttempt Attempt { get; set; }
        public required TestClock Clock { get; init; }
        public required ArtimationInvocationJournalTenantService Service { get; set; }

        public ArtimationInvocationLease Lease =>
            new(Job.Id, Attempt.Id, Attempt.RunnerInstanceId, Attempt.LeaseToken);

        public Task<ArtimationInvocationReceipt> Start(string path = "root") =>
            Service.StartAsync(Db, Target, Lease, new("root", path));

        public Task<ArtimationInvocationReceipt> Complete(ArtimationInvocationReceipt start) =>
            Service.CompleteAsync(Db, Target, Lease,
                new(start.InvocationId, start.ConcurrencyToken, true, """{"result":{"os":"test"}}"""));

        public async Task NextAttempt()
        {
            Attempt.State = "LeaseLost";
            Attempt.CompletedAtUtc = Clock.Now.UtcDateTime;
            Job.AttemptCount++;
            Job.ConcurrencyToken = Guid.NewGuid();
            var next = CreateAttempt(Job, Clock);
            Db.ArtimationJobAttempts.Add(next);
            await Db.SaveChangesAsync();
            Attempt = next;
        }

        public static async Task<Fixture> CreateAsync()
        {
            var clock = new TestClock();
            var target = Guid.NewGuid();
            var db = new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase("artimation-invocation-" + Guid.NewGuid()).Options);
            var compiled = ArtimationWorkflowCompiler.CompileForPublication(
                ArtimationWorkflowSchemaVersions.Graph,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "nodes":[
                    {"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1,"next":["second"]},
                    {"id":"second","type":"action","actionType":"windows.system-info","actionVersion":1}
                  ]
                }
                """, ArtimationRunnerTypes.Windows, "windows.local");
            var planJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(
                compiled.Plan, new JsonSerializerOptions(JsonSerializerDefaults.Web)));

            var connection = new ArtimationConnection
            {
                TargetOrganizationId = target,
                Key = "invocation.test",
                ServiceType = "windows.local",
                Status = ArtimationConnectionStatuses.Active,
                CurrentPublishedVersionNumber = 1,
                CreatedAtUtc = clock.Now.UtcDateTime
            };
            var version = new ArtimationConnectionVersion
            {
                ArtimationConnectionId = connection.Id,
                Connection = connection,
                VersionNumber = 1,
                CloudEnvironment = "Commercial",
                AuthenticationMode = ArtimationAuthenticationModes.None,
                PublishedAtUtc = clock.Now.UtcDateTime
            };
            version.Fingerprint = ArtimationFingerprint.ComputeConnection(connection.ServiceType,
                ArtimationGovernanceRules.NormalizeConnectionDraft(connection.ServiceType, new(
                    version.CloudEnvironment, version.AuthenticationMode, version.CredentialReference,
                    JsonSerializer.Deserialize<string[]>(version.ApprovedHostsJson)!,
                    JsonSerializer.Deserialize<string[]>(version.ApprovedScopesJson)!,
                    JsonSerializer.Deserialize<string[]>(version.ApprovedFileRootsJson)!,
                    JsonSerializer.Deserialize<string[]>(version.ApprovedRegistryRootsJson)!,
                    version.MetadataJson)));

            var binding = new ArtimationExecutionBinding
            {
                ExecutionId = Guid.NewGuid(),
                CorrelationId = Guid.NewGuid(),
                ActorOrganizationId = target,
                TargetOrganizationId = target,
                AccessPath = "DirectMember",
                RequestedByUserId = Guid.NewGuid(),
                ArtifactDefinitionId = Guid.NewGuid(),
                ArtifactDefinitionVersionId = Guid.NewGuid(),
                ArtifactDefinitionFingerprint = new string('a', 64),
                ArtifactMappingFingerprint = new string('b', 64),
                ArtimationDefinitionId = Guid.NewGuid(),
                ArtimationVersionId = Guid.NewGuid(),
                RecipeSourceType = ArtimationRecipeSourceTypes.Organization,
                RecipeOwnerOrganizationId = target,
                RecipeFingerprint = new string('c', 64),
                ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson = planJson,
                ExecutablePlanFingerprint = compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
                RunnerType = ArtimationRunnerTypes.Windows,
                ServiceType = "windows.local",
                ConnectionId = connection.Id,
                ConnectionVersionId = version.Id,
                ConnectionFingerprint = version.Fingerprint,
                CloudEnvironment = version.CloudEnvironment,
                DestinationProfileFingerprint = new string('e', 64),
                BindingFingerprint = new string('f', 64),
                AuthorizedAtUtc = clock.Now.UtcDateTime
            };
            var job = new ArtimationJob
            {
                ExecutionBindingId = binding.Id,
                ExecutionBinding = binding,
                ExecutionId = binding.ExecutionId,
                CorrelationId = binding.CorrelationId,
                TargetOrganizationId = target,
                IdempotencyKey = "invocation:" + Guid.NewGuid().ToString("N"),
                BindingFingerprint = binding.BindingFingerprint,
                ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson = planJson,
                ExecutablePlanFingerprint = compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
                RunnerType = ArtimationRunnerTypes.Windows,
                CloudEnvironment = binding.CloudEnvironment,
                State = "Running",
                AttemptCount = 1,
                TimeoutSeconds = 600,
                CreatedAtUtc = clock.Now.UtcDateTime,
                QueuedAtUtc = clock.Now.UtcDateTime,
                StartedAtUtc = clock.Now.UtcDateTime
            };
            var attempt = CreateAttempt(job, clock);
            db.ArtimationConnections.Add(connection);
            db.ArtimationConnectionVersions.Add(version);
            db.ArtimationExecutionBindings.Add(binding);
            db.ArtimationJobs.Add(job);
            db.ArtimationJobAttempts.Add(attempt);
            await db.SaveChangesAsync();
            return new Fixture
            {
                Db = db, Target = target, Job = job, Connection = connection, Attempt = attempt,
                Clock = clock, Service = new ArtimationInvocationJournalTenantService(clock)
            };
        }

        private static ArtimationJobAttempt CreateAttempt(ArtimationJob job, TestClock clock) =>
            new()
            {
                JobId = job.Id,
                Job = job,
                AttemptNumber = job.AttemptCount,
                RunnerInstanceId = Guid.NewGuid(),
                RunnerApplicationVersion = "journal.test",
                RunnerBuildSha256 = new string('a', 64),
                State = "Running",
                LeaseAcquiredAtUtc = clock.Now.UtcDateTime,
                LeaseExpiresAtUtc = clock.Now.UtcDateTime.AddMinutes(5),
                LastHeartbeatAtUtc = clock.Now.UtcDateTime,
                StartedAtUtc = clock.Now.UtcDateTime
            };

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
