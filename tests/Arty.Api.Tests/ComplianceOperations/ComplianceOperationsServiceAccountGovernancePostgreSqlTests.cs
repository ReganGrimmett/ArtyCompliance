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

    private const string HardeningPreviousMigration =
        "20260918003042_Step240GGSoftwareGovernanceChangeLineage";

    private const string HardeningMigration =
        "20260918121806_Step240GEServiceAccountHardening";

    private const string HardeningRollbackGuardMessage =
        "Cannot roll back Step240GEServiceAccountHardening while immutable Service Account governance history exists. Explicit remediation is required before rollback.";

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

    // STEP240GEF3B_R5_POSTGRES_HARDENING_MIGRATION
    [Fact]
    public async Task
        PostgreSql_hardening_migration_applies_rolls_back_and_reapplies_when_governance_history_is_empty()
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
            HardeningPreviousMigration);

        Assert.False(
            await MigrationAppliedAsync(
                database.ConnectionString,
                HardeningMigration));

        Assert.False(
            await HardeningGovernanceHistoryTableExistsAsync(
                database.ConnectionString));

        Assert.False(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_service_account_profiles",
                "IsActive"));

        await migrator.MigrateAsync(
            HardeningMigration);

        Assert.True(
            await MigrationAppliedAsync(
                database.ConnectionString,
                HardeningMigration));

        Assert.True(
            await HardeningGovernanceHistoryTableExistsAsync(
                database.ConnectionString));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_service_account_profiles",
                "IsActive"));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_normalized_changes",
                "ServiceAccountGovernanceHistoryId"));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_change_reviews",
                "ServiceAccountGovernanceHistoryId"));

        await migrator.MigrateAsync(
            HardeningPreviousMigration);

        Assert.False(
            await MigrationAppliedAsync(
                database.ConnectionString,
                HardeningMigration));

        Assert.False(
            await HardeningGovernanceHistoryTableExistsAsync(
                database.ConnectionString));

        Assert.False(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_service_account_profiles",
                "IsActive"));

        Assert.False(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_normalized_changes",
                "ServiceAccountGovernanceHistoryId"));

        Assert.False(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_change_reviews",
                "ServiceAccountGovernanceHistoryId"));

        await migrator.MigrateAsync(
            HardeningMigration);

        Assert.True(
            await MigrationAppliedAsync(
                database.ConnectionString,
                HardeningMigration));

        Assert.True(
            await HardeningGovernanceHistoryTableExistsAsync(
                database.ConnectionString));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_service_account_profiles",
                "IsActive"));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_normalized_changes",
                "ServiceAccountGovernanceHistoryId"));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_change_reviews",
                "ServiceAccountGovernanceHistoryId"));
    }

    [Fact]
    public async Task
        PostgreSql_hardening_rollback_fails_closed_when_immutable_governance_history_exists()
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
            HardeningMigration);

        var targetOrganizationId =
            Guid.NewGuid();

        var seeded =
            AddLegacyProfile(
                db,
                targetOrganizationId,
                ComplianceOperationsServiceAccountDetectionStatuses
                    .Confirmed,
                ComplianceOperationsServiceAccountSubtypes
                    .Automation,
                "Hardening Rollback Guard");

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        await InsertHardeningGovernanceHistoryAsync(
            database.ConnectionString,
            targetOrganizationId,
            seeded.ProfileId);

        Assert.Equal(
            1,
            await HardeningGovernanceHistoryCountAsync(
                database.ConnectionString));

        var exception =
            await Assert.ThrowsAnyAsync<Exception>(
                () =>
                    migrator.MigrateAsync(
                        HardeningPreviousMigration));

        Assert.Contains(
            HardeningRollbackGuardMessage,
            exception.ToString(),
            StringComparison.Ordinal);

        Assert.True(
            await MigrationAppliedAsync(
                database.ConnectionString,
                HardeningMigration));

        Assert.True(
            await HardeningGovernanceHistoryTableExistsAsync(
                database.ConnectionString));

        Assert.Equal(
            1,
            await HardeningGovernanceHistoryCountAsync(
                database.ConnectionString));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_service_account_profiles",
                "IsActive"));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_normalized_changes",
                "ServiceAccountGovernanceHistoryId"));

        Assert.True(
            await ColumnExistsAsync(
                database.ConnectionString,
                "compliance_change_reviews",
                "ServiceAccountGovernanceHistoryId"));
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
        var connectionString =
            db.Database.GetConnectionString();

        Assert.False(
            string.IsNullOrWhiteSpace(
                connectionString),
            "Tenant PostgreSQL connection string is required.");

        await using var connection =
            new NpgsqlConnection(
                connectionString);

        await connection.OpenAsync();

        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            SELECT
                "DetectionStatus",
                "Subtype"
            FROM compliance_service_account_profiles
            WHERE "Id" = @profileId;
            """;

        command.Parameters.AddWithValue(
            "profileId",
            profileId);

        await using var reader =
            await command.ExecuteReaderAsync();

        Assert.True(
            await reader.ReadAsync(),
            $"Service Account profile was not found: {profileId}");

        var detectionStatus =
            reader.GetString(
                0);

        var subtype =
            reader.IsDBNull(
                1)
                ? null
                : reader.GetString(
                    1);

        return new ComplianceServiceAccountProfile
        {
            Id =
                profileId,

            DetectionStatus =
                detectionStatus,

            Subtype =
                subtype
        };
    }

    private static SeededLegacyProfile AddLegacyProfile(
        TenantDbContext db,
        Guid targetOrganizationId,
        string detectionStatus,
        string? subtype,
        string displayName)
    {
        var connectionString =
            db.Database.GetConnectionString();

        Assert.False(
            string.IsNullOrWhiteSpace(
                connectionString),
            "Tenant PostgreSQL connection string is required.");

        var userId =
            Guid.NewGuid();

        var profileId =
            Guid.NewGuid();

        var now =
            DateTime.UtcNow;

        using var connection =
            new NpgsqlConnection(
                connectionString);

        connection.Open();

        using var transaction =
            connection.BeginTransaction();

        using (
            var userCommand =
                connection.CreateCommand())
        {
            userCommand.Transaction =
                transaction;

            userCommand.CommandText =
                """
                INSERT INTO compliance_users
                (
                    "Id",
                    "TargetOrganizationId",
                    "DisplayName",
                    "UserType",
                    "Status",
                    "ClassificationKey",
                    "FirstObservedAtUtc",
                    "LastObservedAtUtc",
                    "IsDeleted",
                    "AggregateFingerprint",
                    "Version",
                    "ConcurrencyToken",
                    "CreatedAtUtc",
                    "UpdatedAtUtc"
                )
                VALUES
                (
                    @id,
                    @targetOrganizationId,
                    @displayName,
                    'Unknown',
                    'Unknown',
                    'Unclassified',
                    @observedAtUtc,
                    @observedAtUtc,
                    FALSE,
                    @aggregateFingerprint,
                    1,
                    @concurrencyToken,
                    @observedAtUtc,
                    @observedAtUtc
                );
                """;

            userCommand.Parameters.AddWithValue(
                "id",
                userId);

            userCommand.Parameters.AddWithValue(
                "targetOrganizationId",
                targetOrganizationId);

            userCommand.Parameters.AddWithValue(
                "displayName",
                displayName);

            userCommand.Parameters.AddWithValue(
                "observedAtUtc",
                now);

            userCommand.Parameters.AddWithValue(
                "aggregateFingerprint",
                new string(
                    'a',
                    64));

            userCommand.Parameters.AddWithValue(
                "concurrencyToken",
                Guid.NewGuid());

            userCommand.ExecuteNonQuery();
        }

        using (
            var profileCommand =
                connection.CreateCommand())
        {
            profileCommand.Transaction =
                transaction;

            profileCommand.CommandText =
                """
                INSERT INTO compliance_service_account_profiles
                (
                    "Id",
                    "TargetOrganizationId",
                    "ComplianceUserId",
                    "DetectionStatus",
                    "Subtype",
                    "CreatedAtUtc",
                    "UpdatedAtUtc",
                    "ConcurrencyToken"
                )
                VALUES
                (
                    @id,
                    @targetOrganizationId,
                    @complianceUserId,
                    @detectionStatus,
                    @subtype,
                    @occurredAtUtc,
                    @occurredAtUtc,
                    @concurrencyToken
                );
                """;

            profileCommand.Parameters.AddWithValue(
                "id",
                profileId);

            profileCommand.Parameters.AddWithValue(
                "targetOrganizationId",
                targetOrganizationId);

            profileCommand.Parameters.AddWithValue(
                "complianceUserId",
                userId);

            profileCommand.Parameters.AddWithValue(
                "detectionStatus",
                detectionStatus);

            profileCommand.Parameters.AddWithValue(
                "subtype",
                (object?)subtype ??
                    DBNull.Value);

            profileCommand.Parameters.AddWithValue(
                "occurredAtUtc",
                now);

            profileCommand.Parameters.AddWithValue(
                "concurrencyToken",
                Guid.NewGuid());

            profileCommand.ExecuteNonQuery();
        }

        transaction.Commit();

        return new(
            userId,
            profileId);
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

    private static async Task<bool>
        HardeningGovernanceHistoryTableExistsAsync(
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
                'public.compliance_service_account_governance_history'
            ) IS NOT NULL;
            """;

        var result =
            await command.ExecuteScalarAsync();

        return result is bool value &&
            value;
    }

    private static async Task<bool>
        ColumnExistsAsync(
            string connectionString,
            string tableName,
            string columnName)
    {
        await using var connection =
            new NpgsqlConnection(
                connectionString);

        await connection.OpenAsync();

        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            SELECT EXISTS (
                SELECT 1
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND table_name = @tableName
                  AND column_name = @columnName
            );
            """;

        command.Parameters.AddWithValue(
            "tableName",
            tableName);

        command.Parameters.AddWithValue(
            "columnName",
            columnName);

        var result =
            await command.ExecuteScalarAsync();

        return result is bool value &&
            value;
    }

    private static async Task<int>
        HardeningGovernanceHistoryCountAsync(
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
            SELECT COUNT(*)
            FROM compliance_service_account_governance_history;
            """;

        return Convert.ToInt32(
            await command.ExecuteScalarAsync());
    }

    private static async Task
        InsertHardeningGovernanceHistoryAsync(
            string connectionString,
            Guid targetOrganizationId,
            Guid profileId)
    {
        await using var connection =
            new NpgsqlConnection(
                connectionString);

        await connection.OpenAsync();

        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            INSERT INTO compliance_service_account_governance_history
            (
                "Id",
                "TargetOrganizationId",
                "ComplianceServiceAccountProfileId",
                "ComplianceUserId",
                "BeforeSnapshotJson",
                "AfterSnapshotJson",
                "ChangedByUserId",
                "ActorOrganizationId",
                "AccessPath",
                "Reason",
                "OccurredAtUtc"
            )
            VALUES
            (
                @id,
                @targetOrganizationId,
                @profileId,
                (
                    SELECT "ComplianceUserId"
                    FROM compliance_service_account_profiles
                    WHERE "Id" = @profileId
                ),
                CAST(@beforeSnapshotJson AS jsonb),
                CAST(@afterSnapshotJson AS jsonb),
                @changedByUserId,
                @actorOrganizationId,
                @accessPath,
                @reason,
                @occurredAtUtc
            );
            """;

        command.Parameters.AddWithValue(
            "id",
            Guid.NewGuid());

        command.Parameters.AddWithValue(
            "targetOrganizationId",
            targetOrganizationId);

        command.Parameters.AddWithValue(
            "profileId",
            profileId);

        command.Parameters.AddWithValue(
            "beforeSnapshotJson",
            "{}");

        command.Parameters.AddWithValue(
            "afterSnapshotJson",
            "{\"governance\":\"seeded-for-rollback-guard\"}");

        command.Parameters.AddWithValue(
            "changedByUserId",
            Guid.NewGuid());

        command.Parameters.AddWithValue(
            "actorOrganizationId",
            targetOrganizationId);

        command.Parameters.AddWithValue(
            "accessPath",
            "DirectMember");

        command.Parameters.AddWithValue(
            "reason",
            "Step 240GE hardening rollback guard PostgreSQL regression.");

        command.Parameters.AddWithValue(
            "occurredAtUtc",
            DateTime.UtcNow);

        await command.ExecuteNonQueryAsync();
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