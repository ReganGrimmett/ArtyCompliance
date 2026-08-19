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

        var failures =
            new List<InvalidOperationException>();

        foreach (var tenantDatabase in tenantDatabases)
        {
            try
            {
                ValidateTenantDatabase(
                    tenantDatabase);

                await _operations.MigrateAsync(
                    tenantDatabase.OrganizationId,
                    tenantDatabase.ServerHost,
                    tenantDatabase.DatabaseName,
                    cancellationToken);

                migratedCount++;
            }
            catch (OperationCanceledException)
                when (
                    cancellationToken
                        .IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failures.Add(
                    new InvalidOperationException(
                        $"Tenant migration failed for organization {tenantDatabase.OrganizationId} and database '{tenantDatabase.DatabaseName}'. Root cause: {exception.Message}",
                        exception));
            }
        }

        if (failures.Count == 1)
        {
            throw failures[0];
        }

        if (failures.Count > 1)
        {
            throw new AggregateException(
                $"Tenant migration completed with {migratedCount} successful tenant migration(s) and {failures.Count} failed tenant migration(s).",
                failures);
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
