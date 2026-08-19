using Arty.Api.Data;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerRegistryServiceTests
{
    [Fact]
    public async Task Runner_registration_is_persisted()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtimationRunnerRegistryService(db);

        var created =
            await service.RegisterOrUpdateAsync(
                HostedDraft());

        Assert.NotEqual(
            Guid.Empty,
            created.Id);

        Assert.True(created.IsEnabled);

        Assert.Equal(
            1,
            await db
                .ArtimationRunnerRegistrations
                .CountAsync());
    }

    [Fact]
    public async Task Runner_update_requires_current_token()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtimationRunnerRegistryService(db);

        var created =
            await service.RegisterOrUpdateAsync(
                HostedDraft());

        await Assert.ThrowsAsync<
            Arty.Api.Data.Tenant.Artimation
                .ArtimationRunnerRegistryException>(
                () =>
                    service.RegisterOrUpdateAsync(
                        HostedDraft() with
                        {
                            RunnerInstanceId =
                                created.RunnerInstanceId
                        },
                        Guid.NewGuid()));
    }

    [Fact]
    public async Task Hosted_runner_is_eligible_for_matching_type_and_cloud()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtimationRunnerRegistryService(db);

        var created =
            await service.RegisterOrUpdateAsync(
                HostedDraft());

        var eligible =
            await service.GetEligibleAsync(
                created.RunnerInstanceId,
                Guid.NewGuid(),
                Guid.NewGuid(),
                "DirectMember",
                ArtimationRunnerTypes.Web,
                TechnologyCloudEnvironments.Commercial,
                DateTime.UtcNow);

        Assert.NotNull(eligible);
    }

    [Fact]
    public async Task Organization_runner_cannot_escape_its_target()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtimationRunnerRegistryService(db);

        var organizationId =
            Guid.NewGuid();

        var created =
            await service.RegisterOrUpdateAsync(
                HostedDraft() with
                {
                    ScopeType =
                        ArtimationRunnerScopes.Organization,
                    ScopeOrganizationId =
                        organizationId
                });

        var eligible =
            await service.GetEligibleAsync(
                created.RunnerInstanceId,
                organizationId,
                Guid.NewGuid(),
                "DirectMember",
                ArtimationRunnerTypes.Web,
                TechnologyCloudEnvironments.Commercial,
                DateTime.UtcNow);

        Assert.Null(eligible);
    }

    [Fact]
    public async Task Provider_runner_requires_matching_provider_delegation()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtimationRunnerRegistryService(db);

        var providerId =
            Guid.NewGuid();

        var targetId =
            Guid.NewGuid();

        var created =
            await service.RegisterOrUpdateAsync(
                HostedDraft() with
                {
                    ScopeType =
                        ArtimationRunnerScopes.Provider,
                    ScopeOrganizationId =
                        providerId
                });

        var eligible =
            await service.GetEligibleAsync(
                created.RunnerInstanceId,
                providerId,
                targetId,
                "ProviderDelegated",
                ArtimationRunnerTypes.Web,
                TechnologyCloudEnvironments.Commercial,
                DateTime.UtcNow);

        Assert.NotNull(eligible);
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "artimation-runner-" +
                    Guid.NewGuid())
                .Options;

        return new ArtyDbContext(options);
    }

    private static ArtimationRunnerRegistrationDraft
        HostedDraft()
    {
        return new ArtimationRunnerRegistrationDraft(
            Guid.NewGuid(),
            ArtimationRunnerTypes.Web,
            ArtimationRunnerScopes.Hosted,
            null,
            new[]
            {
                TechnologyCloudEnvironments.Commercial,
                TechnologyCloudEnvironments.GCCHigh
            },
            "1.0.0",
            new string('a', 64),
            1,
            4);
    }
}