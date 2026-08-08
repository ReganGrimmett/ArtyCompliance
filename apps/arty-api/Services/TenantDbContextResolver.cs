using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public class TenantDbContextResolver
{
    private readonly ArtyDbContext _controlPlaneDb;
    private readonly IConfiguration _configuration;

    public TenantDbContextResolver(
        ArtyDbContext controlPlaneDb,
        IConfiguration configuration)
    {
        _controlPlaneDb = controlPlaneDb;
        _configuration = configuration;
    }

    public async Task<TenantDbContext> CreateAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var tenantDatabase = await _controlPlaneDb.TenantDatabases
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.OrganizationId == organizationId,
                cancellationToken);

        if (tenantDatabase is null)
        {
            throw new InvalidOperationException(
                $"No tenant database is configured for organization {organizationId}.");
        }

        if (!string.Equals(
                tenantDatabase.ProvisioningStatus,
                "Provisioned",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Tenant database is not provisioned. Current status: {tenantDatabase.ProvisioningStatus}");
        }

        var controlPlaneConnection =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        var connectionBuilder =
            new NpgsqlConnectionStringBuilder(controlPlaneConnection)
            {
                Host = tenantDatabase.ServerHost,
                Database = tenantDatabase.DatabaseName
            };

        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(connectionBuilder.ConnectionString)
                .Options;

        return new TenantDbContext(options);
    }
}