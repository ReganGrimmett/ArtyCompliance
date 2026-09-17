namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryRemainingProjectionLiveValidationContractTests
{
    [Fact]
    public void Validator_uses_only_canonical_authority_resolution()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TenantDatabases",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_exercises_every_F4_projection_family()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService.cs");

        foreach (var expected in new[]
        {
            "ComplianceOperationsSourceObjectKinds.GroupMembership",
            "ComplianceOperationsSourceObjectKinds.GroupOwner",
            "ComplianceOperationsSourceObjectKinds.PrivilegedAssignment",
            "ComplianceServiceAccountProfile",
            "ComplianceOperationsSourceObjectKinds.SoftwareProduct",
            "ComplianceOperationsSourceObjectKinds.SoftwareVersion",
            "ComplianceOperationsSourceObjectKinds.SoftwareInstallation",
            "ComplianceOperationsSourceObjectKinds.SharePointAccess"
        })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Validator_checks_privilege_catalog_and_possible_likely_service_account_behavior()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "entra.global-administrator",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PrivilegeCatalogNotEnabled",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "name-pattern",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "privileged-assignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Possible",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Likely",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "service_account_possible_invalid",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "service_account_likely_invalid",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_rolls_back_and_verifies_zero_synthetic_persistence()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryRemainingProjectionLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "BeginTransactionAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RollbackAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CountFixtureSourceRowsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CountRetainedCanonicalRowsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SyntheticPersistenceRetained",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_remaining_projection_live_validation_command()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--validate-compliance-inventory-remaining-projections-live",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_INVENTORY_REMAINING_LIVE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_INVENTORY_REMAINING_LIVE_COMPLETE|",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] segments)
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

        Assert.NotNull(directory);

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    directory!.FullName
                }
                .Concat(segments)
                .ToArray()));
    }
}