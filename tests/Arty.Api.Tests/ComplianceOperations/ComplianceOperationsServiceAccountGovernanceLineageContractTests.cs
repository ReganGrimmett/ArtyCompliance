namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountGovernanceLineageContractTests
{
    [Fact]
    public void Normalized_change_and_review_expose_service_account_history_lineage()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewEntities.cs");

        Assert.Equal(
            2,
            Count(
                source,
                "public Guid? ServiceAccountGovernanceHistoryId"));
    }

    [Fact]
    public void Both_lineage_constraints_have_four_exclusive_arms()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewModelConfiguration.cs");

        foreach (
            var constraint in new[]
            {
                "CK_compliance_normalized_changes_lineage",
                "CK_compliance_change_reviews_lineage"
            })
        {
            var start =
                source.IndexOf(
                    constraint,
                    StringComparison.Ordinal);

            Assert.True(
                start >= 0);

            var windowLength =
                Math.Min(
                    5000,
                    source.Length - start);

            var window =
                source.Substring(
                    start,
                    windowLength);

            Assert.Contains(
                "ServiceAccountGovernanceHistoryId",
                window,
                StringComparison.Ordinal);

            Assert.Contains(
                "SoftwareGovernanceHistoryId",
                window,
                StringComparison.Ordinal);

            Assert.Contains(
                "AutomationConditionId",
                window,
                StringComparison.Ordinal);

            Assert.Contains(
                "SourceBindingId",
                window,
                StringComparison.Ordinal);

            Assert.Contains(
                "ComplianceOperationsAutomation",
                window,
                StringComparison.Ordinal);

            Assert.Contains(
                "ComplianceOperationsGovernance",
                window,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Normalized_change_and_review_have_restrict_history_fks()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewModelConfiguration.cs");

        Assert.Equal(
            2,
            Count(
                source,
                "entity.HasOne<ComplianceServiceAccountGovernanceHistory>()"));

        Assert.Equal(
            2,
            Count(
                source,
                "value.ServiceAccountGovernanceHistoryId"));
    }

    [Fact]
    public void Change_review_materialization_propagates_service_account_lineage()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsChangeReviewMaterializationService.cs");

        Assert.Contains(
            "ServiceAccountGovernanceHistoryId =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "change.ServiceAccountGovernanceHistoryId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsServiceAccountGovernanceLineage",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Governance_change_contract_requires_exclusive_source_free_lineage()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsServiceAccountGovernanceChangeContracts.cs");

        foreach (
            var required in new[]
            {
                "ServiceAccountGovernanceHistoryId.HasValue",
                "!change.SoftwareGovernanceHistoryId.HasValue",
                "!change.AutomationConditionId.HasValue",
                "!change.SourceBindingId.HasValue",
                "!change.BeforeObservationId.HasValue",
                "!change.TriggerObservationId.HasValue",
                "\"ComplianceOperationsGovernance\"",
                "\"System\""
            })
        {
            Assert.Contains(
                required,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Metadata_governance_queues_canonical_governance_changed_change()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsServiceAccountGovernanceService.Metadata.cs");

        Assert.Contains(
            "QueueGovernanceChanged(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ServiceAccountGovernanceHistoryId =",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsServiceAccountGovernanceChangeContracts",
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
            offset += value.Length;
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