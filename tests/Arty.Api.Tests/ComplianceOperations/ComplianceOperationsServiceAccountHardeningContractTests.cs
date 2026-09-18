namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountHardeningContractTests
{
    [Fact]
    public void Service_account_rules_expose_configurable_name_patterns()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsSchemas.cs");

        Assert.Contains(
            "NamePatterns",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "DefaultServiceAccountNamePatterns",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "name_pattern_invalid",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "TimeSpan.FromMilliseconds",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Entra_collector_no_longer_owns_name_pattern_regex()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "Microsoft",
                "ComplianceEntraCollectors.cs");

        Assert.DoesNotContain(
            "ServiceAccountNamePattern",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "signals.Add(\n                \"name-pattern\")",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Settings_mutation_reevaluates_service_accounts()
    {
        var source =
            ReadRepoFile(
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
                "await ReevaluateServiceAccountsBeforeSettingsPersistenceAsync("));

        Assert.Equal(
            3,
            Count(
                source,
                "ReevaluateServiceAccountsBeforeSettingsPersistenceAsync("));
    }

    [Fact]
    public void Ingestion_and_reconciliation_have_service_account_hooks()
    {
        var source =
            ReadRepoFile(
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
                "await ReevaluateServiceAccountAfterPersistenceAsync("));

        Assert.Equal(
            2,
            Count(
                source,
                "await ReevaluateServiceAccountsAfterReconciliationAsync("));
    }

    [Fact]
    public void Service_account_profile_has_durable_active_state()
    {
        var entity =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryEntities.cs");

        var model =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryModelConfiguration.cs");

        Assert.Contains(
            "public bool IsActive { get; set; } = true;",
            entity,
            StringComparison.Ordinal);

        Assert.Contains(
            "entity.Property(x => x.IsActive)",
            model,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Scheduled_reviews_exclude_inactive_service_accounts()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewMaterializationService.cs");

        Assert.Contains(
            "profile.IsActive &&",
            source,
            StringComparison.Ordinal);
    }

    private static int Count(
        string text,
        string value)
    {
        var count =
            0;

        var offset =
            0;

        while (
            (
                offset =
                    text.IndexOf(
                        value,
                        offset,
                        StringComparison.Ordinal)
            ) >= 0)
        {
            count++;

            offset +=
                value.Length;
        }

        return count;
    }

    private static string ReadRepoFile(
        params string[] segments)
    {
        var path =
            segments.Aggregate(
                FindRepoRoot(),
                Path.Combine);

        Assert.True(
            File.Exists(path),
            $"Repository file not found: {path}");

        return File.ReadAllText(
            path)
            .Replace(
                "\r\n",
                "\n");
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