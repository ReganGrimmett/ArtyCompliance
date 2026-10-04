using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHumanReviewRuntimeTenantServiceTests
{
    [Fact]
    public async Task Exhausted_workflow_is_durably_suspended_and_revokes_runner_attempt()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();

        Assert.Equal(ArtimationJobStates.ReviewPending, f.Job.State);
        Assert.Equal(ArtimationAttemptStates.ReviewPending, f.Attempt.State);
        Assert.True(f.Attempt.CompletedAtUtc.HasValue);
        Assert.False(f.Attempt.Retryable);
        Assert.Equal(request.Id, (await f.Db.ArtimationHumanReviewRequests.SingleAsync()).Id);
        Assert.Contains(await f.Db.ArtimationJobTransitions.ToArrayAsync(),
            value => value.ToState == ArtimationJobStates.ReviewPending &&
                value.ReasonCode == "review.requested");
    }

    [Fact]
    public async Task Suspension_releases_capacity_only_after_tenant_state_is_committed()
    {
        await using var f = await Fixture.CreateAsync();
        f.Capacity.OnRelease = async () =>
        {
            var state = await f.Db.ArtimationJobs.AsNoTracking()
                .Where(value => value.Id == f.Job.Id)
                .Select(value => value.State)
                .SingleAsync();
            Assert.Equal(ArtimationJobStates.ReviewPending, state);
        };

        await f.SuspendThroughWorkflowAsync();

        Assert.Equal(1, f.Capacity.ReleaseCount);
        Assert.Equal(f.Attempt.Id, f.Capacity.AttemptId);
    }

    [Fact]
    public async Task Continue_appends_decision_and_queues_a_fresh_attempt_path()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();

        var result = await f.DecideAsync(request, ArtimationHumanReviewDecisionKinds.Continue);

        Assert.False(result.Replayed);
        Assert.Equal(ArtimationJobStates.Queued, result.Job.State);
        Assert.NotNull(result.Job.NextAttemptAtUtc);
        Assert.Null(result.Job.CompletedAtUtc);
        Assert.Equal(ArtimationAttemptStates.ReviewPending, f.Attempt.State);
        Assert.Equal(ArtimationHumanReviewDecisionKinds.Continue,
            (await f.Db.ArtimationHumanReviewDecisions.SingleAsync()).Decision);
        Assert.Contains(await f.Db.ArtimationJobTransitions.ToArrayAsync(),
            value => value.ReasonCode == "review.continued" &&
                value.ToState == ArtimationJobStates.Queued);
    }

    [Fact]
    public async Task Reject_appends_decision_and_terminally_fails_job()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();

        var result = await f.DecideAsync(request, ArtimationHumanReviewDecisionKinds.Reject);

        Assert.Equal(ArtimationJobStates.Failed, result.Job.State);
        Assert.NotNull(result.Job.CompletedAtUtc);
        Assert.Contains(await f.Db.ArtimationJobTransitions.ToArrayAsync(),
            value => value.ReasonCode == "review.rejected");
    }

    [Fact]
    public async Task Cancel_appends_decision_and_terminally_cancels_job()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();

        var result = await f.DecideAsync(request, ArtimationHumanReviewDecisionKinds.Cancel);

        Assert.Equal(ArtimationJobStates.Cancelled, result.Job.State);
        Assert.True(result.Job.CancellationRequested);
        Assert.NotNull(result.Job.CompletedAtUtc);
        Assert.Equal(f.UserId, f.Job.CancellationRequestedByUserId);
        Assert.Contains(await f.Db.ArtimationJobTransitions.ToArrayAsync(),
            value => value.ReasonCode == "review.cancelled");
    }

    [Fact]
    public async Task Reviewer_target_context_mismatch_is_denied()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();
        f.Security.Current = f.Security.Current! with
        {
            TargetOrganizationId = Guid.NewGuid()
        };

        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.DecideAsync(request, ArtimationHumanReviewDecisionKinds.Continue));

        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Continue_without_continue_permission_is_denied()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();
        f.Security.Current = f.Security.Current! with
        {
            Permissions = new HashSet<string>(StringComparer.Ordinal)
            {
                ArtyPermissions.Artimation.HumanReview.View,
                ArtyPermissions.Artimation.Runs.View,
                ArtyPermissions.Artimation.Collection.Collect
            }
        };

        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.DecideAsync(request, ArtimationHumanReviewDecisionKinds.Continue));

        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Stale_job_concurrency_token_cannot_decide_review()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();
        var command = f.Command(request, ArtimationHumanReviewDecisionKinds.Continue) with
        {
            ExpectedJobConcurrencyToken = Guid.NewGuid()
        };

        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Runtime.DecideAsync(f.Db, f.Target, request.Id, command));

        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public async Task Exact_decision_retry_is_an_idempotent_replay()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();
        var command = f.Command(request, ArtimationHumanReviewDecisionKinds.Continue);

        var first = await f.Runtime.DecideAsync(f.Db, f.Target, request.Id, command);
        var replay = await f.Runtime.DecideAsync(f.Db, f.Target, request.Id, command);

        Assert.False(first.Replayed);
        Assert.True(replay.Replayed);
        Assert.Equal(first.Decision, replay.Decision);
        Assert.Single(await f.Db.ArtimationHumanReviewDecisions.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Reused_idempotency_key_with_different_intent_is_rejected()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.SuspendThroughWorkflowAsync();
        var command = f.Command(request, ArtimationHumanReviewDecisionKinds.Continue);
        await f.Runtime.DecideAsync(f.Db, f.Target, request.Id, command);

        var conflict = command with
        {
            Decision = ArtimationHumanReviewDecisionKinds.Reject,
            Reason = "Different disposition"
        };
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Runtime.DecideAsync(f.Db, f.Target, request.Id, conflict));

        Assert.Equal(409, error.StatusCode);
        Assert.Single(await f.Db.ArtimationHumanReviewDecisions.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Generic_job_cancel_cannot_bypass_pending_review_history()
    {
        await using var f = await Fixture.CreateAsync();
        await f.SuspendThroughWorkflowAsync();
        var actor = new ArtimationActorContext(
            f.UserId,
            f.Target,
            f.Target,
            AccessPath.DirectMember.ToString(),
            null,
            null);

        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            new ArtimationJobTenantService().CancelAsync(
                f.Db,
                f.Target,
                new CancelArtimationJobCommand(f.Job.Id, f.Job.ConcurrencyToken, actor)));

        Assert.Equal("artimation.job.review_pending_requires_review_cancel", error.Code);
        Assert.Empty(await f.Db.ArtimationHumanReviewDecisions.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Review_suspended_attempt_does_not_consume_dispatch_retry_budget()
    {
        await using var f = await Fixture.CreateAsync();
        await f.SuspendThroughWorkflowAsync();

        var charged = new ArtimationJobAttempt
        {
            JobId = f.Job.Id,
            AttemptNumber = 2,
            RunnerInstanceId = Guid.NewGuid(),
            RunnerApplicationVersion = "budget.test",
            RunnerBuildSha256 = new string('b', 64),
            State = ArtimationAttemptStates.Failed,
            LeaseToken = Guid.NewGuid(),
            LeaseAcquiredAtUtc = f.Clock.Now.UtcDateTime,
            LeaseExpiresAtUtc = f.Clock.Now.UtcDateTime.AddSeconds(1),
            LastHeartbeatAtUtc = f.Clock.Now.UtcDateTime,
            StartedAtUtc = f.Clock.Now.UtcDateTime,
            CompletedAtUtc = f.Clock.Now.UtcDateTime,
            Retryable = false
        };
        f.Db.ArtimationJobAttempts.Add(charged);
        await f.Db.SaveChangesAsync();

        var method = typeof(ArtimationDispatcherTenantService).GetMethod(
            "RetryChargedAttemptCountAsync",
            System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Static)
            ?? throw new InvalidOperationException("Retry budget helper was not found.");
        var task = (Task<int>)(method.Invoke(
            null,
            new object[] { f.Db, f.Job.Id, CancellationToken.None })
            ?? throw new InvalidOperationException("Retry budget helper returned no task."));

        Assert.Equal(1, await task);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } =
            new(2026, 10, 2, 20, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class TestSecurityContext : ICurrentSecurityContext
    {
        public ActiveSecurityContext? Current { get; set; }
        public Task<ActiveSecurityContext?> GetCurrentAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Current);
    }

    private sealed class TestCapacity : IArtimationReviewCapacityLeaseReleaser
    {
        public int ReleaseCount { get; private set; }
        public Guid AttemptId { get; private set; }
        public Func<Task>? OnRelease { get; set; }

        public async Task<bool> ReleaseAsync(
            Guid runnerInstanceId,
            Guid targetOrganizationId,
            Guid jobId,
            Guid attemptId,
            Guid leaseToken,
            string reason,
            CancellationToken cancellationToken = default)
        {
            if (OnRelease is not null)
                await OnRelease();
            ReleaseCount++;
            AttemptId = attemptId;
            return true;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required Guid Target { get; init; }
        public required Guid UserId { get; init; }
        public required ArtimationJob Job { get; init; }
        public required ArtimationJobAttempt Attempt { get; init; }
        public required TestClock Clock { get; init; }
        public required TestSecurityContext Security { get; init; }
        public required TestCapacity Capacity { get; init; }
        public required ArtimationHumanReviewRuntimeTenantService Runtime { get; init; }
        public required ArtimationWorkflowExecutionTenantService Workflow { get; init; }

        public ArtimationInvocationLease Lease =>
            new(Job.Id, Attempt.Id, Attempt.RunnerInstanceId, Attempt.LeaseToken);

        public ArtimationHumanReviewDecisionCommand Command(
            ArtimationHumanReviewRequestSnapshot request,
            string decision) =>
            new(
                request.ConcurrencyToken,
                Job.ConcurrencyToken,
                "review:" + request.Id.ToString("N"),
                decision,
                "Reviewed by an authorized operator.");

        public Task<ArtimationHumanReviewDispositionResult> DecideAsync(
            ArtimationHumanReviewRequestSnapshot request,
            string decision) =>
            Runtime.DecideAsync(Db, Target, request.Id, Command(request, decision));

        public async Task<ArtimationHumanReviewRequestSnapshot> SuspendThroughWorkflowAsync()
        {
            for (var i = 0; i < 2; i++)
            {
                var admitted = await Workflow.AdmitNextAsync(Db, Target, Lease);
                var action = Assert.Single(admitted.Actions);
                var completed = await Workflow.CompleteAsync(
                    Db,
                    Target,
                    Lease,
                    new ArtimationNativeActionResult(
                        action.Request.InvocationId,
                        action.Request.InvocationConcurrencyToken,
                        false,
                        "{}",
                        "collection.failed",
                        "synthetic"));
                if (i == 0)
                    Assert.Equal(ArtimationScheduleStates.Ready, completed.Decision.State);
                Clock.Now = Clock.Now.AddSeconds(1);
            }

            Assert.Equal(ArtimationJobStates.ReviewPending, Job.State);
            return ArtimationHumanReviewRecords.Snapshot(
                await Db.ArtimationHumanReviewRequests.SingleAsync());
        }

        public static async Task<Fixture> CreateAsync()
        {
            var clock = new TestClock();
            var target = Guid.NewGuid();
            var user = Guid.NewGuid();
            var db = new TenantDbContext(
                new DbContextOptionsBuilder<TenantDbContext>()
                    .UseInMemoryDatabase("artimation-review-runtime-" + Guid.NewGuid())
                    .Options);

            var compiled = ArtimationWorkflowCompiler.CompileForPublication(
                ArtimationWorkflowSchemaVersions.Graph,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "nodes":[
                    {
                      "id":"root",
                      "type":"attempt-group",
                      "attempts":["a","b"],
                      "accept":{
                        "validator":"expression.boolean",
                        "validatorVersion":1,
                        "expression":"outputs.last.result != null"
                      },
                      "onExhausted":"ManualReview"
                    },
                    {"id":"a","type":"action","actionType":"windows.system-info","actionVersion":1},
                    {"id":"b","type":"action","actionType":"windows.system-info","actionVersion":1}
                  ]
                }
                """,
                ArtimationRunnerTypes.Windows,
                "windows.local");
            var runtimeContext = ArtimationRuntimeContextRules.Pin(compiled.Plan, "{}");
            var planJson = ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(compiled.Plan,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)));

            var connection = new ArtimationConnection
            {
                TargetOrganizationId = target,
                Key = "review.runtime",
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
                ApprovedHostsJson = "[]",
                ApprovedScopesJson = "[]",
                ApprovedFileRootsJson = "[]",
                ApprovedRegistryRootsJson = "[]",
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
                RequestedByUserId = user,
                ActorOrganizationId = target,
                TargetOrganizationId = target,
                AccessPath = AccessPath.DirectMember.ToString(),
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
                IdempotencyKey = "review-runtime:" + Guid.NewGuid().ToString("N"),
                BindingFingerprint = binding.BindingFingerprint,
                ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson = planJson,
                ExecutablePlanFingerprint = compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
                RunnerType = ArtimationRunnerTypes.Windows,
                CloudEnvironment = binding.CloudEnvironment,
                State = ArtimationJobStates.Running,
                MaxAttempts = 1,
                AttemptCount = 1,
                RetryBaseDelaySeconds = 5,
                TimeoutSeconds = 600,
                CreatedAtUtc = clock.Now.UtcDateTime,
                QueuedAtUtc = clock.Now.UtcDateTime,
                StartedAtUtc = clock.Now.UtcDateTime,
                SchedulingContractVersion = runtimeContext.SchedulingContractVersion,
                SchedulingLimitsJson = runtimeContext.SchedulingLimitsJson,
                InitialVariablesJson = runtimeContext.InitialVariablesJson,
                ExecutionContractFingerprint = runtimeContext.ExecutionContractFingerprint,
                RuntimeContextFingerprint = runtimeContext.RuntimeContextFingerprint
            };
            var attempt = new ArtimationJobAttempt
            {
                JobId = job.Id,
                Job = job,
                AttemptNumber = 1,
                RunnerInstanceId = Guid.NewGuid(),
                RunnerApplicationVersion = "review.test",
                RunnerBuildSha256 = new string('8', 64),
                State = ArtimationAttemptStates.Running,
                LeaseToken = Guid.NewGuid(),
                LeaseAcquiredAtUtc = clock.Now.UtcDateTime,
                LeaseExpiresAtUtc = clock.Now.UtcDateTime.AddMinutes(5),
                LastHeartbeatAtUtc = clock.Now.UtcDateTime,
                StartedAtUtc = clock.Now.UtcDateTime
            };

            db.ArtimationConnections.Add(connection);
            db.ArtimationConnectionVersions.Add(version);
            db.ArtimationExecutionBindings.Add(binding);
            db.ArtimationJobs.Add(job);
            db.ArtimationJobAttempts.Add(attempt);
            await db.SaveChangesAsync();

            var security = new TestSecurityContext
            {
                Current = new ActiveSecurityContext(
                    user,
                    target,
                    target,
                    null,
                    AccessPath.DirectMember,
                    null,
                    null,
                    new HashSet<string>(StringComparer.Ordinal)
                    {
                        ArtyPermissions.Artimation.HumanReview.View,
                        ArtyPermissions.Artimation.HumanReview.Continue,
                        ArtyPermissions.Artimation.HumanReview.Reject,
                        ArtyPermissions.Artimation.Runs.View,
                        ArtyPermissions.Artimation.Runs.Cancel,
                        ArtyPermissions.Artimation.Collection.Collect
                    })
            };
            var capacity = new TestCapacity();
            var review = new ArtimationHumanReviewRuntimeTenantService(security, capacity, clock);
            var journal = new ArtimationInvocationJournalTenantService(clock);
            var workflow = new ArtimationWorkflowExecutionTenantService(journal, clock, review);

            return new Fixture
            {
                Db = db,
                Target = target,
                UserId = user,
                Job = job,
                Attempt = attempt,
                Clock = clock,
                Security = security,
                Capacity = capacity,
                Runtime = review,
                Workflow = workflow
            };
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}