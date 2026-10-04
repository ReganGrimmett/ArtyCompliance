using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSoftwareGovernanceLineagePostgreSqlTests
{
    private const string RequireEnvironmentVariable =
        "ARTY_REQUIRE_POSTGRES_REGRESSION";

    private const string ConnectionEnvironmentVariable =
        "ARTY_STEP240EB2C3_POSTGRES";

    private const string PreviousMigration =
        "20260917194509_Step240GFSoftwareGovernanceHistory";

    private const string LineageMigration =
        "20260918003042_Step240GGSoftwareGovernanceChangeLineage";

    private const string LineageConstraint =
        "CK_compliance_normalized_changes_lineage";

    private static readonly DateTime Now =
        new(
            2026,
            9,
            18,
            4,
            30,
            0,
            DateTimeKind.Utc);

    [Fact]
    public async Task
        PostgreSql_lineage_migration_enforces_three_modes_rolls_back_and_reapplies()
    {
        if (!PostgreSqlRegressionIsRequired())
        {
            return;
        }

        var baseConnection =
            RequireBaseConnection();

        await using var database =
            await DisposablePostgreSqlDatabase
                .CreateAsync(
                    baseConnection);

        await using var migrationDb =
            CreateTenantDb(
                database.ConnectionString, historicalLineage: false);

        await using var db = CreateTenantDb(database.ConnectionString);
        foreach (var entity in new[] { typeof(ComplianceNormalizedChange), typeof(ComplianceChangeReview) })
            Assert.DoesNotContain(db.Model.FindEntityType(entity)!.GetProperties(), property =>
                property.Name is nameof(ComplianceNormalizedChange.ServiceAccountGovernanceHistoryId) or
                    nameof(ComplianceNormalizedChange.UserClassificationHistoryId) or nameof(ComplianceNormalizedChange.DeviceClassificationHistoryId));

        var migrator =
            migrationDb.Database
                .GetService<IMigrator>();

        // --------------------------------------------------------
        // BASELINE — immediately before 240GG.
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            PreviousMigration);

        await AssertPre240GGSchemaAsync(
            database.ConnectionString);

        // --------------------------------------------------------
        // APPLY.
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            LineageMigration);

        db.ChangeTracker.Clear();

        await Assert240GGSchemaAsync(
            database.ConnectionString);

        // --------------------------------------------------------
        // Seed authoritative parent lineage records.
        // --------------------------------------------------------

        var targetOrganizationId =
            Guid.NewGuid();

        var sourceBinding =
            new ComplianceSourceBinding
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                SourceAuthorityKey =
                    "step240gg-postgres",

                ObjectKind =
                    ComplianceOperationsSourceObjectKinds
                        .User,

                SourceObjectId =
                    "source-user-1",

                CanonicalObjectId =
                    null,

                BindingState =
                    ComplianceOperationsSourceBindingStates
                        .Unbound,

                LatestObservedAtUtc =
                    Now,

                LastContentFingerprint =
                    new string(
                        'a',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    Now,

                UpdatedAtUtc =
                    Now
            };

        var sourceObservation =
            new ComplianceSourceObservation
            {
                TargetOrganizationId =
                    targetOrganizationId,

                SourceBindingId =
                    sourceBinding.Id,

                SourceKey =
                    sourceBinding.SourceKey,

                SourceAuthorityKey =
                    sourceBinding.SourceAuthorityKey,

                ObjectKind =
                    sourceBinding.ObjectKind,

                SourceObjectId =
                    sourceBinding.SourceObjectId,

                IdempotencyKey =
                    "step240gg-source-observation-1",

                SourceEventId =
                    "step240gg-event-1",

                SourceVersion =
                    "1",

                SourceModifiedAtUtc =
                    Now,

                ObservedAtUtc =
                    Now,

                IngestedAtUtc =
                    Now,

                IsDeleted =
                    false,

                ContentFingerprint =
                    new string(
                        'b',
                        64),

                NormalizedPayloadJson =
                    "{}",

                TechnicalMetadataJson =
                    "{}"
            };

        var automationCondition =
            new ComplianceAutomationCondition
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ConditionKey =
                    "step240gg-postgres-automation:" +
                    Guid.NewGuid().ToString("N"),

                RuleKey =
                    ComplianceOperationsAutomationRuleKeys
                        .SoftwareUnauthorizedInstallation,

                SubjectKind =
                    ComplianceOperationsAutomationSubjectKinds
                        .SoftwareInstallation,

                SubjectObjectId =
                    Guid.NewGuid(),

                RelatedObjectKind =
                    null,

                RelatedObjectId =
                    null,

                State =
                    ComplianceOperationsAutomationConditionStates
                        .Active,

                FindingId =
                    null,

                LastEvidenceFingerprint =
                    new string(
                        'c',
                        64),

                LastDetailsJson =
                    "{}",

                FirstDetectedAtUtc =
                    Now,

                LastDetectedAtUtc =
                    Now,

                ResolvedAtUtc =
                    null,

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    Now,

                UpdatedAtUtc =
                    Now
            };

        var softwareProduct =
            new ComplianceSoftwareProduct
            {
                TargetOrganizationId =
                    targetOrganizationId,

                NormalizedKey =
                    "step240gg|software-product",

                DisplayName =
                    "Step 240GG Software",

                Publisher =
                    "Arty Regression",

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,

                GovernanceReason =
                    "PostgreSQL lineage regression.",

                FirstObservedAtUtc =
                    Now,

                LastObservedAtUtc =
                    Now,

                IsDeleted =
                    false,

                AggregateFingerprint =
                    new string(
                        'd',
                        64),

                Version =
                    1,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        var governanceHistory =
            new ComplianceSoftwareGovernanceHistory
            {
                TargetOrganizationId =
                    targetOrganizationId,

                ComplianceSoftwareProductId =
                    softwareProduct.Id,

                ComplianceSoftwareVersionId =
                    null,

                GovernanceLevel =
                    ComplianceOperationsSoftwareGovernanceLevels
                        .Product,

                PreviousGovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .ReviewRequired,

                GovernanceStatus =
                    ComplianceOperationsSoftwareGovernanceStatuses
                        .Authorized,

                PreviousGovernanceReason =
                    null,

                GovernanceReason =
                    "PostgreSQL lineage regression.",

                ChangedByUserId =
                    null,

                ActorOrganizationId =
                    targetOrganizationId,

                AccessPath =
                    "System",

                Designation =
                    null,

                AccessGrantId =
                    null,

                OccurredAtUtc =
                    Now
            };

        db.AddRange(
            sourceBinding,
            sourceObservation,
            automationCondition,
            softwareProduct,
            governanceHistory);

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        // --------------------------------------------------------
        // VALID SOURCE LINEAGE.
        // --------------------------------------------------------

        var sourceChange =
            BaseChange(
                targetOrganizationId,
                "step240gg-valid-source",
                "users.profile-changed",
                ComplianceOperationsChangeCategories.Users,
                ComplianceOperationsSourceObjectKinds.User,
                Guid.NewGuid());

        sourceChange.SourceKey =
            sourceBinding.SourceKey;

        sourceChange.SourceAuthorityKey =
            sourceBinding.SourceAuthorityKey;

        sourceChange.SourceBindingId =
            sourceBinding.Id;

        sourceChange.TriggerObservationId =
            sourceObservation.Id;

        db.Add(
            sourceChange);

        // --------------------------------------------------------
        // VALID AUTOMATION LINEAGE.
        // --------------------------------------------------------

        var automationChange =
            BaseChange(
                targetOrganizationId,
                "step240gg-valid-automation",
                "software.unauthorized-detected",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsAutomationSubjectKinds
                    .SoftwareInstallation,
                automationCondition.SubjectObjectId);

        automationChange.AutomationConditionId =
            automationCondition.Id;

        automationChange.SourceKey =
            ComplianceOperationsAutomationChangeContracts
                .SourceKey;

        automationChange.SourceAuthorityKey =
            ComplianceOperationsAutomationChangeContracts
                .SourceAuthorityKey;

        db.Add(
            automationChange);

        // --------------------------------------------------------
        // VALID GOVERNANCE-HISTORY LINEAGE.
        // --------------------------------------------------------

        var governanceChange =
            BaseChange(
                targetOrganizationId,
                "step240gg-valid-governance",
                "software.authorization-changed",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsSourceObjectKinds
                    .SoftwareProduct,
                softwareProduct.Id);

        governanceChange.SoftwareGovernanceHistoryId =
            governanceHistory.Id;

        governanceChange.SourceKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceKey;

        governanceChange.SourceAuthorityKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceAuthorityKey;

        db.Add(
            governanceChange);

        await db.SaveChangesAsync();

        Assert.Equal(
            3,
            await db
                .Set<ComplianceNormalizedChange>()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId));

        // --------------------------------------------------------
        // Change Review carries the same first-class governance
        // lineage and therefore validates the second Restrict FK.
        // --------------------------------------------------------

        var governanceReview =
            new ComplianceChangeReview
            {
                TargetOrganizationId =
                    targetOrganizationId,

                FriendlyNumber =
                    "CR-240GG-0001",

                NormalizedChangeId =
                    governanceChange.Id,

                ChangeType =
                    governanceChange.ChangeType,

                CategoryKey =
                    governanceChange.CategoryKey,

                SubjectObjectKind =
                    governanceChange.SubjectObjectKind,

                SubjectObjectId =
                    governanceChange.SubjectObjectId,

                AutomationConditionId =
                    null,

                SoftwareGovernanceHistoryId =
                    governanceHistory.Id,

                Title =
                    "Software authorization changed",

                SourceKey =
                    governanceChange.SourceKey,

                SourceAuthorityKey =
                    governanceChange.SourceAuthorityKey,

                SourceBindingId =
                    null,

                BeforeObservationId =
                    null,

                TriggerObservationId =
                    null,

                DetectedAtUtc =
                    Now,

                BeforeSnapshotJson =
                    "{\"status\":\"ReviewRequired\"}",

                AfterSnapshotJson =
                    "{\"status\":\"Authorized\"}",

                Status =
                    ComplianceOperationsChangeReviewStatuses
                        .Pending,

                ConcurrencyToken =
                    Guid.NewGuid(),

                CreatedAtUtc =
                    Now,

                UpdatedAtUtc =
                    Now
            };

        db.Add(
            governanceReview);

        await db.SaveChangesAsync();

        // --------------------------------------------------------
        // INVALID: no lineage.
        // --------------------------------------------------------

        await AssertLineageConstraintViolationAsync(
            database.ConnectionString,
            BaseChange(
                targetOrganizationId,
                "step240gg-invalid-empty",
                "software.authorization-changed",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsSourceObjectKinds
                    .SoftwareProduct,
                softwareProduct.Id));

        // --------------------------------------------------------
        // INVALID: source + automation lineage simultaneously.
        // --------------------------------------------------------

        var mixedSourceAutomation =
            BaseChange(
                targetOrganizationId,
                "step240gg-invalid-source-automation",
                "software.unauthorized-detected",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsAutomationSubjectKinds
                    .SoftwareInstallation,
                automationCondition.SubjectObjectId);

        mixedSourceAutomation.AutomationConditionId =
            automationCondition.Id;

        mixedSourceAutomation.SourceBindingId =
            sourceBinding.Id;

        mixedSourceAutomation.TriggerObservationId =
            sourceObservation.Id;

        mixedSourceAutomation.SourceKey =
            ComplianceOperationsAutomationChangeContracts
                .SourceKey;

        mixedSourceAutomation.SourceAuthorityKey =
            ComplianceOperationsAutomationChangeContracts
                .SourceAuthorityKey;

        await AssertLineageConstraintViolationAsync(
            database.ConnectionString,
            mixedSourceAutomation);

        // --------------------------------------------------------
        // INVALID: automation + governance lineage simultaneously.
        // --------------------------------------------------------

        var mixedAutomationGovernance =
            BaseChange(
                targetOrganizationId,
                "step240gg-invalid-automation-governance",
                "software.authorization-changed",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsSourceObjectKinds
                    .SoftwareProduct,
                softwareProduct.Id);

        mixedAutomationGovernance.AutomationConditionId =
            automationCondition.Id;

        mixedAutomationGovernance.SoftwareGovernanceHistoryId =
            governanceHistory.Id;

        mixedAutomationGovernance.SourceKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceKey;

        mixedAutomationGovernance.SourceAuthorityKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceAuthorityKey;

        await AssertLineageConstraintViolationAsync(
            database.ConnectionString,
            mixedAutomationGovernance);

        // --------------------------------------------------------
        // INVALID: governance + source lineage simultaneously.
        // --------------------------------------------------------

        var mixedGovernanceSource =
            BaseChange(
                targetOrganizationId,
                "step240gg-invalid-governance-source",
                "software.authorization-changed",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsSourceObjectKinds
                    .SoftwareProduct,
                softwareProduct.Id);

        mixedGovernanceSource.SoftwareGovernanceHistoryId =
            governanceHistory.Id;

        mixedGovernanceSource.SourceBindingId =
            sourceBinding.Id;

        mixedGovernanceSource.TriggerObservationId =
            sourceObservation.Id;

        mixedGovernanceSource.SourceKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceKey;

        mixedGovernanceSource.SourceAuthorityKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceAuthorityKey;

        await AssertLineageConstraintViolationAsync(
            database.ConnectionString,
            mixedGovernanceSource);

        // --------------------------------------------------------
        // Both new governance-history FKs must be Restrict.
        // One governance normalized Change and one Change Review
        // currently reference this history row.
        // --------------------------------------------------------

        await AssertGovernanceHistoryDeleteRestrictedAsync(
            database.ConnectionString,
            governanceHistory.Id);

        // --------------------------------------------------------
        // Remove only 240GG governance-lineage consumers before
        // intentional rollback. Source/automation changes remain
        // and must survive because the predecessor constraint
        // already supported those lineage modes.
        // --------------------------------------------------------

        db.Remove(
            governanceReview);

        db.Remove(
            governanceChange);

        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();

        var durableSourceChangeId =
            sourceChange.Id;

        var durableAutomationChangeId =
            automationChange.Id;

        // --------------------------------------------------------
        // ROLLBACK.
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            PreviousMigration);

        db.ChangeTracker.Clear();

        await AssertPre240GGSchemaAsync(
            database.ConnectionString);

        // --------------------------------------------------------
        // REAPPLY.
        // --------------------------------------------------------

        await migrator.MigrateAsync(
            LineageMigration);

        db.ChangeTracker.Clear();

        await Assert240GGSchemaAsync(
            database.ConnectionString);

        Assert.True(
            await db
                .Set<ComplianceNormalizedChange>()
                .AnyAsync(
                    value =>
                        value.Id ==
                            durableSourceChangeId));

        Assert.True(
            await db
                .Set<ComplianceNormalizedChange>()
                .AnyAsync(
                    value =>
                        value.Id ==
                            durableAutomationChangeId));

        // --------------------------------------------------------
        // Governance lineage can be written again after reapply.
        // --------------------------------------------------------

        var reappliedGovernanceChange =
            BaseChange(
                targetOrganizationId,
                "step240gg-reapplied-governance",
                "software.authorization-changed",
                ComplianceOperationsChangeCategories.Software,
                ComplianceOperationsSourceObjectKinds
                    .SoftwareProduct,
                softwareProduct.Id);

        reappliedGovernanceChange.SoftwareGovernanceHistoryId =
            governanceHistory.Id;

        reappliedGovernanceChange.SourceKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceKey;

        reappliedGovernanceChange.SourceAuthorityKey =
            ComplianceOperationsGovernanceChangeContracts
                .SourceAuthorityKey;

        db.Add(
            reappliedGovernanceChange);

        await db.SaveChangesAsync();

        Assert.True(
            await db
                .Set<ComplianceNormalizedChange>()
                .AnyAsync(
                    value =>
                        value.Id ==
                            reappliedGovernanceChange.Id));
    }

    private static ComplianceNormalizedChange BaseChange(
        Guid targetOrganizationId,
        string idempotencyKey,
        string changeType,
        string categoryKey,
        string subjectObjectKind,
        Guid subjectObjectId) =>
        new()
        {
            TargetOrganizationId =
                targetOrganizationId,

            IdempotencyKey =
                idempotencyKey,

            ChangeType =
                changeType,

            CategoryKey =
                categoryKey,

            SubjectObjectKind =
                subjectObjectKind,

            SubjectObjectId =
                subjectObjectId,

            AutomationConditionId =
                null,

            SoftwareGovernanceHistoryId =
                null,

            SourceKey =
                "Step240GG",

            SourceAuthorityKey =
                "PostgreSql",

            SourceBindingId =
                null,

            BeforeObservationId =
                null,

            TriggerObservationId =
                null,

            BeforeSnapshotJson =
                null,

            AfterSnapshotJson =
                "{}",

            TransitionFingerprint =
                new string(
                    idempotencyKey.Contains(
                        "invalid",
                        StringComparison.Ordinal)
                            ? 'e'
                            : 'f',
                    64),

            DetectedAtUtc =
                Now,

            ProcessingState =
                ComplianceOperationsNormalizedChangeStates
                    .Pending,

            ProcessingFailureCode =
                null,

            ProcessedAtUtc =
                null,

            ConcurrencyToken =
                Guid.NewGuid(),

            CreatedAtUtc =
                Now
        };

    private static async Task
        AssertLineageConstraintViolationAsync(
            string connectionString,
            ComplianceNormalizedChange change)
    {
        await using var db =
            CreateTenantDb(
                connectionString);

        db.Add(
            change);

        var exception =
            await Assert.ThrowsAsync<
                DbUpdateException>(
                    () =>
                        db.SaveChangesAsync());

        var postgres =
            Assert.IsType<PostgresException>(
                exception.InnerException);

        Assert.Equal(
            PostgresErrorCodes.CheckViolation,
            postgres.SqlState);

        Assert.Equal(
            LineageConstraint,
            postgres.ConstraintName);
    }

    private static async Task
        AssertGovernanceHistoryDeleteRestrictedAsync(
            string connectionString,
            Guid historyId)
    {
        await using var connection =
            new NpgsqlConnection(
                connectionString);

        await connection.OpenAsync();

        await using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            DELETE
            FROM compliance_software_governance_history
            WHERE "Id" = @id;
            """;

        command.Parameters.AddWithValue(
            "id",
            historyId);

        var exception =
            await Assert.ThrowsAsync<
                PostgresException>(
                    () =>
                        command.ExecuteNonQueryAsync());

        Assert.Equal(
            PostgresErrorCodes.ForeignKeyViolation,
            exception.SqlState);
    }

    private static async Task Assert240GGSchemaAsync(
        string connectionString)
    {
        Assert.Equal(
            1,
            await ColumnCountAsync(
                connectionString,
                "compliance_normalized_changes",
                "SoftwareGovernanceHistoryId"));

        Assert.Equal(
            1,
            await ColumnCountAsync(
                connectionString,
                "compliance_change_reviews",
                "SoftwareGovernanceHistoryId"));

        Assert.Equal(
            1,
            await GovernanceHistoryForeignKeyCountAsync(
                connectionString,
                "compliance_normalized_changes"));

        Assert.Equal(
            1,
            await GovernanceHistoryForeignKeyCountAsync(
                connectionString,
                "compliance_change_reviews"));

        Assert.Equal(
            1,
            await GovernanceHistoryIndexCountAsync(
                connectionString,
                "compliance_normalized_changes"));

        Assert.Equal(
            1,
            await GovernanceHistoryIndexCountAsync(
                connectionString,
                "compliance_change_reviews"));

        var definition =
            await ConstraintDefinitionAsync(
                connectionString);

        foreach (
            var required in new[]
            {
                "SourceBindingId",
                "TriggerObservationId",
                "AutomationConditionId",
                "SoftwareGovernanceHistoryId",
                "ComplianceOperationsAutomation",
                "ComplianceOperationsGovernance"
            })
        {
            Assert.Contains(
                required,
                definition,
                StringComparison.Ordinal);
        }
    }

    private static async Task AssertPre240GGSchemaAsync(
        string connectionString)
    {
        Assert.Equal(
            0,
            await ColumnCountAsync(
                connectionString,
                "compliance_normalized_changes",
                "SoftwareGovernanceHistoryId"));

        Assert.Equal(
            0,
            await ColumnCountAsync(
                connectionString,
                "compliance_change_reviews",
                "SoftwareGovernanceHistoryId"));

        var definition =
            await ConstraintDefinitionAsync(
                connectionString);

        Assert.Contains(
            "SourceBindingId",
            definition,
            StringComparison.Ordinal);

        Assert.Contains(
            "AutomationConditionId",
            definition,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsAutomation",
            definition,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SoftwareGovernanceHistoryId",
            definition,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ComplianceOperationsGovernance",
            definition,
            StringComparison.Ordinal);
    }

    private static async Task<int> ColumnCountAsync(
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
            SELECT COUNT(*)
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND table_name = @table_name
              AND column_name = @column_name;
            """;

        command.Parameters.AddWithValue(
            "table_name",
            tableName);

        command.Parameters.AddWithValue(
            "column_name",
            columnName);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync());
    }

    private static async Task<int>
        GovernanceHistoryForeignKeyCountAsync(
            string connectionString,
            string tableName)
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
            FROM pg_constraint c
            JOIN pg_class source_table
              ON source_table.oid = c.conrelid
            JOIN pg_namespace source_namespace
              ON source_namespace.oid = source_table.relnamespace
            JOIN pg_class target_table
              ON target_table.oid = c.confrelid
            WHERE c.contype = 'f'
              AND source_namespace.nspname = 'public'
              AND source_table.relname = @table_name
              AND target_table.relname =
                    'compliance_software_governance_history'
              AND pg_get_constraintdef(c.oid)
                    LIKE '%"SoftwareGovernanceHistoryId"%';
            """;

        command.Parameters.AddWithValue(
            "table_name",
            tableName);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync());
    }

    private static async Task<int>
        GovernanceHistoryIndexCountAsync(
            string connectionString,
            string tableName)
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
            FROM pg_indexes
            WHERE schemaname = 'public'
              AND tablename = @table_name
              AND indexdef
                    LIKE '%"SoftwareGovernanceHistoryId"%';
            """;

        command.Parameters.AddWithValue(
            "table_name",
            tableName);

        return Convert.ToInt32(
            await command.ExecuteScalarAsync());
    }

    private static async Task<string>
        ConstraintDefinitionAsync(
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
            SELECT pg_get_constraintdef(c.oid)
            FROM pg_constraint c
            JOIN pg_class target_table
              ON target_table.oid = c.conrelid
            JOIN pg_namespace target_namespace
              ON target_namespace.oid =
                    target_table.relnamespace
            WHERE target_namespace.nspname = 'public'
              AND target_table.relname =
                    'compliance_normalized_changes'
              AND c.conname = @constraint_name;
            """;

        command.Parameters.AddWithValue(
            "constraint_name",
            LineageConstraint);

        var value =
            await command.ExecuteScalarAsync();

        return Assert.IsType<string>(
            value);
    }

    private static TenantDbContext CreateTenantDb(
        string connectionString, bool historicalLineage = true)
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseNpgsql(
                    connectionString)
                .Options;

        return historicalLineage ? new LineageSchemaDbContext(options) : new TenantDbContext(options);
    }

    // Data acceptance intentionally runs at the 240GG schema. Migration commands use
    // the separate unmodified current context; never migrate this compatibility model.
    private sealed class LineageSchemaDbContext(DbContextOptions<TenantDbContext> options) : TenantDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // These nullable lineage modes were introduced after the tested migration.
            foreach (var entity in new[] { typeof(ComplianceNormalizedChange), typeof(ComplianceChangeReview) })
            {
                var builder = modelBuilder.Entity(entity);
                var later = new[] { nameof(ComplianceNormalizedChange.ServiceAccountGovernanceHistoryId),
                    nameof(ComplianceNormalizedChange.UserClassificationHistoryId), nameof(ComplianceNormalizedChange.DeviceClassificationHistoryId) };
                // Remove explicit relationship/index bindings before ignoring their columns;
                // otherwise model finalization can preserve a shadow foreign-key property.
                foreach (var foreignKey in builder.Metadata.GetForeignKeys()
                    .Where(value => value.Properties.Any(property => later.Contains(property.Name))).ToArray())
                    builder.Metadata.RemoveForeignKey(foreignKey);
                foreach (var index in builder.Metadata.GetIndexes()
                    .Where(value => value.Properties.Any(property => later.Contains(property.Name))).ToArray())
                    builder.Metadata.RemoveIndex(index);
                foreach (var property in later) builder.Ignore(property);
            }
        }
    }

    private static bool PostgreSqlRegressionIsRequired()
    {
        var value =
            Environment.GetEnvironmentVariable(
                RequireEnvironmentVariable);

        return
            string.Equals(
                value,
                "true",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                value,
                "1",
                StringComparison.Ordinal);
    }

    private static string RequireBaseConnection()
    {
        var connection =
            Environment.GetEnvironmentVariable(
                ConnectionEnvironmentVariable);

        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException(
                $"{ConnectionEnvironmentVariable} is required when " +
                $"{RequireEnvironmentVariable}=true.");
        }

        return connection;
    }

    /*
     * Test-local isolated database harness.
     *
     * The administrative connection is used only to create and drop
     * a unique regression database. Production/configured tenant
     * databases are never migrated by this test.
     */
    private sealed class
        DisposablePostgreSqlDatabase
        : IAsyncDisposable
    {
        private readonly string
            _administrativeConnectionString;

        private readonly string
            _databaseName;

        private bool
            _disposed;

        private DisposablePostgreSqlDatabase(
            string administrativeConnectionString,
            string databaseName,
            string connectionString)
        {
            _administrativeConnectionString =
                administrativeConnectionString;

            _databaseName =
                databaseName;

            ConnectionString =
                connectionString;
        }

        public string ConnectionString { get; }

        public static async Task<
            DisposablePostgreSqlDatabase>
            CreateAsync(
                string baseConnectionString)
        {
            var administrativeBuilder =
                new NpgsqlConnectionStringBuilder(
                    baseConnectionString)
                {
                    Pooling =
                        false
                };

            if (
                string.IsNullOrWhiteSpace(
                    administrativeBuilder.Database))
            {
                administrativeBuilder.Database =
                    "postgres";
            }

            var databaseName =
                "arty_step240gg_" +
                Guid.NewGuid()
                    .ToString("N");

            await using (
                var connection =
                    new NpgsqlConnection(
                        administrativeBuilder
                            .ConnectionString))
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

            var tenantBuilder =
                new NpgsqlConnectionStringBuilder(
                    administrativeBuilder
                        .ConnectionString)
                {
                    Database =
                        databaseName,

                    Pooling =
                        false
                };

            return new(
                administrativeBuilder.ConnectionString,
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
                    _administrativeConnectionString);

            await connection.OpenAsync();

            await using (
                var terminate =
                    connection.CreateCommand())
            {
                terminate.CommandText =
                    """
                    SELECT pg_terminate_backend(pid)
                    FROM pg_stat_activity
                    WHERE datname = @database_name
                      AND pid <> pg_backend_pid();
                    """;

                terminate.Parameters.AddWithValue(
                    "database_name",
                    _databaseName);

                await terminate.ExecuteNonQueryAsync();
            }

            await using (
                var drop =
                    connection.CreateCommand())
            {
                drop.CommandText =
                    $"""
                    DROP DATABASE IF EXISTS "{_databaseName}";
                    """;

                await drop.ExecuteNonQueryAsync();
            }
        }
    }
}