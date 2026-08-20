using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class
    ArtimationRunnerCapacityLeaseServiceTests
{
    [Fact]
    public async Task Acquisition_persists_capacity_lease()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                2);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var result =
            await AcquireAsync(
                service,
                runner);

        Assert.NotNull(result);

        Assert.Equal(
            1,
            await db.ArtimationRunnerCapacityLeases
                .CountAsync());

        Assert.Null(
            result!.ReleasedAtUtc);
    }

    [Fact]
    public async Task Capacity_limit_is_global_across_target_organizations()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                1);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var first =
            await AcquireAsync(
                service,
                runner,
                targetOrganizationId:
                    Guid.NewGuid());

        var second =
            await AcquireAsync(
                service,
                runner,
                targetOrganizationId:
                    Guid.NewGuid());

        Assert.NotNull(first);
        Assert.Null(second);
    }

    [Fact]
    public async Task Release_frees_runner_capacity()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                1);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var target =
            Guid.NewGuid();

        var first =
            await AcquireAsync(
                service,
                runner,
                target);

        Assert.NotNull(first);

        Assert.True(
            await service.ReleaseAsync(
                runner.RunnerInstanceId,
                first!.TargetOrganizationId,
                first.JobId,
                first.AttemptId,
                first.LeaseToken,
                "test.completed"));

        var second =
            await AcquireAsync(
                service,
                runner,
                Guid.NewGuid());

        Assert.NotNull(second);
    }

    [Fact]
    public async Task Expired_capacity_is_reclaimed()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                1);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var first =
            await AcquireAsync(
                service,
                runner);

        Assert.NotNull(first);

        var persisted =
            await db.ArtimationRunnerCapacityLeases
                .SingleAsync(
                    value =>
                        value.Id ==
                            first!.Id);

        persisted.ExpiresAtUtc =
            DateTime.UtcNow.AddSeconds(-1);

        await db.SaveChangesAsync();

        var second =
            await AcquireAsync(
                service,
                runner,
                Guid.NewGuid());

        Assert.NotNull(second);

        Assert.NotNull(
            persisted.ReleasedAtUtc);

        Assert.Equal(
            "capacity.expired",
            persisted.ReleaseReason);
    }

    [Fact]
    public async Task Heartbeat_renews_capacity_expiry()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                1);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var lease =
            await AcquireAsync(
                service,
                runner);

        Assert.NotNull(lease);

        var extended =
            DateTime.UtcNow.AddMinutes(5);

        Assert.True(
            await service.RenewAsync(
                runner.RunnerInstanceId,
                lease!.TargetOrganizationId,
                lease.JobId,
                lease.AttemptId,
                lease.LeaseToken,
                extended));

        var persisted =
            await db.ArtimationRunnerCapacityLeases
                .SingleAsync(
                    value =>
                        value.Id ==
                            lease.Id);

        Assert.Equal(
            extended,
            persisted.ExpiresAtUtc);
    }

    [Fact]
    public async Task Wrong_lease_token_cannot_release_capacity()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                1);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var lease =
            await AcquireAsync(
                service,
                runner);

        Assert.NotNull(lease);

        var exception =
            await Assert.ThrowsAsync<
                ArtimationDispatchException>(
                    () =>
                        service.ReleaseAsync(
                            runner.RunnerInstanceId,
                            lease!.TargetOrganizationId,
                            lease.JobId,
                            lease.AttemptId,
                            Guid.NewGuid(),
                            "test.invalid"));

        Assert.Equal(
            "artimation.capacity.lease.mismatch",
            exception.Code);
    }

    [Fact]
    public async Task Same_attempt_acquisition_is_idempotent()
    {
        await using var db =
            CreateDb();

        var runner =
            await RegisterAsync(
                db,
                2);

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var target =
            Guid.NewGuid();

        var job =
            Guid.NewGuid();

        var attempt =
            Guid.NewGuid();

        var leaseToken =
            Guid.NewGuid();

        var expires =
            DateTime.UtcNow.AddMinutes(1);

        var first =
            await service.TryAcquireAsync(
                runner.RunnerInstanceId,
                runner.ConcurrencyToken,
                target,
                job,
                attempt,
                leaseToken,
                expires);

        var second =
            await service.TryAcquireAsync(
                runner.RunnerInstanceId,
                runner.ConcurrencyToken,
                target,
                job,
                attempt,
                leaseToken,
                expires);

        Assert.NotNull(first);
        Assert.NotNull(second);

        Assert.Equal(
            first!.Id,
            second!.Id);

        Assert.Equal(
            1,
            await db.ArtimationRunnerCapacityLeases
                .CountAsync());
    }

    [Fact]
    public async Task Incompatible_runner_protocol_cannot_acquire_capacity()
    {
        await using var db =
            CreateDb();

        var registry =
            new ArtimationRunnerRegistryService(
                db);

        var runner =
            await registry.RegisterOrUpdateAsync(
                Draft(
                    1) with
                {
                    ProtocolVersion =
                        ArtimationProtocol
                            .CurrentVersion + 1
                });

        var service =
            new ArtimationRunnerCapacityLeaseService(
                db);

        var result =
            await AcquireAsync(
                service,
                runner);

        Assert.Null(result);

        Assert.Equal(
            0,
            await db.ArtimationRunnerCapacityLeases
                .CountAsync());
    }

    private static async Task<
        ArtimationRunnerDescriptor>
        RegisterAsync(
            ArtyDbContext db,
            int maxConcurrentJobs)
    {
        var registry =
            new ArtimationRunnerRegistryService(
                db);

        return
            await registry.RegisterOrUpdateAsync(
                Draft(
                    maxConcurrentJobs));
    }

    private static Task<
        ArtimationRunnerCapacityLeaseState?>
        AcquireAsync(
            ArtimationRunnerCapacityLeaseService
                service,
            ArtimationRunnerDescriptor runner,
            Guid? targetOrganizationId = null)
    {
        return service.TryAcquireAsync(
            runner.RunnerInstanceId,
            runner.ConcurrencyToken,
            targetOrganizationId ??
                Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            DateTime.UtcNow.AddMinutes(1));
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "artimation-capacity-" +
                    Guid.NewGuid())
                .Options;

        return
            new ArtyDbContext(
                options);
    }

    private static
        ArtimationRunnerRegistrationDraft Draft(
            int maxConcurrentJobs)
    {
        return
            new ArtimationRunnerRegistrationDraft(
                Guid.NewGuid(),
                ArtimationRunnerTypes.Web,
                ArtimationRunnerScopes.Hosted,
                null,
                new[]
                {
                    TechnologyCloudEnvironments
                        .Commercial
                },
                "1.0.0",
                new string(
                    'a',
                    64),
                ArtimationProtocol.CurrentVersion,
                maxConcurrentJobs);
    }
}