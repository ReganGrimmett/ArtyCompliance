using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class ComplianceInventoryMetricSnapshot
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    /*
     * One immutable metric snapshot per successfully completed
     * source synchronization run. This makes capture idempotent
     * across connector retries/replays.
     */
    public Guid SourceSyncRunId { get; set; }

    public DateTime CapturedAtUtc { get; set; } =
        DateTime.UtcNow;

    public int Users { get; set; }

    public int Devices { get; set; }

    public int Groups { get; set; }

    public int PrivilegedUsers { get; set; }

    public int ServiceAccounts { get; set; }

    public int Software { get; set; }
}

public sealed record ComplianceOperationsInventoryMetricTrend(
    int CurrentCount,
    int? PreviousPeriodCount,
    int? AbsoluteDelta,
    double? PercentageDelta,
    int WindowDays,
    DateTime? BaselineAtUtc);

public sealed record ComplianceOperationsInventoryTrendSummary(
    ComplianceOperationsInventoryMetricTrend? Users,
    ComplianceOperationsInventoryMetricTrend? Devices,
    ComplianceOperationsInventoryMetricTrend? Groups,
    ComplianceOperationsInventoryMetricTrend? PrivilegedAccess,
    ComplianceOperationsInventoryMetricTrend? ServiceAccounts,
    ComplianceOperationsInventoryMetricTrend? Software);

public sealed record ComplianceOperationsInventoryDistributionItem(
    string CategoryKey,
    string DisplayName,
    int Count);

public sealed record ComplianceOperationsInventoryDailyChangeSummary(
    DateTime DateUtc,
    int ChangeCount);

public sealed record ComplianceOperationsInventoryTopSoftwareSummary(
    Guid ProductId,
    string DisplayName,
    string? Publisher,
    int InstallationCount,
    int? DeviceCount,
    string GovernanceStatus);

public sealed record ComplianceOperationsInventoryRecentActivitySummary(
    Guid ChangeReviewId,
    string FriendlyNumber,
    string CategoryKey,
    string ChangeType,
    string Title,
    string Status,
    DateTime DetectedAtUtc);

public sealed record ComplianceOperationsInventoryDashboardAnalytics(
    ComplianceOperationsInventoryTrendSummary Trends,
    IReadOnlyList<ComplianceOperationsInventoryDistributionItem>
        Distribution,
    IReadOnlyList<ComplianceOperationsInventoryDailyChangeSummary>
        ChangesLast30Days,
    IReadOnlyList<ComplianceOperationsInventoryTopSoftwareSummary>
        TopSoftware,
    IReadOnlyList<ComplianceOperationsInventoryRecentActivitySummary>
        RecentActivity);

public static class
    ComplianceOperationsInventoryMetricSnapshotModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(
            modelBuilder);

        modelBuilder.Entity<ComplianceInventoryMetricSnapshot>(
            entity =>
            {
                entity.ToTable(
                    "compliance_inventory_metric_snapshots",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_inventory_metric_snapshot_counts",
                            "\"Users\" >= 0 AND " +
                            "\"Devices\" >= 0 AND " +
                            "\"Groups\" >= 0 AND " +
                            "\"PrivilegedUsers\" >= 0 AND " +
                            "\"ServiceAccounts\" >= 0 AND " +
                            "\"Software\" >= 0");
                    });

                entity.HasKey(
                    value =>
                        value.Id);

                entity.HasIndex(
                        value =>
                            value.SourceSyncRunId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_inventory_metric_snapshot_sync_run");

                entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.CapturedAtUtc
                            })
                    .HasDatabaseName(
                        "IX_compliance_inventory_metric_snapshot_target_capture");

                entity.HasOne<ComplianceSourceSyncRun>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.SourceSyncRunId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}

