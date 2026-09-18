using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountHardeningMigrationContractTests
{
    private const string MigrationFileName =
        "20260918121806_Step240GEServiceAccountHardening.cs";

    [Fact]
    public void
        Migration_adds_active_state_governance_history_and_lineage_columns()
    {
        var up =
            ReadUpMigration();

        Assert.Contains(
            "name: \"IsActive\"",
            up);

        Assert.Contains(
            "compliance_service_account_governance_history",
            up);

        Assert.Equal(
            2,
            Count(
                up,
                "name: \"ServiceAccountGovernanceHistoryId\""));

        Assert.Contains(
            "columns: new[] { \"TargetOrganizationId\", \"IsActive\", \"DetectionStatus\" }",
            up);
    }

    [Fact]
    public void
        Migration_extends_both_lineage_constraints_to_four_exclusive_modes()
    {
        var up =
            ReadUpMigration();

        Assert.Equal(
            2,
            Count(
                up,
                "ServiceAccountGovernanceHistoryId\\\" IS NOT NULL"));

        Assert.Equal(
            2,
            Count(
                up,
                "SoftwareGovernanceHistoryId\\\" IS NOT NULL"));

        Assert.Equal(
            2,
            Count(
                up,
                "AutomationConditionId\\\" IS NOT NULL"));

        Assert.Equal(
            2,
            Count(
                up,
                "SourceBindingId\\\" IS NOT NULL"));

        Assert.Equal(
            4,
            Count(
                up,
                "SourceKey\\\" = 'ComplianceOperationsGovernance'"));
    }

    [Fact]
    public void
        Migration_uses_restrictive_foreign_keys_for_governance_and_owner_integrity()
    {
        var up =
            ReadUpMigration();

        Assert.Contains(
            "principalTable: \"compliance_service_account_profiles\"",
            up);

        Assert.Equal(
            2,
            Count(
                up,
                "principalTable: \"compliance_service_account_governance_history\""));

        Assert.True(
            Count(
                up,
                "principalTable: \"compliance_users\"") >=
            3);

        Assert.Equal(
            6,
            Count(
                up,
                "onDelete: ReferentialAction.Restrict"));

        Assert.DoesNotContain(
            "onDelete: ReferentialAction.Cascade",
            up);
    }

    [Fact]
    public void
        Migration_down_fails_closed_before_destructive_rollback_when_governed_lineage_exists()
    {
        var down =
            ReadDownMigration();

        var guardIndex =
            down.IndexOf(
                "migrationBuilder.Sql(",
                StringComparison.Ordinal);

        var destructiveIndex =
            down.IndexOf(
                "migrationBuilder.DropForeignKey(",
                StringComparison.Ordinal);

        Assert.True(
            guardIndex >= 0,
            "Expected a fail-closed rollback SQL guard.");

        Assert.True(
            destructiveIndex > guardIndex,
            "Rollback guard must execute before destructive foreign-key removal.");

        Assert.Contains(
            "IF EXISTS",
            down);

        Assert.Contains(
            "RAISE EXCEPTION",
            down);

        Assert.Contains(
            "compliance_service_account_governance_history",
            down);

        Assert.Contains(
            "ServiceAccountGovernanceHistoryId",
            down);
    }

    [Fact]
    public void
        Migration_down_restores_pre_hardening_profile_index_and_three_mode_lineage()
    {
        var down =
            ReadDownMigration();

        var restoreStart =
            down.IndexOf(
                "columns: new[] { \"TargetOrganizationId\", \"DetectionStatus\" }",
                StringComparison.Ordinal);

        Assert.True(
            restoreStart >= 0,
            "Expected restoration of the pre-hardening profile index.");

        var restore =
            down.Substring(
                restoreStart);

        Assert.DoesNotContain(
            "ServiceAccountGovernanceHistoryId\\\" IS",
            restore);

        Assert.Equal(
            2,
            Count(
                restore,
                "SoftwareGovernanceHistoryId\\\" IS NOT NULL"));

        Assert.Equal(
            2,
            Count(
                restore,
                "AutomationConditionId\\\" IS NOT NULL"));

        Assert.Equal(
            2,
            Count(
                restore,
                "SourceBindingId\\\" IS NOT NULL"));

        Assert.Equal(
            2,
            Count(
                restore,
                "SourceKey\\\" = 'ComplianceOperationsGovernance'"));
    }

    private static string
        ReadUpMigration()
    {
        var source =
            ReadMigration();

        const string upMarker =
            "protected override void Up(MigrationBuilder migrationBuilder)";

        const string downMarker =
            "protected override void Down(MigrationBuilder migrationBuilder)";

        var start =
            source.IndexOf(
                upMarker,
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                downMarker,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0,
            "Migration Up method was not found.");

        Assert.True(
            end > start,
            "Migration Down method was not found after Up.");

        return source.Substring(
            start,
            end - start);
    }

    private static string
        ReadDownMigration()
    {
        var source =
            ReadMigration();

        const string downMarker =
            "protected override void Down(MigrationBuilder migrationBuilder)";

        var start =
            source.IndexOf(
                downMarker,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0,
            "Migration Down method was not found.");

        return source.Substring(
            start);
    }

    private static string
        ReadMigration()
    {
        var directory =
            new DirectoryInfo(
                Directory.GetCurrentDirectory());

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Migrations",
                    MigrationFileName);

            if (File.Exists(
                    path))
            {
                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not locate migration '{MigrationFileName}'.");
    }

    private static int
        Count(
            string source,
            string value) =>
        Regex.Matches(
                source,
                Regex.Escape(
                    value))
            .Count;
}
