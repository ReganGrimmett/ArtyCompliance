namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceRemainingProviderSourceSyncLiveValidationContractTests
{
    [Fact]
    public void Validator_uses_canonical_authority_and_generic_dispatcher()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            ".OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceSyncDispatcherTenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".DispatchAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSyncModes.Manual",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_covers_exact_remaining_provider_set_without_resyncing_Entra()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "ComplianceOperationsSourceKeys.Intune",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceKeys.Defender",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceKeys.Azure",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceKeys.SharePoint",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.providers.live.entra_not_permitted",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "return 2;",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "return 1;",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_is_fail_closed_for_partial_identity_and_verifies_durable_state()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "connection_identity_incomplete",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceSyncRun",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceHealth",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceBinding",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceSourceObservation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!value.ActiveSyncRunId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.ConsecutiveFailures == 0",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!value.WasReplay",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_fail_closed_remaining_provider_live_command()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "--validate-compliance-remaining-provider-source-sync-live",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_REMAINING_PROVIDER_SOURCE_SYNC_LIVE|",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_REMAINING_PROVIDER_SOURCE_SYNC_LIVE_COMPLETE|",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "configuredCount",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "failedCount",
            program,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Configuration_inspector_is_read_only_and_reports_binding_state()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceRemainingProviderSourceSyncLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "InspectAllAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AsNoTracking()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ConnectionIdentityComplete",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ConfigurationValid",
            source,
            StringComparison.Ordinal);

        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--inspect-compliance-remaining-provider-source-sync-live-config",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_REMAINING_PROVIDER_CONFIG|",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "databaseChanged=false",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "remoteApiCalled=false",
            program,
            StringComparison.Ordinal);
    }
    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            segments.Aggregate(
                root,
                Path.Combine));
    }

    private static string FindRepositoryRoot()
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

        return directory?.FullName ??
            throw new InvalidOperationException(
                "Repository root could not be located.");
    }
}