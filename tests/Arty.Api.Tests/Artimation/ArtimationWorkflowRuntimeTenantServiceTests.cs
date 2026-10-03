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

public sealed class ArtimationWorkflowRuntimeTenantServiceTests
{
    [Fact]
    public async Task Ready_node_transitions_to_running_and_increments_execution_count()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationWorkflowRuntimeTenantService();

        var result =
            await service.TransitionAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                new TransitionArtimationJobNodeCommand(
                    fixture.Job.Id,
                    "root",
                    fixture.Root.ConcurrencyToken,
                    ArtimationWorkflowNodeStates.Running,
                    fixture.Attempt.Id,
                    null,
                    0,
                    0,
                    """{"phase":"collect"}""",
                    null,
                    null)
                {
                    RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
                    LeaseToken = fixture.Attempt.LeaseToken
                });

        Assert.Equal(
            ArtimationWorkflowNodeStates.Running,
            result.State);

        Assert.Equal(
            1,
            result.ExecutionCount);

        Assert.Equal(
            """{"phase":"collect"}""",
            result.CheckpointJson);
    }

    [Fact]
    public async Task Stale_node_token_is_rejected()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationWorkflowRuntimeTenantService();

        var exception =
            await Assert.ThrowsAsync<
                ArtimationJobTenantException>(
                    () =>
                        service.TransitionAsync(
                            fixture.Db,
                            fixture.TargetOrganizationId,
                            new TransitionArtimationJobNodeCommand(
                                fixture.Job.Id,
                                "root",
                                Guid.NewGuid(),
                                ArtimationWorkflowNodeStates.Running,
                                fixture.Attempt.Id,
                                null,
                                0,
                                0,
                                "{}",
                                null,
                                null)
                {
                    RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
                    LeaseToken = fixture.Attempt.LeaseToken
                }));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "artimation.workflow.node.concurrency",
            exception.Code);
    }

    [Fact]
    public async Task Invalid_node_transition_is_rejected()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationWorkflowRuntimeTenantService();

        var exception =
            await Assert.ThrowsAsync<
                ArtimationJobTenantException>(
                    () =>
                        service.TransitionAsync(
                            fixture.Db,
                            fixture.TargetOrganizationId,
                            new TransitionArtimationJobNodeCommand(
                                fixture.Job.Id,
                                "root",
                                fixture.Root.ConcurrencyToken,
                                ArtimationWorkflowNodeStates.Succeeded,
                                fixture.Attempt.Id,
                                null,
                                0,
                                0,
                                "{}",
                                null,
                                null)
                {
                    RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
                    LeaseToken = fixture.Attempt.LeaseToken
                }));

        Assert.Equal(
            StatusCodes.Status400BadRequest,
            exception.StatusCode);

        Assert.Equal(
            "artimation.workflow.node.transition.invalid",
            exception.Code);
    }

    [Fact]
    public async Task Retry_count_is_bounded()
    {
        await using var fixture =
            await CreateFixtureAsync(
                rootState:
                    ArtimationWorkflowNodeStates.Failed,
                retryCount:
                    ArtimationWorkflowLimits.MaxRetryAttempts);

        var service =
            new ArtimationWorkflowRuntimeTenantService();

        var exception =
            await Assert.ThrowsAsync<
                ArtimationJobTenantException>(
                    () =>
                        service.TransitionAsync(
                            fixture.Db,
                            fixture.TargetOrganizationId,
                            new TransitionArtimationJobNodeCommand(
                                fixture.Job.Id,
                                "root",
                                fixture.Root.ConcurrencyToken,
                                ArtimationWorkflowNodeStates.Ready,
                                fixture.Attempt.Id,
                                null,
                                1,
                                0,
                                "{}",
                                null,
                                null)
                {
                    RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
                    LeaseToken = fixture.Attempt.LeaseToken
                }));

        Assert.Equal(
            "artimation.workflow.node.retry.limit",
            exception.Code);
    }

    [Fact]
    public async Task Selected_successor_must_exist_in_compiled_plan()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var service =
            new ArtimationWorkflowRuntimeTenantService();

        var running =
            await service.TransitionAsync(
                fixture.Db,
                fixture.TargetOrganizationId,
                new TransitionArtimationJobNodeCommand(
                    fixture.Job.Id,
                    "root",
                    fixture.Root.ConcurrencyToken,
                    ArtimationWorkflowNodeStates.Running,
                    fixture.Attempt.Id,
                    null,
                    0,
                    0,
                    "{}",
                    null,
                    null)
                {
                    RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
                    LeaseToken = fixture.Attempt.LeaseToken
                });

        var exception =
            await Assert.ThrowsAsync<
                ArtimationJobTenantException>(
                    () =>
                        service.TransitionAsync(
                            fixture.Db,
                            fixture.TargetOrganizationId,
                            new TransitionArtimationJobNodeCommand(
                                fixture.Job.Id,
                                "root",
                                running.ConcurrencyToken,
                                ArtimationWorkflowNodeStates.Succeeded,
                                fixture.Attempt.Id,
                                "missing",
                                0,
                                0,
                                "{}",
                                null,
                                null)
                {
                    RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
                    LeaseToken = fixture.Attempt.LeaseToken
                }));

        Assert.Equal(
            "artimation.workflow.node.successor.invalid",
            exception.Code);
    }

    [Fact]
    public async Task Missing_lease_authority_is_denied_without_mutation()
    {
        await using var fixture = await CreateFixtureAsync();
        var command = RunningCommand(fixture) with { LeaseToken = Guid.Empty };
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            new ArtimationWorkflowRuntimeTenantService().TransitionAsync(
                fixture.Db, fixture.TargetOrganizationId, command));
        Assert.Equal("artimation.workflow.node.lease.required", error.Code);
        Assert.Equal(ArtimationWorkflowNodeStates.Ready, fixture.Root.State);
    }

    [Fact]
    public async Task Other_target_cannot_mutate_the_node()
    {
        await using var fixture = await CreateFixtureAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            new ArtimationWorkflowRuntimeTenantService().TransitionAsync(
                fixture.Db, Guid.NewGuid(), RunningCommand(fixture)));
        Assert.Equal(StatusCodes.Status404NotFound, error.StatusCode);
        Assert.Equal(ArtimationWorkflowNodeStates.Ready, fixture.Root.State);
    }

    [Fact]
    public async Task Expired_attempt_cannot_mutate_the_node()
    {
        await using var fixture = await CreateFixtureAsync();
        fixture.Attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await fixture.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            new ArtimationWorkflowRuntimeTenantService().TransitionAsync(
                fixture.Db, fixture.TargetOrganizationId, RunningCommand(fixture)));
        Assert.Equal("artimation.workflow.node.lease.invalid", error.Code);
        Assert.Equal(ArtimationWorkflowNodeStates.Ready, fixture.Root.State);
    }

    [Fact]
    public async Task Cancel_requested_job_cannot_mutate_the_node()
    {
        await using var fixture = await CreateFixtureAsync();
        fixture.Job.CancellationRequestedAtUtc = DateTime.UtcNow;
        await fixture.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ArtimationJobTenantException>(() =>
            new ArtimationWorkflowRuntimeTenantService().TransitionAsync(
                fixture.Db, fixture.TargetOrganizationId, RunningCommand(fixture)));
        Assert.Equal("artimation.workflow.node.lease.invalid", error.Code);
        Assert.Equal(ArtimationWorkflowNodeStates.Ready, fixture.Root.State);
    }

    private static TransitionArtimationJobNodeCommand RunningCommand(Fixture fixture)
    {
        return new TransitionArtimationJobNodeCommand(
            fixture.Job.Id, "root", fixture.Root.ConcurrencyToken,
            ArtimationWorkflowNodeStates.Running, fixture.Attempt.Id,
            null, 0, 0, "{}", null, null)
        {
            RunnerInstanceId = fixture.Attempt.RunnerInstanceId,
            LeaseToken = fixture.Attempt.LeaseToken
        };
    }

    private static async Task<Fixture>
        CreateFixtureAsync(
            string rootState =
                ArtimationWorkflowNodeStates.Ready,
            int retryCount = 0)
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artimation-workflow-runtime-" +
                    Guid.NewGuid())
                .Options;

        var db =
            new TenantDbContext(
                options);

        var compiled =
            ArtimationWorkflowCompiler.Compile(
                ArtimationWorkflowSchemaVersions.Graph,
                """
                {
                  "graphVersion": 2,
                  "entryNodeId": "retry",
                  "nodes": [
                    {
                      "id": "retry",
                      "type": "retry",
                      "targetNode": "root",
                      "maxAttempts": 5,
                      "baseDelaySeconds": 5
                    },
                    {
                      "id": "root",
                      "type": "action",
                      "actionType": "collect.root",
                      "next": ["next"]
                    },
                    {
                      "id": "next",
                      "type": "action",
                      "actionType": "collect.next"
                    }
                  ]
                }
                """,
                "Windows",
                "test.service");

        var planJson =
            ArtimationFingerprint.CanonicalizeJson(
                JsonSerializer.Serialize(
                    compiled.Plan,
                    new JsonSerializerOptions(
                        JsonSerializerDefaults.Web)));

        var binding =
            new ArtimationExecutionBinding
            {
                ExecutionId =
                    Guid.NewGuid(),
                CorrelationId =
                    Guid.NewGuid(),
                ActorOrganizationId =
                    targetOrganizationId,
                TargetOrganizationId =
                    targetOrganizationId,
                AccessPath =
                    "DirectMember",
                ArtifactDefinitionId =
                    Guid.NewGuid(),
                ArtifactDefinitionVersionId =
                    Guid.NewGuid(),
                ArtifactDefinitionFingerprint =
                    new string('a', 64),
                ArtifactMappingFingerprint =
                    new string('b', 64),
                ArtimationDefinitionId =
                    Guid.NewGuid(),
                ArtimationVersionId =
                    Guid.NewGuid(),
                RecipeSourceType =
                    "Organization",
                RecipeOwnerOrganizationId =
                    targetOrganizationId,
                RecipeFingerprint =
                    new string('c', 64),
                ExecutablePlanSchemaVersion =
                    compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson =
                    planJson,
                ExecutablePlanFingerprint =
                    compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode =
                    compiled.Plan.CompatibilityMode,
                RunnerType =
                    "Windows",
                ServiceType =
                    "test.service",
                ConnectionId =
                    Guid.NewGuid(),
                ConnectionVersionId =
                    Guid.NewGuid(),
                ConnectionFingerprint =
                    new string('d', 64),
                CloudEnvironment =
                    "Commercial",
                DestinationProfileFingerprint =
                    new string('e', 64),
                BindingFingerprint =
                    new string('f', 64),
                AuthorizedAtUtc =
                    DateTime.UtcNow
            };

        var job =
            new ArtimationJob
            {
                ExecutionBindingId =
                    binding.Id,
                ExecutionId =
                    binding.ExecutionId,
                CorrelationId =
                    binding.CorrelationId,
                TargetOrganizationId =
                    targetOrganizationId,
                IdempotencyKey =
                    "runtime:" +
                    Guid.NewGuid()
                        .ToString("N"),
                BindingFingerprint =
                    binding.BindingFingerprint,
                ExecutablePlanSchemaVersion =
                    compiled.Plan.PlanSchemaVersion,
                ExecutablePlanJson =
                    planJson,
                ExecutablePlanFingerprint =
                    compiled.Plan.Fingerprint,
                WorkflowCompatibilityMode =
                    compiled.Plan.CompatibilityMode,
                RunnerType =
                    "Windows",
                CloudEnvironment =
                    "Commercial",
                State =
                    "Running",
                AttemptCount = 1,
                CreatedAtUtc =
                    DateTime.UtcNow,
                QueuedAtUtc =
                    DateTime.UtcNow,
                ConcurrencyToken =
                    Guid.NewGuid(),
                ExecutionBinding =
                    binding
            };

        var attempt = new ArtimationJobAttempt
        {
            JobId = job.Id,
            Job = job,
            AttemptNumber = 1,
            RunnerInstanceId = Guid.NewGuid(),
            RunnerApplicationVersion = "test",
            RunnerBuildSha256 = new string('a', 64),
            State = "Running",
            LeaseToken = Guid.NewGuid(),
            LeaseAcquiredAtUtc = DateTime.UtcNow,
            LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(5),
            StartedAtUtc = DateTime.UtcNow,
            ConcurrencyToken = Guid.NewGuid()
        };
        db.ArtimationJobAttempts.Add(attempt);

        var root =
            new ArtimationJobNodeState
            {
                JobId =
                    job.Id,
                NodeId =
                    "root",
                NodeType =
                    ArtimationWorkflowNodeTypes.Action,
                State =
                    rootState,
                RetryCount =
                    retryCount,
                CheckpointJson =
                    "{}",
                CreatedAtUtc =
                    DateTime.UtcNow,
                UpdatedAtUtc =
                    DateTime.UtcNow,
                ConcurrencyToken =
                    Guid.NewGuid(),
                Job =
                    job
            };

        db.ArtimationExecutionBindings.Add(
            binding);

        db.ArtimationJobs.Add(
            job);

        db.ArtimationJobNodeStates.Add(
            root);

        await db.SaveChangesAsync();

        return new Fixture(
            db,
            targetOrganizationId,
            job,
            root,
            attempt);
    }

    private sealed record Fixture(
        TenantDbContext Db,
        Guid TargetOrganizationId,
        ArtimationJob Job,
        ArtimationJobNodeState Root, ArtimationJobAttempt Attempt)
        : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            return Db.DisposeAsync();
        }
    }
}