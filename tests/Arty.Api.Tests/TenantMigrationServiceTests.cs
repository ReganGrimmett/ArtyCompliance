using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Tenants;

public sealed class TenantMigrationServiceTests
{
    [Fact]
    public async Task MigrateAll_MigratesOnlyProvisionedTenants()
    {
        await using var db =
            CreateDb();

        var provisionedOne =
            CreateTenantDatabase(
                TenantProvisioningStatuses.Provisioned);

        var provisionedTwo =
            CreateTenantDatabase(
                TenantProvisioningStatuses.Provisioned);

        db.TenantDatabases.AddRange(
            provisionedOne,
            provisionedTwo,
            CreateTenantDatabase(
                TenantProvisioningStatuses.Pending),
            CreateTenantDatabase(
                TenantProvisioningStatuses.Failed),
            CreateTenantDatabase(
                TenantProvisioningStatuses.Provisioning));

        await db.SaveChangesAsync();

        var operations =
            new FakeMigrationOperations();

        var service =
            new TenantMigrationService(
                db,
                operations);

        var migrated =
            await service.MigrateAllAsync();

        Assert.Equal(
            2,
            migrated);

        Assert.Equal(
            2,
            operations.Calls.Count);

        Assert.Contains(
            operations.Calls,
            x =>
                x.DatabaseName ==
                    provisionedOne.DatabaseName);

        Assert.Contains(
            operations.Calls,
            x =>
                x.DatabaseName ==
                    provisionedTwo.DatabaseName);
    }

    [Fact]
    public async Task MigrateAll_RejectsMismatchedDatabaseBoundary()
    {
        await using var db =
            CreateDb();

        var tenant =
            CreateTenantDatabase(
                TenantProvisioningStatuses.Provisioned);

        tenant.DatabaseName =
            "arty_tenant_wrong_boundary";

        db.TenantDatabases.Add(
            tenant);

        await db.SaveChangesAsync();

        var operations =
            new FakeMigrationOperations();

        var service =
            new TenantMigrationService(
                db,
                operations);

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    service.MigrateAllAsync());

        Assert.Contains(
            "organization boundary",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);

        Assert.Empty(
            operations.Calls);
    }

    [Fact]
    public async Task MigrateAll_RejectsMissingServerHost()
    {
        await using var db =
            CreateDb();

        var tenant =
            CreateTenantDatabase(
                TenantProvisioningStatuses.Provisioned);

        tenant.ServerHost =
            " ";

        db.TenantDatabases.Add(
            tenant);

        await db.SaveChangesAsync();

        var operations =
            new FakeMigrationOperations();

        var service =
            new TenantMigrationService(
                db,
                operations);

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    service.MigrateAllAsync());

        Assert.Contains(
            "server metadata",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);

        Assert.Empty(
            operations.Calls);
    }

    [Fact]
    public async Task MigrateAll_WrapsFailureWithTenantAttribution()
    {
        await using var db =
            CreateDb();

        var tenant =
            CreateTenantDatabase(
                TenantProvisioningStatuses.Provisioned);

        db.TenantDatabases.Add(
            tenant);

        await db.SaveChangesAsync();

        var originalException =
            new InvalidOperationException(
                "simulated migration failure");

        var operations =
            new FakeMigrationOperations
            {
                ExceptionToThrow =
                    originalException
            };

        var service =
            new TenantMigrationService(
                db,
                operations);

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                () =>
                    service.MigrateAllAsync());

        Assert.Contains(
            tenant.OrganizationId.ToString(),
            exception.Message,
            StringComparison.Ordinal);

        Assert.Contains(
            tenant.DatabaseName,
            exception.Message,
            StringComparison.Ordinal);

        Assert.Same(
            originalException,
            exception.InnerException);
    }

    [Fact]
    public async Task MigrateAll_WithNoProvisionedTenants_ReturnsZero()
    {
        await using var db =
            CreateDb();

        db.TenantDatabases.AddRange(
            CreateTenantDatabase(
                TenantProvisioningStatuses.Pending),
            CreateTenantDatabase(
                TenantProvisioningStatuses.Failed));

        await db.SaveChangesAsync();

        var operations =
            new FakeMigrationOperations();

        var service =
            new TenantMigrationService(
                db,
                operations);

        var migrated =
            await service.MigrateAllAsync();

        Assert.Equal(
            0,
            migrated);

        Assert.Empty(
            operations.Calls);
    }

    private static TenantDatabase
        CreateTenantDatabase(
            string status)
    {
        var organizationId =
            Guid.NewGuid();

        return new TenantDatabase
        {
            OrganizationId =
                organizationId,

            DatabaseName =
                TenantDatabaseConventions
                    .GetDatabaseName(
                        organizationId),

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

    private sealed class FakeMigrationOperations
        : ITenantDatabaseMigrationOperations
    {
        public List<MigrationCall>
            Calls { get; } = new();

        public Exception?
            ExceptionToThrow
        {
            get;
            init;
        }

        public Task MigrateAsync(
            Guid organizationId,
            string serverHost,
            string databaseName,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(
                new MigrationCall(
                    serverHost,
                    databaseName));

            if (ExceptionToThrow is not null)
            {
                return Task.FromException(
                    ExceptionToThrow);
            }

            return Task.CompletedTask;
        }
    }

    private sealed record MigrationCall(
        string ServerHost,
        string DatabaseName);
}
