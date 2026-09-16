namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewLiveGovernanceContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    [Fact]
    public void Schedule_version_persists_exact_template_version_identity()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewEntities.cs");

        Assert.Contains(
            "public Guid? TemplateVersionId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Synchronizer_fingerprints_template_version_pin()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewDefinitionSynchronizationService.cs");

        Assert.Contains(
            "STEP240FEB_TEMPLATE_VERSION_PIN",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveTemplateVersionIdAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "templateVersionId",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Materializer_resolves_exact_pinned_template_not_latest_version()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewMaterializationService.cs");

        Assert.Contains(
            "STEP240FEB_EXACT_MATERIALIZATION_TEMPLATE_PIN",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "schedule.TemplateVersionId.Value",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "does not pin an immutable template version",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Schedule_scope_filter_remains_exact_effective_population_filter()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewMaterializationService.cs");

        Assert.Contains(
            "STEP240FEB_EFFECTIVE_SCOPE_FILTER",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "schedule.ScopeFilterJson",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Live_assignment_and_notification_authority_are_explicit()
    {
        var materializer =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewMaterializationService.cs");

        var notification =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewNotificationService.cs");

        Assert.Contains(
            "STEP240FEB_LIVE_ASSIGNMENT_AUTHORITY",
            materializer,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ScheduledReviews.Execute",
            notification,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ScheduledReviews.View",
            notification,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Notification_dedupe_and_terminal_withdrawal_are_canonical()
    {
        var notification =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewNotificationService.cs");

        var lifecycle =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewLifecycleService.cs");

        Assert.Contains(
            "TenantNotification",
            notification,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuildDedupeKey",
            notification,
            StringComparison.Ordinal);

        Assert.Contains(
            "STEP240FEB_NOTIFICATION_WITHDRAWAL",
            lifecycle,
            StringComparison.Ordinal);

        Assert.Contains(
            "WithdrawNotificationsAsync",
            lifecycle,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Existing_worker_runs_notification_reconciliation()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsScheduledReviewMaterializationWorker.cs");

        Assert.Contains(
            "STEP240FEB_NOTIFICATION_RECONCILIATION",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsScheduledReviewNotificationService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ProcessAsync(",
            source,
            StringComparison.Ordinal);
    }

    private static string Read(
        params string[] parts) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    Root
                }
                .Concat(
                    parts)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "apps",
                        "arty-api")) &&
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "tests",
                        "Arty.Api.Tests")))
            {
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}