public static class
    ComplianceOperationsInventoryMetricSnapshotService
{
    public static async Task CaptureAsync(
        TenantDbContext db,
        ComplianceSourceSyncRun run,
        DateTime capturedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            run);

        if (
            run.TargetOrganizationId ==
                Guid.Empty ||
            run.Id ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "A persisted target-scoped synchronization run is required.",
                nameof(run));
        }

        if (
            !string.Equals(
                run.Status,
                ComplianceOperationsSyncRunStatuses
                    .Succeeded,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Inventory metric snapshots can only be captured for successful synchronization runs.");
        }

        if (
            capturedAtUtc.Kind !=
            DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Inventory metric snapshot time must be UTC.",
                nameof(capturedAtUtc));
        }

        var alreadyCaptured =
            await db
                .Set<ComplianceInventoryMetricSnapshot>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.SourceSyncRunId ==
                            run.Id,
                    cancellationToken);

        if (alreadyCaptured)
        {
            return;
        }

        var target =
            run.TargetOrganizationId;

        var users =
            await db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        !value.IsDeleted,
                    cancellationToken);

        var devices =
            await db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        !value.IsDeleted,
                    cancellationToken);

        var groups =
            await db
                .Set<ComplianceGroup>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        !value.IsDeleted,
                    cancellationToken);

        var privilegedUsers =
            await db
                .Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.IsCurrent)
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .CountAsync(
                    cancellationToken);

        var serviceAccounts =
            await db
                .Set<ComplianceServiceAccountProfile>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        value.IsActive &&
                        value.DetectionStatus ==
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .Confirmed,
                    cancellationToken);

        var software =
            await db
                .Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            target &&
                        !value.IsDeleted,
                    cancellationToken);

        db.Set<ComplianceInventoryMetricSnapshot>()
            .Add(
                new ComplianceInventoryMetricSnapshot
                {
                    TargetOrganizationId =
                        target,

                    SourceSyncRunId =
                        run.Id,

                    CapturedAtUtc =
                        capturedAtUtc,

                    Users =
                        users,

                    Devices =
                        devices,

                    Groups =
                        groups,

                    PrivilegedUsers =
                        privilegedUsers,

                    ServiceAccounts =
                        serviceAccounts,

                    Software =
                        software
                });

        await db.SaveChangesAsync(
            cancellationToken);
    }
}

