namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsUnauthorizedSoftwareAutomationContractTests
{
    [Fact]
    public void
        Automation_service_preserves_episode_and_Finding_lineage()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsUnauthorizedSoftwareAutomationService.cs");

        foreach (
            var required in new[]
            {
                "SoftwareUnauthorizedInstallation",
                "SoftwareInstallation",
                "previousFindingId",
                "PrepareFindingAsync",
                "software.unauthorized-detected",
                "SoftwareInstallationLinkType",
                "SoftwareProductLinkType",
                "SoftwareVersionLinkType",
                "DeviceLinkType"
            })
        {
            Assert.Contains(
                required,
                source);
        }
    }

    [Fact]
    public void
        Ingestion_and_reconciliation_recalculate_unauthorized_software()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.cs");

        Assert.Equal(
            2,
            Count(
                source,
                "EvaluateUnauthorizedSoftwareAfterPersistenceAsync("));

        Assert.Equal(
            2,
            Count(
                source,
                "EvaluateUnauthorizedSoftwareAfterReconciliationAsync("));

        var helper =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.UnauthorizedSoftware.cs");

        Assert.Contains(
            "SoftwareInstallation",
            helper);

        Assert.Contains(
            "SoftwareProduct",
            helper);

        Assert.Contains(
            "SoftwareVersion",
            helper);

        Assert.Contains(
            "ComplianceOperationsSourceObjectKinds.Device",
            helper);

        Assert.Contains(
            "ComplianceOperationsSyncScopes.Software",
            helper);
    }

    [Fact]
    public void
        Settings_changes_recalculate_rules_and_responsibility()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsTenantService.cs");

        Assert.Equal(
            2,
            Count(
                source,
                "await ReevaluateUnauthorizedSoftwareBeforeSettingsPersistenceAsync("));

        Assert.Equal(
            3,
            Count(
                source,
                "ReevaluateUnauthorizedSoftwareBeforeSettingsPersistenceAsync("));

        Assert.Contains(
            ".SoftwareRules",
            source);

        Assert.Contains(
            ".Responsibilities",
            source);

        Assert.Contains(
            "EvaluateTargetWithConfigurationAsync",
            source);
    }

    [Fact]
    public void
        Governance_mutations_emit_change_and_recalculate_installations()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSoftwareGovernanceService.cs");

        Assert.Equal(
            3,
            Count(
                source,
                "QueueAuthorizationChanged("));

        Assert.Contains(
            "\"software.authorization-changed\"",
            source);

        Assert.Contains(
            "EvaluateProductWithConfigurationAsync",
            source);

        Assert.Contains(
            "EvaluateVersionWithConfigurationAsync",
            source);

        Assert.Contains(
            "ComplianceOperationsGovernanceChangeContracts",
            source);
    }

    [Fact]
    public void
        Normalized_change_lineage_supports_governance_without_falsifying_automation()
    {
        var entities =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewEntities.cs");

        Assert.Contains(
            "SoftwareGovernanceHistoryId",
            entities);

        Assert.Contains(
            "ComplianceOperationsGovernanceChangeContracts",
            entities);

        Assert.Contains(
            "ComplianceOperationsGovernance",
            entities);

        var model =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewModelConfiguration.cs");

        Assert.Contains(
            "SoftwareGovernanceHistoryId",
            model);

        Assert.Contains(
            "CK_compliance_normalized_changes_lineage",
            model);

        Assert.Contains(
            "CK_compliance_change_reviews_lineage",
            model);

        Assert.Contains(
            "ComplianceOperationsGovernance",
            model);

        var materialization =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationService.cs");

        Assert.Contains(
            "IsSoftwareGovernanceLineage",
            materialization);

        Assert.Contains(
            "change.SoftwareGovernanceHistoryId",
            materialization);
    }

    [Fact]
    public void
        Source_driven_detector_does_not_claim_governance_change_types()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewEntities.cs");

        var start =
            source.IndexOf(
                "SourceDrivenTypes",
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        var end =
            source.IndexOf(
                "public static bool IsSourceDrivenChangeType",
                start,
                StringComparison.Ordinal);

        Assert.True(
            end > start);

        var section =
            source[start..end];

        Assert.DoesNotContain(
            "software.unauthorized-detected",
            section);

        Assert.DoesNotContain(
            "software.authorization-changed",
            section);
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

    private static string Read(
        params string[] segments)
    {
        var path =
            segments.Aggregate(
                FindRepoRoot(),
                Path.Combine);

        Assert.True(
            File.Exists(
                path),
            $"Source file was not found: {path}");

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