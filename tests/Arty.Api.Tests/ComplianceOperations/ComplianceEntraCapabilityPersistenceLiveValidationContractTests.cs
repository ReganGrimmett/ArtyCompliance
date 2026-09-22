namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraCapabilityPersistenceLiveValidationContractTests
{
    [Fact]
    public void Validator_uses_same_provisioned_tenant_boundary_as_migration()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraCapabilityPersistenceLiveValidationMaintenanceService.cs");

        Assert.Contains(
            ".TenantDatabases",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TenantProvisioningStatuses",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Provisioned",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SaveChanges",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".MigrateAsync(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ExecuteNonQuery",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_checks_exact_migration_and_nullable_varchar_250_column()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraCapabilityPersistenceLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "20260921140801_Step240MFR6EntraCapabilityLimitationPersistence",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetAppliedMigrationsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "information_schema.columns",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance_source_sync_runs",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CapabilityLimitationCode",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"character varying\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MaximumLength == 250",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"YES\"",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_read_only_capability_persistence_validation_command()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--validate-compliance-entra-capability-persistence-live",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_CAPABILITY_PERSISTENCE_LIVE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_CAPABILITY_PERSISTENCE_LIVE_COMPLETE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "databaseChanged=false",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    segments)
                .ToArray()));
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
            "Repository root could not be located.");
    }
}