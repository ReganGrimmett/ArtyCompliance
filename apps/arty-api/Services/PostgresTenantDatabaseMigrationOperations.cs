using Arty.Api.Data.Tenant;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public sealed class PostgresTenantDatabaseMigrationOperations
    : ITenantDatabaseMigrationOperations
{
    private readonly IConfiguration
        _configuration;

    public PostgresTenantDatabaseMigrationOperations(
        IConfiguration configuration)
    {
        _configuration =
            configuration;
    }

    public async Task MigrateAsync(
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(
                serverHost))
        {
            throw new InvalidOperationException(
                "Tenant database server host is required.");
        }

        if (string.IsNullOrWhiteSpace(
                databaseName))
        {
            throw new InvalidOperationException(
                "Tenant database name is required.");
        }

        var controlPlaneConnection =
            _configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        var builder =
            new NpgsqlConnectionStringBuilder(
                controlPlaneConnection)
            {
                Host =
                    serverHost,

                Database =
                    databaseName
            };

        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(
                    builder.ConnectionString)
                .Options;

        await using var tenantDb =
            new TenantDbContext(
                options);

        await tenantDb.Database.MigrateAsync(
            cancellationToken);
    }
}
