using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services;

public sealed class TenantMigrationService
{
    private readonly ArtyDbContext
        _controlPlaneDb;

    private readonly ITenantDatabaseMigrationOperations
        _operations;

    public TenantMigrationService(
        ArtyDbContext controlPlaneDb,
        ITenantDatabaseMigrationOperations operations)
    {
        _controlPlaneDb =
            controlPlaneDb;

        _operations =
            operations;
    }

    public async Task<int> MigrateAllAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantDatabases =
            await _controlPlaneDb.TenantDatabases
                .AsNoTracking()
                .Where(x =>
                    x.ProvisioningStatus ==
                        TenantProvisioningStatuses.Provisioned)
                .OrderBy(x =>
                    x.OrganizationId)
                .ToListAsync(
                    cancellationToken);

        var migratedCount =
            0;

        foreach (var tenantDatabase in tenantDatabases)
        {
            ValidateTenantDatabase(
                tenantDatabase);

            try
            {
                await _operations.MigrateAsync(
                    tenantDatabase.OrganizationId,
                    tenantDatabase.ServerHost,
                    tenantDatabase.DatabaseName,
                    cancellationToken);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Tenant migration failed for organization {tenantDatabase.OrganizationId} and database '{tenantDatabase.DatabaseName}'.",
                    exception);
            }

            migratedCount++;
        }

        return migratedCount;
    }

    private static void ValidateTenantDatabase(
        TenantDatabase tenantDatabase)
    {
        if (tenantDatabase.OrganizationId ==
            Guid.Empty)
        {
            throw new InvalidOperationException(
                "Tenant database metadata contains an empty organization ID.");
        }

        if (!string.Equals(
                tenantDatabase.ProvisioningStatus,
                TenantProvisioningStatuses.Provisioned,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Only provisioned tenant databases may be migrated.");
        }

        if (!TenantDatabaseConventions
                .IsExpectedDatabaseName(
                    tenantDatabase.OrganizationId,
                    tenantDatabase.DatabaseName))
        {
            throw new InvalidOperationException(
                "Tenant database metadata failed organization boundary validation.");
        }

        if (string.IsNullOrWhiteSpace(
                tenantDatabase.ServerHost))
        {
            throw new InvalidOperationException(
                "Tenant database server metadata is invalid.");
        }
    }
}
