using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Tenants;

public sealed class TenantProvisioningServiceTests
{
    [Fact]
    public async Task NewTenant_TransitionsToProvisioned()
    {
        await using var db =
            CreateDb();

        var organization =
            await CreateOrganizationAsync(
                db);

        var operations =
            new FakeProvisioningOperations();

        var service =
            CreateService(
                db,
                operations);

        var result =
            await service.ProvisionAsync(
                organization);

        Assert.Equal(
            TenantProvisioningStatuses.Provisioned,
            result.ProvisioningStatus);

        Assert.Equal(
            TenantDatabaseConventions
                .GetDatabaseName(
                    organization.Id),
            result.DatabaseName);

        Assert.Equal(
            "tenant-host",
            result.ServerHost);

        Assert.Equal(
            1,
            operations.CallCount);

        Assert.Single(
            db.TenantDatabases);
    }

    [Fact]
    public async Task FailedProvisioning_IsPersistedAsFailed()
    {
        await using var db =
            CreateDb();

        var organization =
            await CreateOrganizationAsync(
                db);

        var operations =
            new FakeProvisioningOperations
            {
                ExceptionToThrow =
                    new InvalidOperationException(
                        "simulated provisioning failure")
            };

        var service =
            CreateService(
                db,
                operations);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
            () =>
                service.ProvisionAsync(
                    organization));

        var tenantDatabase =
            await db.TenantDatabases
                .SingleAsync();

        Assert.Equal(
            TenantProvisioningStatuses.Failed,
            tenantDatabase.ProvisioningStatus);
    }

    [Fact]
    public async Task FailedTenant_CanBeRetried()
    {
        await using var db =
            CreateDb();

        var organization =
            await CreateOrganizationAsync(
                db);

        db.TenantDatabases.Add(
            CreateTenantDatabase(
                organization,
                TenantProvisioningStatuses.Failed));

        await db.SaveChangesAsync();

        var operations =
            new FakeProvisioningOperations();

        var service =
            CreateService(
                db,
                operations);

        var result =
            await service.ProvisionAsync(
                organization);

        Assert.Equal(
            TenantProvisioningStatuses.Provisioned,
            result.ProvisioningStatus);

        Assert.Equal(
            1,
            operations.CallCount);
    }

    [Fact]
    public async Task InterruptedProvisioning_CanBeRetried()
    {
        await using var db =
            CreateDb();

        var organization =
            await CreateOrganizationAsync(
                db);

        db.TenantDatabases.Add(
            CreateTenantDatabase(
                organization,
                TenantProvisioningStatuses.Provisioning));

        await db.SaveChangesAsync();

        var operations =
            new FakeProvisioningOperations();

        var service =
            CreateService(
                db,
                operations);

        var result =
            await service.ProvisionAsync(
                organization);

        Assert.Equal(
            TenantProvisioningStatuses.Provisioned,
            result.ProvisioningStatus);

        Assert.Equal(
            1,
            operations.CallCount);
    }

    [Fact]
    public async Task ProvisionedTenant_IsIdempotent()
    {
        await using var db =
            CreateDb();

        var organization =
            await CreateOrganizationAsync(
                db);

        db.TenantDatabases.Add(
            CreateTenantDatabase(
                organization,
                TenantProvisioningStatuses.Provisioned));

        await db.SaveChangesAsync();

        var operations =
            new FakeProvisioningOperations();

        var service =
            CreateService(
                db,
                operations);

        var result =
            await service.ProvisionAsync(
                organization);

        Assert.Equal(
            TenantProvisioningStatuses.Provisioned,
            result.ProvisioningStatus);

        Assert.Equal(
            0,
            operations.CallCount);
    }

    [Fact]
    public async Task MismatchedDatabaseMetadata_FailsClosed()
    {
        await using var db =
            CreateDb();

        var organization =
            await CreateOrganizationAsync(
                db);

        db.TenantDatabases.Add(
            new TenantDatabase
            {
                OrganizationId =
                    organization.Id,

                DatabaseName =
                    "arty_tenant_wrong_boundary",

                ServerHost =
                    "tenant-host",

                ProvisioningStatus =
                    TenantProvisioningStatuses.Failed
            });

        await db.SaveChangesAsync();

        var operations =
            new FakeProvisioningOperations();

        var service =
            CreateService(
                db,
                operations);

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    service.ProvisionAsync(
                        organization));

        Assert.Contains(
            "organization boundary",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);

        Assert.Equal(
            0,
            operations.CallCount);
    }

    private static TenantProvisioningService
        CreateService(
            ArtyDbContext db,
            ITenantDatabaseProvisioningOperations operations)
    {
        var configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] =
                            "Host=tenant-host;Database=arty_control;Username=test;Password=test"
                    })
                .Build();

        return new TenantProvisioningService(
            db,
            configuration,
            operations);
    }

    private static async Task<Organization>
        CreateOrganizationAsync(
            ArtyDbContext db)
    {
        var organization =
            new Organization
            {
                Name =
                    "Tenant Test Organization",

                Slug =
                    $"tenant-test-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        db.Organizations.Add(
            organization);

        await db.SaveChangesAsync();

        return organization;
    }

    private static TenantDatabase
        CreateTenantDatabase(
            Organization organization,
            string status)
    {
        return new TenantDatabase
        {
            OrganizationId =
                organization.Id,

            DatabaseName =
                TenantDatabaseConventions
                    .GetDatabaseName(
                        organization.Id),

            ServerHost =
                "tenant-host",

            ProvisioningStatus =
                status
        };
    }

    private static ArtyDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new ArtyDbContext(
            options);
    }

    private sealed class FakeProvisioningOperations
        : ITenantDatabaseProvisioningOperations
    {
        public int CallCount { get; private set; }

        public Exception? ExceptionToThrow
        {
            get;
            init;
        }

        public Task ProvisionAsync(
            Guid organizationId,
            string serverHost,
            string databaseName,
            CancellationToken cancellationToken = default)
        {
            CallCount++;

            if (ExceptionToThrow is not null)
            {
                return Task.FromException(
                    ExceptionToThrow);
            }

            return Task.CompletedTask;
        }
    }
}
