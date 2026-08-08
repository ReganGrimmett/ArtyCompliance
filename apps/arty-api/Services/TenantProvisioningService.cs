using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public class TenantProvisioningService
{
    private readonly ArtyDbContext _db;
    private readonly IConfiguration _configuration;

    public TenantProvisioningService(
        ArtyDbContext db,
        IConfiguration configuration)
    {
        _db = db;
        _configuration = configuration;
    }

    public async Task<TenantDatabase> ProvisionAsync(
        Organization organization,
        CancellationToken cancellationToken = default)
    {
        var existing = await _db.TenantDatabases
            .FirstOrDefaultAsync(
                x => x.OrganizationId == organization.Id,
                cancellationToken);

        if (existing is not null)
        {
            return existing;
        }

        var databaseName =
            $"arty_tenant_{organization.Id:N}";

        var controlPlaneConnection =
            _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        var adminBuilder =
            new NpgsqlConnectionStringBuilder(controlPlaneConnection)
            {
                Database = "postgres"
            };

        await CreateTenantDatabaseAsync(
            adminBuilder.ConnectionString,
            databaseName,
            cancellationToken);

        await ApplyTenantMigrationsAsync(
            controlPlaneConnection,
            databaseName,
            cancellationToken);

        var tenantDatabase = new TenantDatabase
        {
            OrganizationId = organization.Id,
            DatabaseName = databaseName,
            ServerHost = adminBuilder.Host ?? "localhost",
            ProvisioningStatus = "Provisioned"
        };

        _db.TenantDatabases.Add(tenantDatabase);

        await _db.SaveChangesAsync(cancellationToken);

        return tenantDatabase;
    }

    private static async Task CreateTenantDatabaseAsync(
        string adminConnectionString,
        string databaseName,
        CancellationToken cancellationToken)
    {
        await using var connection =
            new NpgsqlConnection(adminConnectionString);

        await connection.OpenAsync(cancellationToken);

        var escapedDatabaseName =
            databaseName.Replace("\"", "\"\"");

        await using var command =
            new NpgsqlCommand(
                $"CREATE DATABASE \"{escapedDatabaseName}\"",
                connection);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task ApplyTenantMigrationsAsync(
        string controlPlaneConnection,
        string databaseName,
        CancellationToken cancellationToken)
    {
        var tenantBuilder =
            new NpgsqlConnectionStringBuilder(controlPlaneConnection)
            {
                Database = databaseName
            };

        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(tenantBuilder.ConnectionString)
                .Options;

        await using var tenantDb =
            new TenantDbContext(options);

        await tenantDb.Database.MigrateAsync(cancellationToken);
    }
}