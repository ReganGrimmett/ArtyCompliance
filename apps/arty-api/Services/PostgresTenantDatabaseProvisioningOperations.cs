using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Frameworks;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Services;

public sealed class PostgresTenantDatabaseProvisioningOperations
    : ITenantDatabaseProvisioningOperations
{
    private readonly IConfiguration _configuration;

    public PostgresTenantDatabaseProvisioningOperations(
        IConfiguration configuration)
    {
        _configuration =
            configuration;
    }

    public async Task ProvisionAsync(
        Guid organizationId,
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken = default)
    {
        if (organizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid organization ID is required for tenant provisioning.");
        }

        if (!TenantDatabaseConventions
                .IsExpectedDatabaseName(
                    organizationId,
                    databaseName))
        {
            throw new InvalidOperationException(
                "Tenant database metadata failed organization boundary validation.");
        }
        if (string.IsNullOrWhiteSpace(serverHost))
        {
            throw new InvalidOperationException(
                "Tenant database server host is required.");
        }

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException(
                "Tenant database name is required.");
        }

        var controlPlaneConnection =
            _configuration.GetConnectionString(
                "DefaultConnection")
            ?? throw new InvalidOperationException(
                "DefaultConnection is not configured.");

        var adminBuilder =
            new NpgsqlConnectionStringBuilder(
                controlPlaneConnection)
            {
                Host =
                    serverHost,

                Database =
                    "postgres"
            };

        await using var adminConnection =
            new NpgsqlConnection(
                adminBuilder.ConnectionString);

        await adminConnection.OpenAsync(
            cancellationToken);

        var lockKey =
            GetProvisioningLockKey(
                databaseName);

        await AcquireLockAsync(
            adminConnection,
            lockKey,
            cancellationToken);

        try
        {
            await EnsureDatabaseExistsAsync(
                adminConnection,
                databaseName,
                cancellationToken);

            await ApplyTenantMigrationsAsync(
                organizationId,
                controlPlaneConnection,
                serverHost,
                databaseName,
                cancellationToken);
        }
        finally
        {
            await ReleaseLockAsync(
                adminConnection,
                lockKey);
        }
    }

    private static async Task AcquireLockAsync(
        NpgsqlConnection connection,
        long lockKey,
        CancellationToken cancellationToken)
    {
        await using var command =
            new NpgsqlCommand(
                "SELECT pg_advisory_lock(@lockKey);",
                connection);

        command.Parameters.AddWithValue(
            "lockKey",
            lockKey);

        await command.ExecuteNonQueryAsync(
            cancellationToken);
    }

    private static async Task ReleaseLockAsync(
        NpgsqlConnection connection,
        long lockKey)
    {
        if (connection.State !=
            System.Data.ConnectionState.Open)
        {
            return;
        }

        await using var command =
            new NpgsqlCommand(
                "SELECT pg_advisory_unlock(@lockKey);",
                connection);

        command.Parameters.AddWithValue(
            "lockKey",
            lockKey);

        await command.ExecuteNonQueryAsync(
            CancellationToken.None);
    }

    private static async Task EnsureDatabaseExistsAsync(
        NpgsqlConnection connection,
        string databaseName,
        CancellationToken cancellationToken)
    {
        await using var existsCommand =
            new NpgsqlCommand(
                """
                SELECT EXISTS (
                    SELECT 1
                    FROM pg_database
                    WHERE datname = @databaseName
                );
                """,
                connection);

        existsCommand.Parameters.AddWithValue(
            "databaseName",
            databaseName);

        var exists =
            await existsCommand.ExecuteScalarAsync(
                cancellationToken);

        if (exists is true)
        {
            return;
        }

        var escapedDatabaseName =
            databaseName.Replace(
                "\"",
                "\"\"",
                StringComparison.Ordinal);

        try
        {
            await using var createCommand =
                new NpgsqlCommand(
                    $"CREATE DATABASE \"{escapedDatabaseName}\"",
                    connection);

            await createCommand.ExecuteNonQueryAsync(
                cancellationToken);
        }
        catch (PostgresException exception)
            when (
                exception.SqlState ==
                PostgresErrorCodes.DuplicateDatabase)
        {
            // The deterministic database may already
            // have been created by another provisioner.
        }
    }

    private static async Task ApplyTenantMigrationsAsync(
        Guid organizationId,
        string controlPlaneConnection,
        string serverHost,
        string databaseName,
        CancellationToken cancellationToken)
    {
        var tenantBuilder =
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
                    tenantBuilder.ConnectionString)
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

        await Arty.Api.Data.Tenant.Artifacts
            .BuiltInInScopeTechnologySynchronizer
            .SynchronizeAsync(
                tenantDb,
                organizationId,
                cancellationToken);
    }

    private static long GetProvisioningLockKey(
        string databaseName)
    {
        var bytes =
            Encoding.UTF8.GetBytes(
                $"arty-tenant-provisioning:{databaseName}");

        var hash =
            SHA256.HashData(
                bytes);

        return BinaryPrimitives.ReadInt64BigEndian(
            hash.AsSpan(
                0,
                sizeof(long)));
    }
}
