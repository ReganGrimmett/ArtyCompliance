using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSoftwareGovernancePostgreSqlTests
{
    private const string RequireEnvironmentVariable =
        "ARTY_REQUIRE_POSTGRES_REGRESSION";

    private const string ConnectionEnvironmentVariable =
        "ARTY_STEP240EB2C3_POSTGRES";

    private const string PreviousMigration =
        "20260917183541_Step240GEServiceAccountGovernance";

    private const string GovernanceMigration =
        "20260917194509_Step240GFSoftwareGovernanceHistory";

    [Fact]
    public async Task
        PostgreSql_governance_history_migration_applies_rolls_back_and_reapplies_without_mutating_inventory()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        await using var database =
            await TemporaryPostgreSqlDatabase.CreateAsync(
                RequireBaseConnection());

        await using var db =
            CreateTenantDb(
                database.ConnectionString);

        var migrator =
            db.Database.GetService<IMigrator>();

        await migrator.MigrateAsync(
            PreviousMigration);

        Assert.False(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        var target =
            Guid.NewGuid();

        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    target,

                NormalizedKey =
                    "postgres|software",

                DisplayName =
                    "PostgreSQL Test Software",

                Publisher =
                    "Arty",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                AggregateFingerprint =
                    new string(
                        'a',
                        64),

                Version =
                    7,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    target,

                ComplianceSoftwareProductId =
                    product.Id,

                NormalizedVersion =
                    "1.0",

                DisplayVersion =
                    "1.0",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,

                GovernanceReason =
                    "Pre-existing decision.",

                AggregateFingerprint =
                    new string(
                        'b',
                        64),

                Version =
                    11,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var productToken =
            product.ConcurrencyToken;

        var versionToken =
            version.ConcurrencyToken;

        db.AddRange(
            product,
            version);

        await db.SaveChangesAsync();

        await migrator.MigrateAsync(
            GovernanceMigration);

        Assert.True(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        db.ChangeTracker.Clear();

        var afterApplyProduct =
            await db.Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            product.Id);

        var afterApplyVersion =
            await db.Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            version.Id);

        Assert.Equal(
            7,
            afterApplyProduct.Version);

        Assert.Equal(
            productToken,
            afterApplyProduct.ConcurrencyToken);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses
                .ReviewRequired,
            afterApplyProduct.GovernanceStatus);

        Assert.Equal(
            11,
            afterApplyVersion.Version);

        Assert.Equal(
            versionToken,
            afterApplyVersion.ConcurrencyToken);

        Assert.Equal(
            ComplianceOperationsSoftwareGovernanceStatuses
                .Authorized,
            afterApplyVersion.GovernanceStatus);

        Assert.Equal(
            "Pre-existing decision.",
            afterApplyVersion.GovernanceReason);

        db.Set<ComplianceSoftwareGovernanceHistory>()
            .Add(
                new ComplianceSoftwareGovernanceHistory
                {
                    TargetOrganizationId =
                        target,

                    ComplianceSoftwareProductId =
                        product.Id,

                    ComplianceSoftwareVersionId =
                        version.Id,

                    GovernanceLevel =
                        ComplianceOperationsSoftwareGovernanceLevels
                            .Version,

                    PreviousGovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Authorized,

                    GovernanceReason =
                        "Round-trip validation.",

                    OccurredAtUtc =
                        DateTime.UtcNow
                });

        await db.SaveChangesAsync();

        Assert.Single(
            await db.Set<
                    ComplianceSoftwareGovernanceHistory>()
                .AsNoTracking()
                .ToArrayAsync());

        db.ChangeTracker.Clear();

        await migrator.MigrateAsync(
            PreviousMigration);

        Assert.False(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        var afterRollbackProduct =
            await db.Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            product.Id);

        var afterRollbackVersion =
            await db.Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            version.Id);

        Assert.Equal(
            7,
            afterRollbackProduct.Version);

        Assert.Equal(
            productToken,
            afterRollbackProduct.ConcurrencyToken);

        Assert.Equal(
            11,
            afterRollbackVersion.Version);

        Assert.Equal(
            versionToken,
            afterRollbackVersion.ConcurrencyToken);

        await migrator.MigrateAsync(
            GovernanceMigration);

        Assert.True(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        Assert.Empty(
            await db.Set<
                    ComplianceSoftwareGovernanceHistory>()
                .AsNoTracking()
                .ToArrayAsync());
    }

    [Fact]
    public async Task
        PostgreSql_governance_history_scope_constraint_fails_closed()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        await using var database =
            await TemporaryPostgreSqlDatabase.CreateAsync(
                RequireBaseConnection());

        await using var db =
            CreateTenantDb(
                database.ConnectionString);

        var migrator =
            db.Database.GetService<IMigrator>();

        await migrator.MigrateAsync(
            GovernanceMigration);

        var target =
            Guid.NewGuid();

        var product =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    target,

                NormalizedKey =
                    "postgres|constraint",

                DisplayName =
                    "Constraint Test",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                AggregateFingerprint =
                    new string(
                        'c',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var version =
            new ComplianceSoftwareVersion
            {
                TargetOrganizationId =
                    target,

                ComplianceSoftwareProductId =
                    product.Id,

                NormalizedVersion =
                    "2.0",

                DisplayVersion =
                    "2.0",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                AggregateFingerprint =
                    new string(
                        'd',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AddRange(
            product,
            version);

        await db.SaveChangesAsync();

        db.Set<ComplianceSoftwareGovernanceHistory>()
            .Add(
                new ComplianceSoftwareGovernanceHistory
                {
                    TargetOrganizationId =
                        target,

                    ComplianceSoftwareProductId =
                        product.Id,

                    ComplianceSoftwareVersionId =
                        version.Id,

                    GovernanceLevel =
                        ComplianceOperationsSoftwareGovernanceLevels
                            .Product,

                    PreviousGovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,

                    GovernanceStatus =
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Authorized,

                    OccurredAtUtc =
                        DateTime.UtcNow
                });

        await Assert.ThrowsAsync<
            DbUpdateException>(
                () =>
                    db.SaveChangesAsync());
    }

    private static bool PostgreSqlRegressionIsRequired() =>
        string.Equals(
            Environment.GetEnvironmentVariable(
                RequireEnvironmentVariable),
            "1",
            StringComparison.Ordinal);

    private static string RequireBaseConnection()
    {
        var value =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"{ConnectionEnvironmentVariable} must be configured when {RequireEnvironmentVariable}=1.");
        }

        return value;
    }

    private static TenantDbContext CreateTenantDb(
        string connectionString)
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
    }

    private static async Task<bool>
        HistoryTableExistsAsync(
            string connectionString)
    {
        await using var connection =
            new NpgsqlConnection(
                connectionString);

        await connection.OpenAsync();

        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            SELECT to_regclass(
                'public.compliance_software_governance_history'
            ) IS NOT NULL;
            """;

        return
            await command.ExecuteScalarAsync()
                is true;
    }

    private sealed class TemporaryPostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string
            _administrativeConnectionString;

        private TemporaryPostgreSqlDatabase(
            string administrativeConnectionString,
            string databaseName,
            string connectionString)
        {
            _administrativeConnectionString =
                administrativeConnectionString;

            DatabaseName =
                databaseName;

            ConnectionString =
                connectionString;
        }

        public string DatabaseName { get; }

        public string ConnectionString { get; }

        public static async Task<
            TemporaryPostgreSqlDatabase>
            CreateAsync(
                string baseConnectionString)
        {
            var baseBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString);

            var databaseName =
                "arty_step240gf_" +
                Guid.NewGuid().ToString("N");

            var adminBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseBuilder.ConnectionString)
                {
                    Database =
                        "postgres",

                    Pooling =
                        false
                };

            await using (
                var connection =
                    new NpgsqlConnection(
                        adminBuilder.ConnectionString))
            {
                await connection.OpenAsync();

                await using var command =
                    connection.CreateCommand();

                command.CommandText =
                    $"CREATE DATABASE \"{databaseName}\";";

                await command.ExecuteNonQueryAsync();
            }

            var tenantBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseBuilder.ConnectionString)
                {
                    Database =
                        databaseName,

                    Pooling =
                        false
                };

            return new TemporaryPostgreSqlDatabase(
                adminBuilder.ConnectionString,
                databaseName,
                tenantBuilder.ConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();

            await using var connection =
                new NpgsqlConnection(
                    _administrativeConnectionString);

            await connection.OpenAsync();

            await using var command =
                connection.CreateCommand();

            command.CommandText =
                $"DROP DATABASE IF EXISTS \"{DatabaseName}\" WITH (FORCE);";

            await command.ExecuteNonQueryAsync();

            NpgsqlConnection.ClearAllPools();
        }
    }
}