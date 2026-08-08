using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public class TenantMigrationService
{
    private readonly ArtyDbContext _controlPlaneDb;
    private readonly IConfiguration _configuration;

    public TenantMigrationService(
        ArtyDbContext controlPlaneDb,
        IConfiguration configuration)
    {
        _controlPlaneDb = controlPlaneDb;
        _configuration = configuration;
    }

    public async Task<int> MigrateAllAsync(
        CancellationToken cancellationToken = default)
    {
        var tenantDatabases = await _controlPlaneDb.TenantDatabases
            .AsNoTracking()
            .Where(x => x.ProvisioningStatus == "Provisioned")
            .ToListAsync(cancellationToken);

        var migratedCount = 0;

        var controlPlaneConnection =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        foreach (var tenantDatabase in tenantDatabases)
        {
            var builder =
                new NpgsqlConnectionStringBuilder(controlPlaneConnection)
                {
                    Host = tenantDatabase.ServerHost,
                    Database = tenantDatabase.DatabaseName
                };

            var options =
                new DbContextOptionsBuilder<TenantDbContext>()
                    .UseNpgsql(builder.ConnectionString)
                    .Options;

            await using var tenantDb =
                new TenantDbContext(options);

            await tenantDb.Database.MigrateAsync(cancellationToken);

            migratedCount++;
        }

        return migratedCount;
    }
}