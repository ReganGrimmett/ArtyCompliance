using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public class TenantDbContextResolver
{
    private readonly ArtyDbContext _controlPlaneDb;
    private readonly IConfiguration _configuration;
    private readonly ICurrentSecurityContext _securityContext;

    public TenantDbContextResolver(
        ArtyDbContext controlPlaneDb,
        IConfiguration configuration,
        ICurrentSecurityContext securityContext)
    {
        _controlPlaneDb = controlPlaneDb;
        _configuration = configuration;
        _securityContext = securityContext;
    }

    public async Task<TenantDbContext> CreateAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        var current =
            await _securityContext.GetCurrentAsync(cancellationToken);

        if (current is null)
        {
            throw new UnauthorizedAccessException(
                "An active security context is required.");
        }

        if (current.TargetOrganizationId != organizationId)
        {
            throw new UnauthorizedAccessException(
                "The requested organization does not match the active security context.");
        }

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

        if (!TenantDatabaseConventions
                .IsExpectedDatabaseName(
                    organizationId,
                    tenantDatabase.DatabaseName) ||
            string.IsNullOrWhiteSpace(
                tenantDatabase.ServerHost))
        {
            throw new InvalidOperationException(
                "Tenant database metadata failed organization boundary validation.");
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
