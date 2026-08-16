using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public sealed class TenantProvisioningService
{
    private readonly ArtyDbContext _db;
    private readonly IConfiguration _configuration;

    private readonly ITenantDatabaseProvisioningOperations
        _operations;

    public TenantProvisioningService(
        ArtyDbContext db,
        IConfiguration configuration,
        ITenantDatabaseProvisioningOperations operations)
    {
        _db =
            db;

        _configuration =
            configuration;

        _operations =
            operations;
    }

    public async Task<TenantDatabase> ProvisionAsync(
        Organization organization,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            organization);

        if (organization.Id == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid organization ID is required for tenant provisioning.");
        }

        if (!organization.IsActive)
        {
            throw new InvalidOperationException(
                "Tenant databases cannot be provisioned for inactive organizations.");
        }

        var expectedDatabaseName =
            TenantDatabaseConventions.GetDatabaseName(
                organization.Id);

        var serverHost =
            GetConfiguredServerHost();

        var tenantDatabase =
            await GetOrCreateTenantDatabaseAsync(
                organization.Id,
                expectedDatabaseName,
                serverHost,
                cancellationToken);

        ValidateTenantDatabaseMetadata(
            tenantDatabase,
            expectedDatabaseName);

        if (string.Equals(
                tenantDatabase.ProvisioningStatus,
                TenantProvisioningStatuses.Provisioned,
                StringComparison.Ordinal))
        {
            return tenantDatabase;
        }

        if (!TenantProvisioningStatuses.CanRetry(
                tenantDatabase.ProvisioningStatus))
        {
            throw new InvalidOperationException(
                $"Tenant database has an unsupported provisioning state: {tenantDatabase.ProvisioningStatus}.");
        }

        tenantDatabase.ProvisioningStatus =
            TenantProvisioningStatuses.Provisioning;

        tenantDatabase.UpdatedAtUtc =
            DateTime.UtcNow;

        await _db.SaveChangesAsync(
            cancellationToken);

        try
        {
            await _operations.ProvisionAsync(
                organization.Id,
                tenantDatabase.ServerHost,
                tenantDatabase.DatabaseName,
                cancellationToken);

            tenantDatabase.ProvisioningStatus =
                TenantProvisioningStatuses.Provisioned;

            tenantDatabase.UpdatedAtUtc =
                DateTime.UtcNow;

            await _db.SaveChangesAsync(
                cancellationToken);

            return tenantDatabase;
        }
        catch
        {
            tenantDatabase.ProvisioningStatus =
                TenantProvisioningStatuses.Failed;

            tenantDatabase.UpdatedAtUtc =
                DateTime.UtcNow;

            try
            {
                await _db.SaveChangesAsync(
                    CancellationToken.None);
            }
            catch
            {
                // Preserve the original provisioning exception.
            }

            throw;
        }
    }

    private async Task<TenantDatabase>
        GetOrCreateTenantDatabaseAsync(
            Guid organizationId,
            string databaseName,
            string serverHost,
            CancellationToken cancellationToken)
    {
        var existing =
            await _db.TenantDatabases
                .SingleOrDefaultAsync(
                    x =>
                        x.OrganizationId ==
                            organizationId,
                    cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var tenantDatabase =
            new TenantDatabase
            {
                OrganizationId =
                    organizationId,

                DatabaseName =
                    databaseName,

                ServerHost =
                    serverHost,

                ProvisioningStatus =
                    TenantProvisioningStatuses.Pending,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        _db.TenantDatabases.Add(
            tenantDatabase);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);

            return tenantDatabase;
        }
        catch (DbUpdateException)
        {
            _db.Entry(
                    tenantDatabase)
                .State =
                    EntityState.Detached;

            var concurrentRecord =
                await _db.TenantDatabases
                    .SingleOrDefaultAsync(
                        x =>
                            x.OrganizationId ==
                                organizationId,
                        cancellationToken);

            if (concurrentRecord is null)
            {
                throw;
            }

            return concurrentRecord;
        }
    }

    private string GetConfiguredServerHost()
    {
        var connectionString =
            _configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        var builder =
            new NpgsqlConnectionStringBuilder(
                connectionString);

        if (string.IsNullOrWhiteSpace(
                builder.Host))
        {
            throw new InvalidOperationException(
                "DefaultConnection does not define a PostgreSQL host.");
        }

        return builder.Host;
    }

    private static void ValidateTenantDatabaseMetadata(
        TenantDatabase tenantDatabase,
        string expectedDatabaseName)
    {
        if (!TenantProvisioningStatuses.IsKnown(
                tenantDatabase.ProvisioningStatus))
        {
            throw new InvalidOperationException(
                $"Unknown tenant provisioning status: {tenantDatabase.ProvisioningStatus}.");
        }

        if (!string.Equals(
                tenantDatabase.DatabaseName,
                expectedDatabaseName,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Tenant database metadata does not match the organization boundary.");
        }

        if (string.IsNullOrWhiteSpace(
                tenantDatabase.ServerHost))
        {
            throw new InvalidOperationException(
                "Tenant database server metadata is invalid.");
        }
    }
}
