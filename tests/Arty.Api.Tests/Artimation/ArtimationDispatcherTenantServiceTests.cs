using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationDispatcherTenantServiceTests
{
    [Fact]
    public async Task Claim_creates_single_leased_attempt()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var lease =
            await fixture.Dispatcher.ClaimNextAsync(
                fixture.JobFixture.Db,
                fixture.JobFixture.TargetOrganizationId,
                fixture.Runner.RunnerInstanceId);

        Assert.NotNull(lease);
        Assert.Equal(1, lease.AttemptNumber);

        Assert.Equal(
            1,
            await fixture.JobFixture.Db
                .ArtimationJobAttempts
                .CountAsync());
    }

    [Fact]
    public async Task Wrong_runner_type_does_not_claim_job()
    {
        await using var fixture =
            await CreateFixtureAsync(
                runnerType:
                    ArtimationRunnerTypes.Windows);

        var lease =
            await fixture.Dispatcher.ClaimNextAsync(
                fixture.JobFixture.Db,
                fixture.JobFixture.TargetOrganizationId,
                fixture.Runner.RunnerInstanceId);

        Assert.Null(lease);
    }

    [Fact]
    public async Task Start_moves_job_and_attempt_to_running()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var lease =
            Assert.IsType<ArtimationDispatchLease>(
                await fixture.Dispatcher
                    .ClaimNextAsync(
                        fixture.JobFixture.Db,
                        fixture.JobFixture
                            .TargetOrganizationId,
                        fixture.Runner
                            .RunnerInstanceId));

        var result =
            await fixture.Dispatcher.StartAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken);

        Assert.Equal(
            ArtimationJobStates.Running,
            result.JobState);

        Assert.Equal(
            ArtimationAttemptStates.Running,
            result.AttemptState);
    }

    [Fact]
    public async Task Heartbeat_renews_live_lease()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var lease =
            Assert.IsType<ArtimationDispatchLease>(
                await fixture.Dispatcher
                    .ClaimNextAsync(
                        fixture.JobFixture.Db,
                        fixture.JobFixture
                            .TargetOrganizationId,
                        fixture.Runner
                            .RunnerInstanceId));

        var originalExpiry =
            lease.LeaseExpiresAtUtc;

        _ =
            await fixture.Dispatcher.StartAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken);

        await Task.Delay(10);

        var heartbeat =
            await fixture.Dispatcher
                .HeartbeatAsync(
                    fixture.JobFixture.Db,
                    lease.JobId,
                    lease.AttemptId,
                    lease.RunnerInstanceId,
                    lease.LeaseToken);

        Assert.True(
            heartbeat.LeaseExpiresAtUtc >
            originalExpiry);
    }

    [Fact]
    public async Task Successful_completion_is_terminal()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var lease =
            await ClaimAndStartAsync(
                fixture);

        var result =
            await fixture.Dispatcher.CompleteAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken,
                new ArtimationAttemptCompletion(
                    true,
                    false,
                    null,
                    null));

        Assert.Equal(
            ArtimationJobStates.Succeeded,
            result.State);
    }

    [Fact]
    public async Task Retryable_failure_requeues_when_attempts_remain()
    {
        await using var fixture =
            await CreateFixtureAsync(
                maxAttempts: 3);

        var lease =
            await ClaimAndStartAsync(
                fixture);

        var result =
            await fixture.Dispatcher.CompleteAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken,
                new ArtimationAttemptCompletion(
                    false,
                    true,
                    "temporary",
                    "Transient target error"));

        Assert.Equal(
            ArtimationJobStates.Queued,
            result.State);

        Assert.NotNull(
            result.NextAttemptAtUtc);
    }

    [Fact]
    public async Task Nonretryable_failure_is_terminal()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var lease =
            await ClaimAndStartAsync(
                fixture);

        var result =
            await fixture.Dispatcher.CompleteAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken,
                new ArtimationAttemptCompletion(
                    false,
                    false,
                    "policy.denied",
                    "Policy denied"));

        Assert.Equal(
            ArtimationJobStates.Failed,
            result.State);
    }

    [Fact]
    public async Task Cancellation_before_start_prevents_execution()
    {
        await using var fixture =
            await CreateFixtureAsync();

        var lease =
            Assert.IsType<ArtimationDispatchLease>(
                await fixture.Dispatcher
                    .ClaimNextAsync(
                        fixture.JobFixture.Db,
                        fixture.JobFixture
                            .TargetOrganizationId,
                        fixture.Runner
                            .RunnerInstanceId));

        var service =
            new ArtimationJobTenantService();

        var job =
            await fixture.JobFixture.Db
                .ArtimationJobs
                .AsNoTracking()
                .SingleAsync();

        _ =
            await service.CancelAsync(
                fixture.JobFixture.Db,
                fixture.JobFixture.TargetOrganizationId,
                new CancelArtimationJobCommand(
                    job.Id,
                    job.ConcurrencyToken,
                    fixture.JobFixture.Actor));

        var result =
            await fixture.Dispatcher.StartAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken);

        Assert.Equal(
            ArtimationJobStates.Cancelled,
            result.JobState);
    }

    [Fact]
    public async Task Expired_running_attempt_requeues_when_attempts_remain()
    {
        await using var fixture =
            await CreateFixtureAsync(
                maxAttempts: 3);

        var lease =
            await ClaimAndStartAsync(
                fixture);

        var attempt =
            await fixture.JobFixture.Db
                .ArtimationJobAttempts
                .SingleAsync(
                    value =>
                        value.Id ==
                            lease.AttemptId);

        attempt.LeaseExpiresAtUtc =
            DateTime.UtcNow.AddSeconds(-1);

        await fixture.JobFixture.Db
            .SaveChangesAsync();

        var recovered =
            await fixture.Dispatcher
                .RecoverExpiredAsync(
                    fixture.JobFixture.Db,
                    fixture.JobFixture
                        .TargetOrganizationId);

        Assert.Equal(1, recovered);

        var job =
            await fixture.JobFixture.Db
                .ArtimationJobs
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ArtimationJobStates.Queued,
            job.State);
    }

    [Fact]
    public async Task Expired_final_attempt_becomes_failed()
    {
        await using var fixture =
            await CreateFixtureAsync(
                maxAttempts: 1);

        var lease =
            await ClaimAndStartAsync(
                fixture);

        var attempt =
            await fixture.JobFixture.Db
                .ArtimationJobAttempts
                .SingleAsync(
                    value =>
                        value.Id ==
                            lease.AttemptId);

        attempt.LeaseExpiresAtUtc =
            DateTime.UtcNow.AddSeconds(-1);

        await fixture.JobFixture.Db
            .SaveChangesAsync();

        _ =
            await fixture.Dispatcher
                .RecoverExpiredAsync(
                    fixture.JobFixture.Db,
                    fixture.JobFixture
                        .TargetOrganizationId);

        var job =
            await fixture.JobFixture.Db
                .ArtimationJobs
                .AsNoTracking()
                .SingleAsync();

        Assert.Equal(
            ArtimationJobStates.Failed,
            job.State);
    }

    private static async Task<ArtimationDispatchLease>
        ClaimAndStartAsync(
            DispatcherFixture fixture)
    {
        var lease =
            Assert.IsType<ArtimationDispatchLease>(
                await fixture.Dispatcher
                    .ClaimNextAsync(
                        fixture.JobFixture.Db,
                        fixture.JobFixture
                            .TargetOrganizationId,
                        fixture.Runner
                            .RunnerInstanceId));

        _ =
            await fixture.Dispatcher.StartAsync(
                fixture.JobFixture.Db,
                lease.JobId,
                lease.AttemptId,
                lease.RunnerInstanceId,
                lease.LeaseToken);

        return lease;
    }

    private static async Task<DispatcherFixture>
        CreateFixtureAsync(
            int maxAttempts = 3,
            string runnerType =
                ArtimationRunnerTypes.Web)
    {
        var jobFixture =
            await ArtimationJobTenantServiceTests
                .CreateFixtureAsync(
                    maxAttempts);

        var jobService =
            new ArtimationJobTenantService();

        _ =
            await jobService.CreateAsync(
                jobFixture.Db,
                jobFixture.TargetOrganizationId,
                jobFixture.CreateCommand());

        var controlDb =
            CreateControlDb();

        var registry =
            new ArtimationRunnerRegistryService(
                controlDb);

        var runner =
            await registry.RegisterOrUpdateAsync(
                new ArtimationRunnerRegistrationDraft(
                    Guid.NewGuid(),
                    runnerType,
                    ArtimationRunnerScopes.Hosted,
                    null,
                    new[]
                    {
                        TechnologyCloudEnvironments
                            .Commercial
                    },
                    "1.0.0",
                    new string('9', 64),
                    1,
                    4));

        var dispatcher =
            new ArtimationDispatcherTenantService(
                registry);

        return new DispatcherFixture(
            jobFixture,
            controlDb,
            runner,
            dispatcher);
    }

    private static ArtyDbContext CreateControlDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "artimation-dispatch-control-" +
                    Guid.NewGuid())
                .Options;

        return new ArtyDbContext(options);
    }

    private sealed class DispatcherFixture
        : IAsyncDisposable
    {
        public DispatcherFixture(
            ArtimationJobTenantServiceTests.JobFixture
                jobFixture,
            ArtyDbContext controlDb,
            ArtimationRunnerDescriptor runner,
            ArtimationDispatcherTenantService
                dispatcher)
        {
            JobFixture = jobFixture;
            ControlDb = controlDb;
            Runner = runner;
            Dispatcher = dispatcher;
        }

        public ArtimationJobTenantServiceTests.JobFixture
            JobFixture { get; }

        public ArtyDbContext ControlDb { get; }

        public ArtimationRunnerDescriptor Runner
        {
            get;
        }

        public ArtimationDispatcherTenantService
            Dispatcher { get; }

        public async ValueTask DisposeAsync()
        {
            await JobFixture.DisposeAsync();
            await ControlDb.DisposeAsync();
        }
    }
}