namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountGovernanceMigrationContractTests
{
    [Fact]
    public void Up_normalizes_legacy_statuses_before_new_constraints()
    {
        var source =
            ReadMigration();

        var normalization =
            source.IndexOf(
                "STEP240GE_LEGACY_DATA_NORMALIZATION",
                StringComparison.Ordinal);

        var constraint =
            source.IndexOf(
                "name: \"CK_compliance_service_account_confirmed_subtype\"",
                StringComparison.Ordinal);

        Assert.True(
            normalization >= 0);

        Assert.True(
            constraint > normalization);

        Assert.Contains(
            "SET \"DetectionStatus\" = 'Likely'",
            source);

        Assert.Contains(
            "WHERE \"DetectionStatus\" = 'Candidate'",
            source);

        Assert.Contains(
            "SET \"DetectionStatus\" = 'NotServiceAccount'",
            source);

        Assert.Contains(
            "WHERE \"DetectionStatus\" = 'Excluded'",
            source);
    }

    [Fact]
    public void Up_preserves_historical_confirmed_subtype_before_conversion()
    {
        var source =
            ReadMigration();

        var historyInsert =
            source.IndexOf(
                "INSERT INTO \"compliance_service_account_classification_history\"",
                StringComparison.Ordinal);

        var sentinelUpdate =
            source.IndexOf(
                "SET \"Subtype\" = 'LegacyUnspecified'",
                StringComparison.Ordinal);

        Assert.True(
            historyInsert >= 0);

        Assert.True(
            sentinelUpdate > historyInsert);

        Assert.Contains(
            "\"PreviousSubtype\"",
            source);

        Assert.Contains(
            "'SystemMigration'",
            source);
    }

    [Fact]
    public void Legacy_unspecified_is_not_user_selectable()
    {
        var catalog =
            ReadRepoFile(
                "shared",
                "Arty.Application",
                "ComplianceOperations",
                "ComplianceOperationsInventoryCatalog.cs");

        var selectableStart =
            catalog.IndexOf(
                "public static IReadOnlyList<string> Values",
                StringComparison.Ordinal);

        var persistenceStart =
            catalog.IndexOf(
                "public static IReadOnlyList<string> PersistenceValues",
                StringComparison.Ordinal);

        Assert.True(
            selectableStart >= 0);

        Assert.True(
            persistenceStart > selectableStart);

        var selectableBlock =
            catalog.Substring(
                selectableStart,
                persistenceStart - selectableStart);

        Assert.DoesNotContain(
            "LegacyUnspecified",
            selectableBlock);

        Assert.Contains(
            "LegacyUnspecified",
            catalog.Substring(
                persistenceStart));
    }

    [Fact]
    public void Up_preserves_not_service_account_residual_subtype()
    {
        var source =
            ReadMigration();

        Assert.Contains(
            "profile.\"DetectionStatus\" = 'NotServiceAccount'",
            source);

        Assert.Contains(
            "profile.\"Subtype\" IS NOT NULL",
            source);

        Assert.Contains(
            "SET \"Subtype\" = NULL",
            source);
    }

    [Fact]
    public void Up_fails_closed_for_automatic_state_with_governed_subtype()
    {
        var source =
            ReadMigration();

        Assert.Contains(
            "\"DetectionStatus\" IN ('Possible', 'Likely')",
            source);

        Assert.Contains(
            "RAISE EXCEPTION",
            source);

        Assert.Contains(
            "Explicit remediation is required",
            source);
    }

    [Fact]
    public void Down_drops_new_constraints_before_restoring_historical_subtype()
    {
        var source =
            ReadMigration();

        var down =
            source.IndexOf(
                "protected override void Down",
                StringComparison.Ordinal);

        var constraintDrop =
            source.IndexOf(
                "migrationBuilder.DropCheckConstraint(",
                down,
                StringComparison.Ordinal);

        var restoration =
            source.IndexOf(
                "history.\"PreviousSubtype\"",
                down,
                StringComparison.Ordinal);

        Assert.True(
            constraintDrop >= 0);

        Assert.True(
            restoration > constraintDrop);
    }

    [Fact]
    public void Down_restores_history_before_dropping_history_table_and_legacy_constraint()
    {
        var source =
            ReadMigration();

        var down =
            source.IndexOf(
                "protected override void Down",
                StringComparison.Ordinal);

        var restoration =
            source.IndexOf(
                "STEP240GE_LEGACY_DATA_ROLLBACK_NORMALIZATION",
                down,
                StringComparison.Ordinal);

        var historyDrop =
            source.IndexOf(
                "migrationBuilder.DropTable(",
                down,
                StringComparison.Ordinal);

        /*
         * This is inspection of C# migration source, not executed SQL.
         * Locate the legacy AddCheckConstraint declaration by its
         * constraint name so C# quote escaping cannot invalidate the
         * ordering assertion.
         */
        var oldConstraint =
            source.LastIndexOf(
                "name: \"CK_compliance_service_account_detection_status\"",
                StringComparison.Ordinal);

        Assert.True(
            restoration >= 0);

        Assert.True(
            historyDrop > restoration);

        Assert.True(
            oldConstraint > historyDrop);

        Assert.Contains(
            "SET \"DetectionStatus\" = 'Candidate'",
            source);

        Assert.Contains(
            "SET \"DetectionStatus\" = 'Excluded'",
            source);
    }

    private static string ReadMigration()
    {
        var migrations =
            Directory.GetFiles(
                Path.Combine(
                    FindRepoRoot(),
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Migrations"),
                "*_Step240GEServiceAccountGovernance.cs",
                SearchOption.TopDirectoryOnly);

        Assert.Single(
            migrations);

        return File.ReadAllText(
            migrations[0]);
    }

    private static string ReadRepoFile(
        params string[] segments)
    {
        var path =
            segments.Aggregate(
                FindRepoRoot(),
                Path.Combine);

        Assert.True(
            File.Exists(
                path),
            $"Repository file not found: {path}");

        return File.ReadAllText(
            path);
    }

    private static string FindRepoRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps")))
        {
            directory =
                directory.Parent;
        }

        Assert.NotNull(
            directory);

        return directory!.FullName;
    }
}