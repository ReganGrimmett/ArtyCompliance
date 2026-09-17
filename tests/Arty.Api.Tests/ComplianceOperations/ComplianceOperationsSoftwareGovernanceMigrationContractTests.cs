using System.Text.RegularExpressions;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSoftwareGovernanceMigrationContractTests
{
    private const string MigrationFileName =
        "20260917194509_Step240GFSoftwareGovernanceHistory.cs";

    [Fact]
    public void Up_is_table_only_additive()
    {
        var source =
            ReadMigration();

        Assert.Equal(
            1,
            Count(
                source,
                "migrationBuilder.CreateTable("));

        foreach (
            var forbidden in new[]
            {
                "migrationBuilder.AddColumn(",
                "migrationBuilder.AlterColumn(",
                "migrationBuilder.DropColumn(",
                "migrationBuilder.RenameColumn(",
                "migrationBuilder.RenameTable(",
                "migrationBuilder.UpdateData(",
                "migrationBuilder.Sql("
            })
        {
            Assert.DoesNotContain(
                forbidden,
                source);
        }
    }

    [Fact]
    public void
        Up_preserves_governance_history_constraints()
    {
        var source =
            ReadMigration();

        foreach (
            var required in new[]
            {
                "CK_compliance_software_governance_history_level",
                "CK_compliance_software_governance_history_previous_status",
                "CK_compliance_software_governance_history_status",
                "CK_compliance_software_governance_history_scope",
                "'Product','Version'",
                "'ReviewRequired','Authorized','Unauthorized','Exception'"
            })
        {
            Assert.Contains(
                required,
                source);
        }
    }

    [Fact]
    public void
        Up_creates_two_restricted_foreign_keys()
    {
        var source =
            ReadMigration();

        Assert.Equal(
            2,
            Count(
                source,
                "table.ForeignKey("));

        Assert.Equal(
            2,
            Count(
                source,
                "onDelete: ReferentialAction.Restrict"));

        Assert.Contains(
            "principalTable: \"compliance_software_products\"",
            source);

        Assert.Contains(
            "principalTable: \"compliance_software_versions\"",
            source);
    }

    [Fact]
    public void
        Up_creates_fk_support_and_composite_history_indexes()
    {
        var source =
            ReadMigration();

        Assert.Equal(
            4,
            Count(
                source,
                "migrationBuilder.CreateIndex("));

        Assert.Contains(
            "column: \"ComplianceSoftwareProductId\"",
            source);

        Assert.Contains(
            "column: \"ComplianceSoftwareVersionId\"",
            source);

        Assert.Matches(
            new Regex(
                @"columns:\s*new\[\]\s*\{\s*""TargetOrganizationId"",\s*""ComplianceSoftwareProductId"",\s*""OccurredAtUtc""\s*\}",
                RegexOptions.Singleline),
            source);

        Assert.Matches(
            new Regex(
                @"columns:\s*new\[\]\s*\{\s*""TargetOrganizationId"",\s*""ComplianceSoftwareVersionId"",\s*""OccurredAtUtc""\s*\}",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void
        Down_removes_only_the_new_history_table()
    {
        var source =
            ReadMigration();

        var down =
            DownBody(
                source);

        Assert.Equal(
            1,
            Count(
                down,
                "migrationBuilder.DropTable("));

        Assert.Contains(
            "name: \"compliance_software_governance_history\"",
            down);

        Assert.DoesNotContain(
            "name: \"compliance_software_products\"",
            down);

        Assert.DoesNotContain(
            "name: \"compliance_software_versions\"",
            down);
    }

    private static int Count(
        string source,
        string value)
    {
        var count =
            0;

        var offset =
            0;

        while (true)
        {
            var index =
                source.IndexOf(
                    value,
                    offset,
                    StringComparison.Ordinal);

            if (index < 0)
            {
                return count;
            }

            count++;

            offset =
                index +
                value.Length;
        }
    }

    private static string DownBody(
        string source)
    {
        var index =
            source.IndexOf(
                "protected override void Down",
                StringComparison.Ordinal);

        Assert.True(
            index >= 0);

        return source[index..];
    }

    private static string ReadMigration()
    {
        var path =
            Path.Combine(
                FindRepoRoot(),
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Migrations",
                MigrationFileName);

        Assert.True(
            File.Exists(
                path),
            $"Migration not found: {path}");

        return File.ReadAllText(
            path);
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory =
            new(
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