public static class
    ComplianceOperationsInventoryDashboardReadService
{
    public const int TrendWindowDays =
        30;

    private const int MaximumBaselineAgeDays =
        7;

    private static readonly string[] CanonicalSubjects =
    [
        ComplianceOperationsChangeCategories.Users,
        ComplianceOperationsChangeCategories.Devices,
        ComplianceOperationsChangeCategories.Groups,
        ComplianceOperationsChangeCategories.PrivilegedAccess,
        ComplianceOperationsChangeCategories.ServiceAccounts,
        ComplianceOperationsChangeCategories.Software
    ];

    public static async Task<
        ComplianceOperationsInventoryDashboardAnalytics>
        ProjectAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            DateTime evaluatedAtUtc,
            ComplianceOperationsInventoryUsersSummary? users,
            ComplianceOperationsInventoryPrivilegedSummary?
                privilegedUsers,
            ComplianceOperationsInventoryDevicesSummary? devices,
            ComplianceOperationsGroupsSummary? groups,
            ComplianceOperationsInventorySoftwareSummary? software,
            ComplianceOperationsInventoryServiceAccountsSummary?
                serviceAccounts,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            permissions);

        if (
            targetOrganizationId ==
            Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (
            evaluatedAtUtc.Kind !=
            DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Inventory dashboard evaluation time must be UTC.",
                nameof(evaluatedAtUtc));
        }

        var trends =
            await ProjectTrendsAsync(
                db,
                targetOrganizationId,
                evaluatedAtUtc,
                users,
                privilegedUsers,
                devices,
                groups,
                software,
                serviceAccounts,
                cancellationToken);

        var distribution =
            ProjectDistribution(
                users,
                privilegedUsers,
                devices,
                groups,
                software,
                serviceAccounts);

        var authorizedChangeSubjects =
            AuthorizedChangeSubjects(
                permissions);

        var changes =
            await ProjectDailyChangesAsync(
                db,
                targetOrganizationId,
                authorizedChangeSubjects,
                evaluatedAtUtc,
                cancellationToken);

        var topSoftware =
            await ProjectTopSoftwareAsync(
                db,
                targetOrganizationId,
                permissions,
                cancellationToken);

        var recentActivity =
            await ProjectRecentActivityAsync(
                db,
                targetOrganizationId,
                authorizedChangeSubjects,
                cancellationToken);

        return new(
            trends,
            distribution,
            changes,
            topSoftware,
            recentActivity);
    }

    private static async Task<
        ComplianceOperationsInventoryTrendSummary>
        ProjectTrendsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime evaluatedAtUtc,
            ComplianceOperationsInventoryUsersSummary? users,
            ComplianceOperationsInventoryPrivilegedSummary?
                privilegedUsers,
            ComplianceOperationsInventoryDevicesSummary? devices,
            ComplianceOperationsGroupsSummary? groups,
            ComplianceOperationsInventorySoftwareSummary? software,
            ComplianceOperationsInventoryServiceAccountsSummary?
                serviceAccounts,
            CancellationToken cancellationToken)
    {
        var cutoff =
            evaluatedAtUtc.AddDays(
                -TrendWindowDays);

        var oldestAccepted =
            cutoff.AddDays(
                -MaximumBaselineAgeDays);

        var baseline =
            await db
                .Set<ComplianceInventoryMetricSnapshot>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.CapturedAtUtc <=
                            cutoff &&
                        value.CapturedAtUtc >=
                            oldestAccepted)
                .OrderByDescending(
                    value =>
                        value.CapturedAtUtc)
                .ThenByDescending(
                    value =>
                        value.Id)
                .FirstOrDefaultAsync(
                    cancellationToken);

        return new(
            users is null
                ? null
                : Trend(
                    users.TotalUsers,
                    baseline?.Users,
                    baseline?.CapturedAtUtc),

            devices is null
                ? null
                : Trend(
                    devices.TotalDevices,
                    baseline?.Devices,
                    baseline?.CapturedAtUtc),

            groups is null
                ? null
                : Trend(
                    groups.TotalGroups,
                    baseline?.Groups,
                    baseline?.CapturedAtUtc),

            privilegedUsers is null
                ? null
                : Trend(
                    privilegedUsers.DistinctPrivilegedUsers,
                    baseline?.PrivilegedUsers,
                    baseline?.CapturedAtUtc),

            serviceAccounts is null
                ? null
                : Trend(
                    serviceAccounts.ConfirmedServiceAccounts,
                    baseline?.ServiceAccounts,
                    baseline?.CapturedAtUtc),

            software is null
                ? null
                : Trend(
                    software.TotalProducts,
                    baseline?.Software,
                    baseline?.CapturedAtUtc));
    }

    private static
        ComplianceOperationsInventoryMetricTrend
        Trend(
            int current,
            int? previous,
            DateTime? baselineAtUtc)
    {
        if (!previous.HasValue)
        {
            return new(
                current,
                null,
                null,
                null,
                TrendWindowDays,
                null);
        }

        var delta =
            current -
            previous.Value;

        double? percentage =
            previous.Value == 0
                ? current == 0
                    ? 0
                    : null
                : Math.Round(
                    (
                        (double)delta /
                        previous.Value
                    ) *
                    100,
                    1,
                    MidpointRounding.AwayFromZero);

        return new(
            current,
            previous.Value,
            delta,
            percentage,
            TrendWindowDays,
            baselineAtUtc);
    }

    private static IReadOnlyList<
        ComplianceOperationsInventoryDistributionItem>
        ProjectDistribution(
            ComplianceOperationsInventoryUsersSummary? users,
            ComplianceOperationsInventoryPrivilegedSummary?
                privilegedUsers,
            ComplianceOperationsInventoryDevicesSummary? devices,
            ComplianceOperationsGroupsSummary? groups,
            ComplianceOperationsInventorySoftwareSummary? software,
            ComplianceOperationsInventoryServiceAccountsSummary?
                serviceAccounts)
    {
        var result =
            new List<
                ComplianceOperationsInventoryDistributionItem>();

        Add(
            result,
            users is null
                ? null
                : users.TotalUsers,
            ComplianceOperationsChangeCategories.Users,
            "Users");

        Add(
            result,
            devices is null
                ? null
                : devices.TotalDevices,
            ComplianceOperationsChangeCategories.Devices,
            "Devices");

        Add(
            result,
            groups is null
                ? null
                : groups.TotalGroups,
            ComplianceOperationsChangeCategories.Groups,
            "Groups");

        Add(
            result,
            privilegedUsers is null
                ? null
                : privilegedUsers.DistinctPrivilegedUsers,
            ComplianceOperationsChangeCategories.PrivilegedAccess,
            "Privileged Access");

        Add(
            result,
            serviceAccounts is null
                ? null
                : serviceAccounts.ConfirmedServiceAccounts,
            ComplianceOperationsChangeCategories.ServiceAccounts,
            "Service Accounts");

        Add(
            result,
            software is null
                ? null
                : software.TotalProducts,
            ComplianceOperationsChangeCategories.Software,
            "Software");

        return result;
    }

    private static void Add(
        ICollection<
            ComplianceOperationsInventoryDistributionItem> values,
        int? count,
        string categoryKey,
        string displayName)
    {
        if (!count.HasValue)
        {
            return;
        }

        values.Add(
            new(
                categoryKey,
                displayName,
                count.Value));
    }

    private static async Task<
        IReadOnlyList<
            ComplianceOperationsInventoryDailyChangeSummary>>
        ProjectDailyChangesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string[] authorizedSubjects,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        if (authorizedSubjects.Length == 0)
        {
            return [];
        }

        var startDate =
            evaluatedAtUtc
                .Date
                .AddDays(
                    -(TrendWindowDays - 1));

        var detected =
            await db
                .Set<ComplianceNormalizedChange>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.DetectedAtUtc >=
                            startDate &&
                        value.DetectedAtUtc <=
                            evaluatedAtUtc &&
                        authorizedSubjects.Contains(
                            value.CategoryKey))
                .Select(
                    value =>
                        value.DetectedAtUtc)
                .ToArrayAsync(
                    cancellationToken);

        var counts =
            detected
                .GroupBy(
                    value =>
                        value.Date)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.Count());

        var result =
            new List<
                ComplianceOperationsInventoryDailyChangeSummary>(
                    TrendWindowDays);

        for (
            var offset = 0;
            offset < TrendWindowDays;
            offset++)
        {
            var day =
                startDate.AddDays(
                    offset);

            result.Add(
                new(
                    DateTime.SpecifyKind(
                        day,
                        DateTimeKind.Utc),
                    counts.TryGetValue(
                        day,
                        out var count)
                        ? count
                        : 0));
        }

        return result;
    }

    private static async Task<
        IReadOnlyList<
            ComplianceOperationsInventoryTopSoftwareSummary>>
        ProjectTopSoftwareAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Software.View))
        {
            return [];
        }

        var products =
            await db
                .Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.DisplayName,
                            value.Publisher,
                            value.GovernanceStatus
                        })
                .ToArrayAsync(
                    cancellationToken);

        if (products.Length == 0)
        {
            return [];
        }

        var productIds =
            products
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var installations =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IsCurrent &&
                        productIds.Contains(
                            value.ComplianceSoftwareProductId))
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceSoftwareProductId,
                            value.ComplianceDeviceId
                        })
                .ToArrayAsync(
                    cancellationToken);

        var installationCounts =
            installations
                .GroupBy(
                    value =>
                        value.ComplianceSoftwareProductId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.Count());

        var canViewDevices =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Devices.View);

        var deviceCounts =
            installations
                .GroupBy(
                    value =>
                        value.ComplianceSoftwareProductId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group
                            .Select(
                                value =>
                                    value.ComplianceDeviceId)
                            .Distinct()
                            .Count());

        return products
            .Select(
                product =>
                    new
                        ComplianceOperationsInventoryTopSoftwareSummary(
                            product.Id,
                            product.DisplayName,
                            product.Publisher,
                            Count(
                                installationCounts,
                                product.Id),
                            canViewDevices
                                ? Count(
                                    deviceCounts,
                                    product.Id)
                                : null,
                            product.GovernanceStatus))
            .OrderByDescending(
                value =>
                    value.InstallationCount)
            .ThenBy(
                value =>
                    value.DisplayName,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(
                value =>
                    value.ProductId)
            .Take(
                5)
            .ToArray();
    }

    private static async Task<
        IReadOnlyList<
            ComplianceOperationsInventoryRecentActivitySummary>>
        ProjectRecentActivityAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string[] authorizedSubjects,
            CancellationToken cancellationToken)
    {
        if (authorizedSubjects.Length == 0)
        {
            return [];
        }

        return await db
            .Set<ComplianceChangeReview>()
            .AsNoTracking()
            .Where(
                value =>
                    value.TargetOrganizationId ==
                        targetOrganizationId &&
                    authorizedSubjects.Contains(
                        value.CategoryKey))
            .OrderByDescending(
                value =>
                    value.DetectedAtUtc)
            .ThenByDescending(
                value =>
                    value.CreatedAtUtc)
            .ThenByDescending(
                value =>
                    value.Id)
            .Take(
                8)
            .Select(
                value =>
                    new
                        ComplianceOperationsInventoryRecentActivitySummary(
                            value.Id,
                            value.FriendlyNumber,
                            value.CategoryKey,
                            value.ChangeType,
                            value.Title,
                            value.Status,
                            value.DetectedAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }

    private static string[]
        AuthorizedChangeSubjects(
            IReadOnlySet<string> permissions)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ChangeReviews.View))
        {
            return [];
        }

        return CanonicalSubjects
            .Where(
                subject =>
                    ComplianceOperationsPermissionCatalog
                        .CanAccessSubject(
                            permissions,
                            P.ChangeReviews.View,
                            subject))
            .ToArray();
    }

    private static int Count(
        IReadOnlyDictionary<Guid, int> values,
        Guid id) =>
        values.TryGetValue(
            id,
            out var count)
            ? count
            : 0;
}