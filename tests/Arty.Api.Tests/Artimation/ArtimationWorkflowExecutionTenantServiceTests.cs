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

public sealed class ArtimationWorkflowExecutionTenantServiceTests
{
    [Fact]
    public async Task Plan_returns_server_derived_first_action()
    {
        await using var f = await Fixture.CreateAsync();
        var decision = await f.Service.PlanAsync(f.Db, f.Target, f.Lease);
        Assert.Equal(ArtimationScheduleStates.Ready, decision.State);
        var action = Assert.Single(decision.Actions);
        Assert.Equal("root", action.NodeId);
        Assert.Equal("windows.file-metadata", action.ActionType);
    }

    [Fact]
    public async Task Admission_commits_execute_receipt_before_native_request()
    {
        await using var f = await Fixture.CreateAsync();
        var admitted = await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease);
        var action = Assert.Single(admitted.Actions);
        Assert.Equal(ArtimationInvocationDispositions.Execute, action.Receipt.Disposition);
        Assert.NotEqual(Guid.Empty, action.Request.InvocationId);
        Assert.Single(await f.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Admission_caps_action_and_persisted_deadline_to_the_job_attempt_authority()
    {
        await using var f = await Fixture.CreateAsync(jobTimeoutSeconds: 120);
        var admitted = Assert.Single((await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease)).Actions);
        var expected = f.Attempt.StartedAtUtc!.Value.AddSeconds(f.Job.TimeoutSeconds);
        Assert.Equal(expected, admitted.Request.NotAfterUtc);
        Assert.Equal(expected, (await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync()).AdmittedNotAfterUtc);
    }

