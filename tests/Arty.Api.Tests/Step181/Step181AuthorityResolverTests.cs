using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
using Arty.Api.Services;
using Arty.Api.Services.Authority;
using Arty.Application.ProviderOperations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Step181;

public sealed class Step181AuthorityResolverTests
{
    [Fact]
    public async Task Legacy_provisioned_tenant_bootstraps_single_authority()
    {
        await using var db =
            CreateDb();

        var organization =
            Organization();

        var tenant =
            Tenant(
                organization.Id);

        db.AddRange(
            organization,
            tenant);

        await db.SaveChangesAsync();

        var resolver =
            new OrganizationDataAuthorityResolver(
                db);

        var resolved =
            await resolver.ResolveAsync(
                organization.Id);

        Assert.Equal(
            tenant.Id,
            resolved.InstanceId);

        Assert.Equal(
            1,
            resolved.AuthorityEpoch);

        Assert.Equal(
            1,
            await db.OrganizationAuthorityStates
                .CountAsync());

        Assert.Equal(
            1,
            await db.OrganizationDataInstances
                .CountAsync());
    }

    [Fact]
    public async Task Missing_registration_fails_closed()
    {
        await using var db =
            CreateDb();

        var organization =
            Organization();

        db.Organizations.Add(
            organization);

        await db.SaveChangesAsync();

        var resolver =
            new OrganizationDataAuthorityResolver(
                db);

        await Assert.ThrowsAsync<
            OrganizationDataAuthorityUnavailableException>(
                () =>
                    resolver.ResolveAsync(
                        organization.Id));
    }

    [Theory]
    [InlineData(
        OrganizationAuthorityStatuses.Transitioning)]
    [InlineData(
        OrganizationAuthorityStatuses.ReconciliationRequired)]
    public async Task Unstable_authority_fails_closed(
        string status)
    {
        await using var db =
            CreateDb();

        var organization =
            Organization();

        var instance =
            Instance(
                organization.Id);

        var state =
            State(
                organization.Id,
                instance.Id);

        state.Status =
            status;

        if (
            status ==
                OrganizationAuthorityStatuses.Transitioning)
        {
            state.PendingTransitionId =
                Guid.NewGuid();
        }

        db.AddRange(
            organization,
            instance,
            state);

        await db.SaveChangesAsync();

        var resolver =
            new OrganizationDataAuthorityResolver(
                db);

        await Assert.ThrowsAsync<
            OrganizationDataAuthorityUnavailableException>(
                () =>
                    resolver.ResolveAsync(
                        organization.Id));
    }

    [Fact]
    public async Task Stable_authority_resolves_only_current_working_instance()
    {
        await using var db =
            CreateDb();

        var organization =
            Organization();

        var current =
            Instance(
                organization.Id);

        var replica =
            Instance(
                organization.Id);

        replica.Purpose =
            OrganizationDataInstancePurposes.Replica;

        replica.SourceInstanceId =
            current.Id;

        var state =
            State(
                organization.Id,
                current.Id);

        db.AddRange(
            organization,
            current,
            replica,
            state);

        await db.SaveChangesAsync();

        var resolver =
            new OrganizationDataAuthorityResolver(
                db);

        var resolved =
            await resolver.ResolveAsync(
                organization.Id);

        Assert.Equal(
            current.Id,
            resolved.InstanceId);

        Assert.NotEqual(
            replica.Id,
            resolved.InstanceId);
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "step181-resolver-" +
                    Guid.NewGuid())
                .Options;

        return new ArtyDbContext(
            options);
    }

    private static Organization Organization()
    {
        return new Organization
        {
            Id =
                Guid.NewGuid(),

            Name =
                "Authority Test Organization",

            Slug =
                "authority-" +
                Guid.NewGuid().ToString("N"),

            IsActive =
                true
        };
    }

    private static TenantDatabase Tenant(
        Guid organizationId)
    {
        return new TenantDatabase
        {
            Id =
                Guid.NewGuid(),

            OrganizationId =
                organizationId,

            DatabaseName =
                TenantDatabaseConventions
                    .GetDatabaseName(
                        organizationId),

            ServerHost =
                "localhost",

            ProvisioningStatus =
                TenantProvisioningStatuses.Provisioned
        };
    }

    private static OrganizationDataInstance Instance(
        Guid organizationId)
    {
        return new OrganizationDataInstance
        {
            OrganizationId =
                organizationId,

            RegistrationIdempotencyKey =
                Guid.NewGuid(),

            HostingModel =
                OrganizationDataHostingModels.Hosted,

            Purpose =
                OrganizationDataInstancePurposes.Working,

            LifecycleState =
                OrganizationDataInstanceLifecycleStates.Ready,

            ServerHost =
                "db.example.test",

            DatabaseName =
                "arty_test_" +
                Guid.NewGuid().ToString("N"),

            StorageBindingKey =
                "default",

            RegisteredAccessPath =
                "Test"
        };
    }

    private static OrganizationAuthorityState State(
        Guid organizationId,
        Guid instanceId)
    {
        return new OrganizationAuthorityState
        {
            OrganizationId =
                organizationId,

            CurrentInstanceId =
                instanceId,

            AuthorityEpoch =
                1,

            Status =
                OrganizationAuthorityStatuses.Stable
        };
    }
}