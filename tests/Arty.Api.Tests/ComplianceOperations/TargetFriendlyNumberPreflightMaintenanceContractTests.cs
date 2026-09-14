namespace Arty.Api.Tests.ComplianceOperations;

public sealed class TargetFriendlyNumberPreflightMaintenanceContractTests
{
    private static readonly string RepositoryRoot =
        FindRepositoryRoot();

    private static readonly string ServiceSource =
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "TargetFriendlyNumberPreflightMaintenanceService.cs"));

    private static readonly string ProgramSource =
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                "apps",
                "arty-api",
                "Program.cs"));

    [Fact]
    public void MaintenanceInspection_UsesCanonicalTrustedTenantResolver()
    {
        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            ServiceSource);

        Assert.Contains(
            "OrganizationAuthorityStates",
            ServiceSource);

        Assert.DoesNotContain(
            "TenantDatabases",
            ServiceSource);
    }

    [Fact]
    public void MaintenanceInspection_IsReadOnly()
    {
        Assert.DoesNotContain(
            ".MigrateAsync(",
            ServiceSource);

        Assert.DoesNotContain(
            ".Migrate(",
            ServiceSource);

        Assert.DoesNotContain(
            "SaveChanges",
            ServiceSource);

        Assert.DoesNotContain(
            "ExecuteNonQuery",
            ServiceSource);

        Assert.DoesNotContain(
            "INSERT INTO",
            ServiceSource);

        Assert.DoesNotContain(
            "UPDATE assessment_",
            ServiceSource);

        Assert.DoesNotContain(
            "DELETE FROM assessment_",
            ServiceSource);
    }

    [Fact]
    public void MaintenanceInspection_CoversTaskFindingAndPoamCollisions()
    {
        Assert.Contains(
            "assessment_work_items",
            ServiceSource);

        Assert.Contains(
            "\"WorkItemKey\"",
            ServiceSource);

        Assert.Contains(
            "assessment_findings",
            ServiceSource);

        Assert.Contains(
            "\"ReferenceCode\"",
            ServiceSource);

        Assert.Contains(
            "assessment_poam_plans",
            ServiceSource);

        Assert.Contains(
            "\"PlanKey\"",
            ServiceSource);

        Assert.Contains(
            "HAVING COUNT(*) > 1",
            ServiceSource);
    }

    [Fact]
    public void MaintenanceInspection_ReportsNumericSequenceSafety()
    {
        Assert.Contains(
            "MaximumNumericSuffix",
            ServiceSource);

        Assert.Contains(
            "MaximumFitsInt64",
            ServiceSource);

        Assert.Contains(
            "::numeric",
            ServiceSource);

        Assert.Contains(
            "long.MaxValue",
            ServiceSource);
    }

    [Fact]
    public void Program_ExposesPreflightBeforeTenantMigrationCommand()
    {
        var inspectPosition =
            ProgramSource.IndexOf(
                "--inspect-target-friendly-numbers",
                StringComparison.Ordinal);

        var migratePosition =
            ProgramSource.IndexOf(
                "--migrate-tenants",
                StringComparison.Ordinal);

        Assert.True(
            inspectPosition >= 0);

        Assert.True(
            migratePosition >= 0);

        Assert.True(
            inspectPosition <
            migratePosition);

        Assert.Contains(
            "FRIENDLY_NUMBER_PREFLIGHT_COMPLETE",
            ProgramSource);
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln")) ||
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        ".git")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root was not found.");
    }
}