    [Fact]
    public async Task Admission_binds_typed_variable_into_immutable_inputs()
    {
        await using var f = await Fixture.CreateAsync();
        var admitted = await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease);
        var action = Assert.Single(admitted.Actions);
        Assert.Equal("""{"path":"C:\\Data\\a.txt"}""", action.Request.InputsJson);
        var persisted = await f.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        Assert.Equal(action.Request.InputsJson, persisted.InputsJson);
    }

    [Fact]
    public async Task Native_request_carries_target_owned_root_policy()
    {
        await using var f = await Fixture.CreateAsync();
        var admitted = await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease);
        var request = Assert.Single(admitted.Actions).Request;
        Assert.Equal(f.Target, request.TargetOrganizationId);
        Assert.Contains(@"C:\Data", request.AllowedFileRoots);
        Assert.Empty(request.AllowedHosts);
    }

    [Fact]
    public async Task Running_action_prevents_duplicate_admission()
    {
        await using var f = await Fixture.CreateAsync();
        _ = await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease);
        var second = await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease);
        Assert.Empty(second.Actions);
        Assert.Equal(ArtimationScheduleStates.Waiting, second.Decision.State);
        Assert.Equal(1, await f.Db.ArtimationActionInvocations.CountAsync());
    }

    [Fact]
    public async Task Successful_completion_advances_to_next_action()
    {
        await using var f = await Fixture.CreateAsync();
        var first = Assert.Single((await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease)).Actions);
        var completion = await f.Service.CompleteAsync(
            f.Db, f.Target, f.Lease,
            new(first.Request.InvocationId, first.Request.InvocationConcurrencyToken,
                true, """{"result":{"name":"a.txt"}}""", null, null));
        Assert.Equal(ArtimationScheduleStates.Ready, completion.Decision.State);
        Assert.Equal("second", Assert.Single(completion.Decision.Actions).NodeId);
    }

    [Fact]
    public async Task Failed_completion_fails_stop_workflow()
    {
        await using var f = await Fixture.CreateAsync();
        var first = Assert.Single((await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease)).Actions);
        var completion = await f.Service.CompleteAsync(
            f.Db, f.Target, f.Lease,
            new(first.Request.InvocationId, first.Request.InvocationConcurrencyToken,
                false, "{}", "collection.failed", "synthetic"));
        Assert.Equal(ArtimationScheduleStates.Failed, completion.Decision.State);
    }

    [Fact]
    public async Task Wrong_target_cannot_plan_execution()
    {
        await using var f = await Fixture.CreateAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.PlanAsync(f.Db, Guid.NewGuid(), f.Lease));
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task Expired_lease_cannot_plan_execution()
    {
        await using var f = await Fixture.CreateAsync();
        f.Attempt.LeaseExpiresAtUtc = f.Clock.Now.UtcDateTime.AddSeconds(-1);
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.PlanAsync(f.Db, f.Target, f.Lease));
    }

    [Fact]
    public async Task Runner_identity_mismatch_is_denied()
    {
        await using var f = await Fixture.CreateAsync();
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.PlanAsync(f.Db, f.Target,
                f.Lease with { RunnerInstanceId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task Revoked_connection_blocks_planning()
    {
        await using var f = await Fixture.CreateAsync();
        f.Connection.Status = ArtimationConnectionStatuses.Disabled;
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.PlanAsync(f.Db, f.Target, f.Lease));
    }

    [Fact]
    public async Task Missing_runtime_context_blocks_typed_job()
    {
        await using var f = await Fixture.CreateAsync(pinRuntime: false);
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.PlanAsync(f.Db, f.Target, f.Lease));
    }

    [Fact]
    public async Task Corrupt_runtime_context_fingerprint_is_rejected()
    {
        await using var f = await Fixture.CreateAsync(tamperRuntime: true);
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.PlanAsync(f.Db, f.Target, f.Lease));
    }

    [Fact]
    public async Task Cancellation_blocks_new_admission()
    {
        await using var f = await Fixture.CreateAsync();
        f.Job.CancellationRequestedAtUtc = f.Clock.Now.UtcDateTime;
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease));
    }

    [Fact]
    public async Task Stale_invocation_token_cannot_complete_outcome()
    {
        await using var f = await Fixture.CreateAsync();
        var first = Assert.Single((await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease)).Actions);
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Service.CompleteAsync(f.Db, f.Target, f.Lease,
                new(first.Request.InvocationId, Guid.NewGuid(), true,
                    """{"result":{"name":"a.txt"}}""", null, null)));
    }

    [Fact]
    public async Task Forged_scheduled_inputs_are_rejected_by_journal()
    {
        await using var f = await Fixture.CreateAsync();
        var decision = await f.Service.PlanAsync(f.Db, f.Target, f.Lease);
        var action = Assert.Single(decision.Actions) with
        {
            InputsJson = """{"path":"C:\\Other\\a.txt"}"""
        };
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Journal.StartScheduledAsync(f.Db, f.Target, f.Lease, action,
                decision.ExecutionContractFingerprint));
    }

    [Fact]
    public async Task Forged_execution_contract_is_rejected_by_journal()
    {
        await using var f = await Fixture.CreateAsync();
        var decision = await f.Service.PlanAsync(f.Db, f.Target, f.Lease);
        await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            f.Journal.StartScheduledAsync(f.Db, f.Target, f.Lease,
                Assert.Single(decision.Actions), new string('a', 64)));
    }

    [Fact]
    public async Task Runtime_context_fields_are_immutable_after_queueing()
    {
        await using var f = await Fixture.CreateAsync();
        f.Job.InitialVariablesJson = """{"path":"changed"}""";
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Invocation_inputs_are_immutable_after_admission()
    {
        await using var f = await Fixture.CreateAsync();
        _ = await f.Service.AdmitNextAsync(f.Db, f.Target, f.Lease);
        var invocation = await f.Db.ArtimationActionInvocations.SingleAsync();
        invocation.InputsJson = """{"path":"changed"}""";
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Repeated_planning_is_read_only()
    {
        await using var f = await Fixture.CreateAsync();
        _ = await f.Service.PlanAsync(f.Db, f.Target, f.Lease);
        _ = await f.Service.PlanAsync(f.Db, f.Target, f.Lease);
        Assert.Empty(await f.Db.ArtimationActionInvocations.AsNoTracking().ToArrayAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } =
            new(2026, 10, 2, 14, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() =>
            Now;
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }
        public required Guid Target { get; init; }
        public required ArtimationJob Job { get; init; }
        public required ArtimationJobAttempt Attempt { get; init; }
        public required ArtimationConnection Connection { get; init; }
        public required TestClock Clock { get; init; }
        public required ArtimationInvocationJournalTenantService Journal { get; init; }
        public required ArtimationWorkflowExecutionTenantService Service { get; init; }

        public ArtimationInvocationLease Lease =>
            new(Job.Id, Attempt.Id, Attempt.RunnerInstanceId, Attempt.LeaseToken);

        public static async Task<Fixture> CreateAsync(
            bool pinRuntime = true,
            bool tamperRuntime = false,
            int jobTimeoutSeconds = 600)
        {
            var clock = new TestClock();
            var target = Guid.NewGuid();
            var db = new TenantDbContext(
                new DbContextOptionsBuilder<TenantDbContext>()
                    .UseInMemoryDatabase(
                        "artimation-workflow-execution-" + Guid.NewGuid())
                    .Options);

            var compiled = ArtimationWorkflowCompiler.CompileForPublication(
                2,
                """
                {
                  "graphVersion":2,
                  "entryNodeId":"root",
                  "variables":[{"name":"path","type":"string","required":true}],
                  "nodes":[
                    {
                      "id":"root",
                      "type":"action",
                      "actionType":"windows.file-metadata",
                      "actionVersion":1,
                      "path":{"$ref":"variables.path"},
                      "next":["second"]
                    },
                    {
                      "id":"second",
                      "type":"action",
                      "actionType":"windows.system-info",
                      "actionVersion":1
                    }
                  ]
                }
                """,
                ArtimationRunnerTypes.Windows,
                "windows.local");

            var runtime = ArtimationRuntimeContextRules.Pin(
                compiled.Plan,
                """{"path":"C:\\Data\\a.txt"}""");

            var planJson = ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(
                    compiled.Plan,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)));

            var connection = new ArtimationConnection
            {
                TargetOrganizationId = target,
                Key = "workflow.execution",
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
                ApprovedFileRootsJson = """["C:\\Data"]""",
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
                RequestedByUserId = Guid.NewGuid(),
                ActorOrganizationId = target,
                TargetOrganizationId = target,
                AccessPath = "DirectMember",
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
                IdempotencyKey = "execution:" + Guid.NewGuid().ToString("N"),
                BindingFingerprint = binding.BindingFingerprint,
                ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson = planJson,
                ExecutablePlanFingerprint = compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode,
                RunnerType = ArtimationRunnerTypes.Windows,
                CloudEnvironment = binding.CloudEnvironment,
                State = ArtimationJobStates.Running,
                MaxAttempts = 3,
                AttemptCount = 1,
                RetryBaseDelaySeconds = 5,
                TimeoutSeconds = jobTimeoutSeconds,
                CreatedAtUtc = clock.Now.UtcDateTime,
                QueuedAtUtc = clock.Now.UtcDateTime,
                StartedAtUtc = clock.Now.UtcDateTime
            };

            if (pinRuntime)
            {
                job.SchedulingContractVersion = runtime.SchedulingContractVersion;
                job.SchedulingLimitsJson = runtime.SchedulingLimitsJson;
                job.InitialVariablesJson = runtime.InitialVariablesJson;
                job.ExecutionContractFingerprint = runtime.ExecutionContractFingerprint;
                job.RuntimeContextFingerprint = tamperRuntime
                    ? new string('9', 64)
                    : runtime.RuntimeContextFingerprint;
            }

            var attempt = new ArtimationJobAttempt
            {
                JobId = job.Id,
                Job = job,
                AttemptNumber = 1,
                RunnerInstanceId = Guid.NewGuid(),
                RunnerApplicationVersion = "workflow.test",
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

            var journal = new ArtimationInvocationJournalTenantService(clock);
            return new Fixture
            {
                Db = db,
                Target = target,
                Job = job,
                Attempt = attempt,
                Connection = connection,
                Clock = clock,
                Journal = journal,
                Service = new ArtimationWorkflowExecutionTenantService(journal, clock)
            };
        }

        public ValueTask DisposeAsync() =>
            Db.DisposeAsync();
    }
}
