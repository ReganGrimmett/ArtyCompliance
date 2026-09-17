using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountGovernancePostgreSqlTests
{
    private const string RequireEnvironmentVariable =
        "ARTY_REQUIRE_POSTGRES_REGRESSION";

    /*
     * Reuse the established Compliance Operations PostgreSQL
     * administrative connection contract. Every test creates its own
     * disposable database and never targets a configured tenant DB.
     */
    private const string ConnectionEnvironmentVariable =
        "ARTY_STEP240EB2C3_POSTGRES";

    private const string PreviousMigration =
        "20260917160637_Step240GDDeviceInactivityFindingAutomation";

    private const string GovernanceMigration =
        "20260917183541_Step240GEServiceAccountGovernance";

    [Fact]
    public async Task
        PostgreSql_governance_migration_applies_rolls_back_and_reapplies_with_historical_integrity()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequireBaseConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        await using var db =
            CreateTenantDb(
                database.ConnectionString);

        var migrator =
            db.Database
                .GetService<IMigrator>();

        await migrator.MigrateAsync(
            PreviousMigration);

        var targetOrganizationId =
            Guid.NewGuid();

        var candidate =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                "Candidate",
                subtype:
                    null,
                "Candidate");

        var excluded =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                "Excluded",
                "HistoricalResidual",
                "Excluded");

        var confirmedNull =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                "Confirmed",
                subtype:
                    null,
                "Confirmed Null");

        var confirmedFreeForm =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                "Confirmed",
                "HistoricalBot",
                "Confirmed Historical");

        var confirmedCanonical =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                "Confirmed",
                ComplianceOperationsServiceAccountSubtypes
                    .Automation,
                "Confirmed Canonical");

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        // --------------------------------------------------------
        // APPLY
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            GovernanceMigration);

        db.ChangeTracker.Clear();

        await AssertAppliedStateAsync(
            db,
            candidate.ProfileId,
            excluded.ProfileId,
            confirmedNull.ProfileId,
            confirmedFreeForm.ProfileId,
            confirmedCanonical.ProfileId);

        Assert.True(
            await MigrationAppliedAsync(
                database.ConnectionString,
                GovernanceMigration));

        Assert.True(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        var firstApplyHistory =
            await db
                .Set<
                    ComplianceServiceAccountClassificationHistory>()
                .AsNoTracking()
                .OrderBy(
                    value =>
                        value.ComplianceServiceAccountProfileId)
                .ToArrayAsync();

        Assert.Equal(
            3,
            firstApplyHistory.Length);

        Assert.Contains(
            firstApplyHistory,
            value =>
                value.ComplianceServiceAccountProfileId ==
                    excluded.ProfileId &&
                value.PreviousDetectionStatus ==
                    ComplianceOperationsServiceAccountDetectionStatuses
                        .NotServiceAccount &&
                value.PreviousSubtype ==
                    "HistoricalResidual" &&
                value.Subtype is null &&
                value.AccessPath ==
                    "SystemMigration");

        Assert.Contains(
            firstApplyHistory,
            value =>
                value.ComplianceServiceAccountProfileId ==
                    confirmedNull.ProfileId &&
                value.PreviousDetectionStatus ==
                    ComplianceOperationsServiceAccountDetectionStatuses
                        .Confirmed &&
                value.PreviousSubtype is null &&
                value.Subtype ==
                    ComplianceOperationsServiceAccountSubtypes
                        .LegacyUnspecified &&
                value.AccessPath ==
                    "SystemMigration");

        Assert.Contains(
            firstApplyHistory,
            value =>
                value.ComplianceServiceAccountProfileId ==
                    confirmedFreeForm.ProfileId &&
                value.PreviousSubtype ==
                    "HistoricalBot" &&
                value.Subtype ==
                    ComplianceOperationsServiceAccountSubtypes
                        .LegacyUnspecified);

        // --------------------------------------------------------
        // ROLLBACK
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            PreviousMigration);

        db.ChangeTracker.Clear();

        Assert.False(
            await MigrationAppliedAsync(
                database.ConnectionString,
                GovernanceMigration));

        Assert.False(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        var candidateRollback =
            await LoadProfileAsync(
                db,
                candidate.ProfileId);

        Assert.Equal(
            "Candidate",
            candidateRollback.DetectionStatus);

        Assert.Null(
            candidateRollback.Subtype);

        var excludedRollback =
            await LoadProfileAsync(
                db,
                excluded.ProfileId);

        Assert.Equal(
            "Excluded",
            excludedRollback.DetectionStatus);

        Assert.Equal(
            "HistoricalResidual",
            excludedRollback.Subtype);

        var confirmedNullRollback =
            await LoadProfileAsync(
                db,
                confirmedNull.ProfileId);

        Assert.Equal(
            "Confirmed",
            confirmedNullRollback.DetectionStatus);

        Assert.Null(
            confirmedNullRollback.Subtype);

        var confirmedHistoricalRollback =
            await LoadProfileAsync(
                db,
                confirmedFreeForm.ProfileId);

        Assert.Equal(
            "Confirmed",
            confirmedHistoricalRollback.DetectionStatus);

        Assert.Equal(
            "HistoricalBot",
            confirmedHistoricalRollback.Subtype);

        var confirmedCanonicalRollback =
            await LoadProfileAsync(
                db,
                confirmedCanonical.ProfileId);

        Assert.Equal(
            "Confirmed",
            confirmedCanonicalRollback.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .Automation,
            confirmedCanonicalRollback.Subtype);

        // --------------------------------------------------------
        // REAPPLY
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            GovernanceMigration);

        db.ChangeTracker.Clear();

        await AssertAppliedStateAsync(
            db,
            candidate.ProfileId,
            excluded.ProfileId,
            confirmedNull.ProfileId,
            confirmedFreeForm.ProfileId,
            confirmedCanonical.ProfileId);

        Assert.True(
            await MigrationAppliedAsync(
                database.ConnectionString,
                GovernanceMigration));

        Assert.True(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        Assert.Equal(
            3,
            await db
                .Set<
                    ComplianceServiceAccountClassificationHistory>()
                .AsNoTracking()
                .CountAsync());
    }

    [Fact]
    public async Task
        PostgreSql_migration_fails_closed_and_rolls_back_contradictory_automatic_subtype_state()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequireBaseConnection();

        await using var database =
            await TemporaryPostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        await using var db =
            CreateTenantDb(
                database.ConnectionString);

        var migrator =
            db.Database
                .GetService<IMigrator>();

        await migrator.MigrateAsync(
            PreviousMigration);

        var targetOrganizationId =
            Guid.NewGuid();

        var contradictory =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                "Candidate",
                "ContradictoryGovernedSubtype",
                "Contradictory Automatic State");

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        var exception =
            await Assert.ThrowsAnyAsync<Exception>(
                () =>
                    migrator.MigrateAsync(
                        GovernanceMigration));

        Assert.Contains(
            "Explicit remediation is required",
            exception.ToString(),
            StringComparison.Ordinal);

        /*
         * PostgreSQL migration execution is transactional. The failed
         * safety assertion must roll back the preceding status update,
         * history-table creation, and constraint changes.
         */
        Assert.False(
            await MigrationAppliedAsync(
                database.ConnectionString,
                GovernanceMigration));

        Assert.False(
            await HistoryTableExistsAsync(
                database.ConnectionString));

        db.ChangeTracker.Clear();

        var persisted =
            await LoadProfileAsync(
                db,
                contradictory.ProfileId);

        Assert.Equal(
            "Candidate",
            persisted.DetectionStatus);

        Assert.Equal(
            "ContradictoryGovernedSubtype",
            persisted.Subtype);
    }

    private static async Task AssertAppliedStateAsync(
        TenantDbContext db,
        Guid candidateId,
        Guid excludedId,
        Guid confirmedNullId,
        Guid confirmedHistoricalId,
        Guid confirmedCanonicalId)
    {
        var candidate =
            await LoadProfileAsync(
                db,
                candidateId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Likely,
            candidate.DetectionStatus);

        Assert.Null(
            candidate.Subtype);

        var excluded =
            await LoadProfileAsync(
                db,
                excludedId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .NotServiceAccount,
            excluded.DetectionStatus);

        Assert.Null(
            excluded.Subtype);

        var confirmedNull =
            await LoadProfileAsync(
                db,
                confirmedNullId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            confirmedNull.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .LegacyUnspecified,
            confirmedNull.Subtype);

        var confirmedHistorical =
            await LoadProfileAsync(
                db,
                confirmedHistoricalId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            confirmedHistorical.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .LegacyUnspecified,
            confirmedHistorical.Subtype);

        var confirmedCanonical =
            await LoadProfileAsync(
                db,
                confirmedCanonicalId);

        Assert.Equal(
            ComplianceOperationsServiceAccountDetectionStatuses
                .Confirmed,
            confirmedCanonical.DetectionStatus);

        Assert.Equal(
            ComplianceOperationsServiceAccountSubtypes
                .Automation,
            confirmedCanonical.Subtype);
    }

    private static async Task<
        ComplianceServiceAccountProfile>
        LoadProfileAsync(
            TenantDbContext db,
            Guid profileId)
    {
        return await db
            .Set<ComplianceServiceAccountProfile>()
            .AsNoTracking()
            .SingleAsync(
                value =>
                    value.Id ==
                        profileId);
    }

    private static SeededLegacyProfile AddLegacyProfile(
        TenantDbContext db,
        Guid targetOrganizationId,
        string detectionStatus,
        string? subtype,
        string displayName)
    {
        var user =
            new ComplianceUser
            {
                TargetOrganizationId =
                    targetOrganizationId,

                DisplayName =
                    displayName,

                ClassificationKey =
                    "Unclassified",

                AggregateFingerprint =
                    new string(
                        'a',
                        64),

                Version =
                    1,

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow
            };

        var profile =
            new ComplianceServiceAccountProfile
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceUserId =
                    user.Id,

                DetectionStatus =
                    detectionStatus,

                CandidateSignalsJson =
                    "[\"name-pattern\"]",

                Subtype =
                    subtype,

                ExpectedSystemsJson =
                    "[]",

                CreatedAtUtc =
                    DateTime.UtcNow,

                UpdatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ComplianceUser>()
            .Add(
                user);

        db.Set<ComplianceServiceAccountProfile>()
            .Add(
                profile);

        return new(
            user.Id,
            profile.Id);
    }

    private static TenantDbContext CreateTenantDb(
        string connectionString)
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return new TenantDbContext(
            options);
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

        Assert.False(
            string.IsNullOrWhiteSpace(
                value),
            $"{ConnectionEnvironmentVariable} is required when PostgreSQL regression validation is enabled.");

        return value!;
    }

    private static async Task<bool> MigrationAppliedAsync(
        string connectionString,
        string migrationId)
    {
        await using var connection =
            new NpgsqlConnection(
                connectionString);

        await connection.OpenAsync();

        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            SELECT COUNT(*)
            FROM "__EFMigrationsHistory"
            WHERE "MigrationId" = @migrationId;
            """;

        command.Parameters.AddWithValue(
            "migrationId",
            migrationId);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync()) ==
            1;
    }

    private static async Task<bool> HistoryTableExistsAsync(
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
                'public.compliance_service_account_classification_history')
                IS NOT NULL;
            """;

        return Convert.ToBoolean(
            await command.ExecuteScalarAsync());
    }

    private sealed record SeededLegacyProfile(
        Guid UserId,
        Guid ProfileId);

    private sealed class TemporaryPostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string
            _adminConnectionString;

        private readonly string
            _databaseName;

        private bool
            _disposed;

        private TemporaryPostgreSqlDatabase(
            string adminConnectionString,
            string databaseName,
            string connectionString)
        {
            _adminConnectionString =
                adminConnectionString;

            _databaseName =
                databaseName;

            ConnectionString =
                connectionString;
        }

        public string ConnectionString { get; }

        public static async Task<
            TemporaryPostgreSqlDatabase>
            CreateAsync(
                string baseConnectionString)
        {
            var databaseName =
                "arty_step240ge_" +
                Guid.NewGuid()
                    .ToString("N");

            var adminBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        "postgres",

                    Pooling =
                        false
                };

            var tenantBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Database =
                        databaseName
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
                    $"""
                    CREATE DATABASE "{databaseName}";
                    """;

                await command.ExecuteNonQueryAsync();
            }

            return new(
                adminBuilder.ConnectionString,
                databaseName,
                tenantBuilder.ConnectionString);
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
            {
                return;
            }

            _disposed =
                true;

            NpgsqlConnection.ClearAllPools();

            await using var connection =
                new NpgsqlConnection(
                    _adminConnectionString);

            await connection.OpenAsync();

            await using var command =
                connection.CreateCommand();

            command.CommandText =
                $"""
                DROP DATABASE
                IF EXISTS "{_databaseName}"
                WITH (FORCE);
                """;

            await command.ExecuteNonQueryAsync();
        }
    }
}