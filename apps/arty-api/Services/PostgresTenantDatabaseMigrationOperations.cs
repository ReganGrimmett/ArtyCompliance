using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Frameworks;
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
        Guid organizationId,
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid organization ID is required for tenant migration.");
        }

        if (!TenantDatabaseConventions
                .IsExpectedDatabaseName(
                    organizationId,
                    databaseName))
        {
            throw new InvalidOperationException(
                "Tenant database metadata failed organization boundary validation.");
        }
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

        await BuiltInCmmcFrameworkSynchronizer
            .SynchronizeAsync(
                tenantDb,
                organizationId,
                cancellationToken);

        await BuiltInCmmcFrameworkSynchronizationVerifier
            .VerifyAsync(
                tenantDb,
                organizationId,
                cancellationToken);

        await Arty.Api.Data.Tenant.Artifacts
            .BuiltInInScopeTechnologySynchronizer
            .SynchronizeAsync(
                tenantDb,
                organizationId,
                cancellationToken);

        /*
         * EF applies the canonical schema first. The
         * Organization ID itself remains authoritative in
         * the control-plane tenant registration and is
         * therefore supplied here rather than inferred from
         * tenant data or a database name.
         */
        await Arty.Api.Data.Tenant.Artifacts
            .CanonicalArtifactMigrationSynchronizer
            .SynchronizeAsync(
                tenantDb,
                organizationId,
                cancellationToken);
    }
}
