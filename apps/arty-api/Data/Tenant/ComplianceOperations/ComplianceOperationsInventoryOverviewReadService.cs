using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ComplianceOperationsInventoryOperatingSystemSummary(
        string OperatingSystem,
        int DeviceCount);

public sealed record
    ComplianceOperationsInventoryUsersSummary(
        int TotalUsers,
        int GuestUsers,
        int? PendingChangeReviews);

public sealed record
    ComplianceOperationsInventoryPrivilegedSummary(
        int DistinctPrivilegedUsers,
        int ActiveAssignments,
        int EligibleAssignments,
        int GroupBasedAssignments,
        int? PendingChangeReviews);

public sealed record
    ComplianceOperationsInventoryDevicesSummary(
        int TotalDevices,
        IReadOnlyList<
            ComplianceOperationsInventoryOperatingSystemSummary>
            OperatingSystems,
        int? PendingChangeReviews);

public sealed record
    ComplianceOperationsInventorySoftwareSummary(
        int TotalProducts,
        int ReviewRequiredProducts,
        int UnauthorizedProducts,
        int? PendingChangeReviews);

public sealed record
    ComplianceOperationsInventoryServiceAccountsSummary(
        int ConfirmedServiceAccounts,
        int CandidateServiceAccounts,
        int ExcludedUsers,
        int? PendingChangeReviews);

public sealed record
    ComplianceOperationsInventoryChangeReviewCategorySummary(
        string CategoryKey,
        int PendingCount);

public sealed record
    ComplianceOperationsInventoryChangeReviewSummary(
        int PendingCount,
        DateTime? OldestPendingAtUtc,
        IReadOnlyList<
            ComplianceOperationsInventoryChangeReviewCategorySummary>
            Categories);

public sealed record
    ComplianceOperationsInventoryScheduledReviewSummary(
        int PendingCount,
        int InProgressCount,
        int OverdueCount,
        int UpcomingCount,
        int CompletedCount);

public sealed record
    ComplianceOperationsInventorySourceHealthSummary(
        string Status,
        int SourceCount);

public sealed record
    ComplianceOperationsInventoryOverviewProjection(
        DateTime EvaluatedAtUtc,
        DateTime? CurrentAsOfUtc,
        ComplianceOperationsInventoryUsersSummary? Users,
        ComplianceOperationsInventoryPrivilegedSummary? PrivilegedUsers,
        ComplianceOperationsInventoryDevicesSummary? Devices,
        ComplianceOperationsGroupsSummary? Groups,
        ComplianceOperationsInventorySoftwareSummary? Software,
        ComplianceOperationsInventoryServiceAccountsSummary? ServiceAccounts,
        ComplianceOperationsInventoryDashboardAnalytics Dashboard,
        ComplianceOperationsInventoryChangeReviewSummary? ChangeReviews,
        ComplianceOperationsInventoryScheduledReviewSummary? ScheduledReviews,
        IReadOnlyList<
            ComplianceOperationsInventorySourceHealthSummary>?
            SourceHealth);

public sealed class
    ComplianceOperationsInventoryOverviewReadService
{
    private static readonly string[] CanonicalSubjects =
    [
        ComplianceOperationsChangeCategories.Users,
        ComplianceOperationsChangeCategories.Devices,
        ComplianceOperationsChangeCategories.Groups,
        ComplianceOperationsChangeCategories.PrivilegedAccess,
        ComplianceOperationsChangeCategories.ServiceAccounts,
        ComplianceOperationsChangeCategories.Software
    ];

    public async Task<
        ComplianceOperationsInventoryOverviewProjection>
        ProjectAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (evaluatedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Inventory overview evaluation time must be UTC.",
                nameof(evaluatedAtUtc));
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Inventory.ViewOverview))
        {
            throw new UnauthorizedAccessException(
                "Inventory overview permission is required.");
        }

        var users =
            CanView(
                permissions,
                P.Users.View)
                ? await ProjectUsersAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    cancellationToken)
                : null;

        var privilegedUsers =
            CanView(
                permissions,
                P.PrivilegedAccess.View)
                ? await ProjectPrivilegedAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    cancellationToken)
                : null;

        var devices =
            CanView(
                permissions,
                P.Devices.View)
                ? await ProjectDevicesAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    cancellationToken)
                : null;

        var groups =
            CanView(
                permissions,
                P.Groups.View)
                ? (
                    await new ComplianceOperationsGroupsReadService()
                        .ListAsync(
                            db,
                            targetOrganizationId,
                            permissions,
                            new ComplianceOperationsGroupsListQuery(
                                Page:
                                    1,
                                PageSize:
                                    1),
                            cancellationToken)
                ).Summary
                : null;

        var software =
            CanView(
                permissions,
                P.Software.View)
                ? await ProjectSoftwareAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    cancellationToken)
                : null;

        var serviceAccounts =
            CanView(
                permissions,
                P.ServiceAccounts.View)
                ? await ProjectServiceAccountsAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    cancellationToken)
                : null;

        var dashboard =
            await ComplianceOperationsInventoryDashboardReadService
                .ProjectAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    evaluatedAtUtc,
                    users,
                    privilegedUsers,
                    devices,
                    groups,
                    software,
                    serviceAccounts,
                    cancellationToken);

        var changeReviews =
            CanView(
                permissions,
                P.ChangeReviews.View)
                ? await ProjectChangeReviewsAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    cancellationToken)
                : null;

        var scheduledReviews =
            CanView(
                permissions,
                P.ScheduledReviews.View)
                ? await ProjectScheduledReviewsAsync(
                    db,
                    targetOrganizationId,
                    permissions,
                    evaluatedAtUtc,
                    cancellationToken)
                : null;

        DateTime? currentAsOfUtc =
            null;

        IReadOnlyList<
            ComplianceOperationsInventorySourceHealthSummary>?
            sourceHealth =
                null;

        if (
            CanView(
                permissions,
                P.Sources.ViewHealth))
        {
            var activeSourceKeys =
                ComplianceOperationsSourceKeys.All.ToArray();

            var sourceRows =
                await db
                    .Set<ComplianceSourceHealth>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            activeSourceKeys.Contains(value.SourceKey))
                    .Select(
                        value =>
                            new
                            {
                                value.Status,
                                value.LastSuccessfulSyncAtUtc
                            })
                    .ToArrayAsync(
                        cancellationToken);

            var successfulTimes =
                sourceRows
                    .Where(
                        value =>
                            value.LastSuccessfulSyncAtUtc
                                .HasValue)
                    .Select(
                        value =>
                            value.LastSuccessfulSyncAtUtc!
                                .Value)
                    .ToArray();

            /*
             * Current As Of is deliberately conservative: use the
             * oldest successful synchronization represented by the
             * currently visible source-health projection.
             */
            currentAsOfUtc =
                successfulTimes.Length == 0
                    ? null
                    : successfulTimes.Min();

            sourceHealth =
                sourceRows
                    .GroupBy(
                        value =>
                            value.Status,
                        StringComparer.Ordinal)
                    .OrderBy(
                        group =>
                            group.Key,
                        StringComparer.Ordinal)
                    .Select(
                        group =>
                            new
                                ComplianceOperationsInventorySourceHealthSummary(
                                    group.Key,
                                    group.Count()))
                    .ToArray();
        }

        return new(
            evaluatedAtUtc,
            currentAsOfUtc,
            users,
            privilegedUsers,
            devices,
            groups,
            software,
            serviceAccounts,
            dashboard,
            changeReviews,
            scheduledReviews,
            sourceHealth);
    }

    private static async Task<
        ComplianceOperationsInventoryUsersSummary>
        ProjectUsersAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var total =
            await query.CountAsync(
                cancellationToken);

        var guests =
            await query.CountAsync(
                value =>
                    value.UserType ==
                        "Guest",
                cancellationToken);

        return new(
            total,
            guests,
            await PendingChangeReviewsAsync(
                db,
                targetOrganizationId,
                permissions,
                ComplianceOperationsChangeCategories.Users,
                cancellationToken));
    }

    private static async Task<
        ComplianceOperationsInventoryPrivilegedSummary>
        ProjectPrivilegedAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IsCurrent);

        var distinctUsers =
            await query
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .CountAsync(
                    cancellationToken);

        var active =
            await query.CountAsync(
                value =>
                    value.AssignmentState ==
                        ComplianceOperationsPrivilegedAssignmentStates
                            .Active,
                cancellationToken);

        var eligible =
            await query.CountAsync(
                value =>
                    value.AssignmentState ==
                        ComplianceOperationsPrivilegedAssignmentStates
                            .Eligible,
                cancellationToken);

        var groupBased =
            await query.CountAsync(
                value =>
                    value.AssignmentPath ==
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .GroupBased,
                cancellationToken);

        return new(
            distinctUsers,
            active,
            eligible,
            groupBased,
            await PendingChangeReviewsAsync(
                db,
                targetOrganizationId,
                permissions,
                ComplianceOperationsChangeCategories
                    .PrivilegedAccess,
                cancellationToken));
    }

    private static async Task<
        ComplianceOperationsInventoryDevicesSummary>
        ProjectDevicesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var total =
            await query.CountAsync(
                cancellationToken);

        var operatingSystems =
            await query
                .Select(
                    value =>
                        value.OperatingSystem)
                .ToArrayAsync(
                    cancellationToken);

        var osSummary =
            operatingSystems
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value!.Trim())
                .GroupBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .Select(
                    group =>
                        new
                            ComplianceOperationsInventoryOperatingSystemSummary(
                                group.First(),
                                group.Count()))
                .OrderByDescending(
                    value =>
                        value.DeviceCount)
                .ThenBy(
                    value =>
                        value.OperatingSystem,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        return new(
            total,
            osSummary,
            await PendingChangeReviewsAsync(
                db,
                targetOrganizationId,
                permissions,
                ComplianceOperationsChangeCategories.Devices,
                cancellationToken));
    }

    private static async Task<
        ComplianceOperationsInventorySoftwareSummary>
        ProjectSoftwareAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var total =
            await query.CountAsync(
                cancellationToken);

        var reviewRequired =
            await query.CountAsync(
                value =>
                    value.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,
                cancellationToken);

        var unauthorized =
            await query.CountAsync(
                value =>
                    value.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Unauthorized,
                cancellationToken);

        return new(
            total,
            reviewRequired,
            unauthorized,
            await PendingChangeReviewsAsync(
                db,
                targetOrganizationId,
                permissions,
                ComplianceOperationsChangeCategories.Software,
                cancellationToken));
    }

    private static async Task<
        ComplianceOperationsInventoryServiceAccountsSummary>
        ProjectServiceAccountsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<ComplianceServiceAccountProfile>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId);

        var confirmed =
            await query.CountAsync(
                value =>
                    value.IsActive &&
                    value.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Confirmed,
                cancellationToken);

        var candidates =
            await query.CountAsync(
                value =>
                    value.IsActive &&
                    (
                        value.DetectionStatus ==
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .Possible ||
                        value.DetectionStatus ==
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .Likely
                    ),
                cancellationToken);

        var excluded =
            await query.CountAsync(
                value =>
                    value.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .NotServiceAccount,
                cancellationToken);

        return new(
            confirmed,
            candidates,
            excluded,
            await PendingChangeReviewsAsync(
                db,
                targetOrganizationId,
                permissions,
                ComplianceOperationsChangeCategories
                    .ServiceAccounts,
                cancellationToken));
    }

    private static async Task<
        ComplianceOperationsInventoryChangeReviewSummary>
        ProjectChangeReviewsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            CancellationToken cancellationToken)
    {
        var authorizedSubjects =
            AuthorizedSubjects(
                permissions,
                P.ChangeReviews.View);

        if (authorizedSubjects.Length == 0)
        {
            return new(
                0,
                null,
                []);
        }

        var pending =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses
                                .Pending &&
                        authorizedSubjects.Contains(
                            value.CategoryKey))
                .Select(
                    value =>
                        new
                        {
                            value.CategoryKey,
                            value.DetectedAtUtc
                        })
                .ToArrayAsync(
                    cancellationToken);

        var categories =
            pending
                .GroupBy(
                    value =>
                        value.CategoryKey,
                    StringComparer.Ordinal)
                .OrderBy(
                    group =>
                        group.Key,
                    StringComparer.Ordinal)
                .Select(
                    group =>
                        new
                            ComplianceOperationsInventoryChangeReviewCategorySummary(
                                group.Key,
                                group.Count()))
                .ToArray();

        return new(
            pending.Length,
            pending.Length == 0
                ? null
                : pending.Min(
                    value =>
                        value.DetectedAtUtc),
            categories);
    }

    private static async Task<
        ComplianceOperationsInventoryScheduledReviewSummary>
        ProjectScheduledReviewsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken)
    {
        var authorizedSubjects =
            AuthorizedSubjects(
                permissions,
                P.ScheduledReviews.View);

        if (authorizedSubjects.Length == 0)
        {
            return new(
                0,
                0,
                0,
                0,
                0);
        }

        var reviews =
            await db
                .Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorizedSubjects.Contains(
                            value.ResponsibilityArea))
                .Select(
                    value =>
                        new
                        {
                            value.Status,
                            value.DueAtUtc
                        })
                .ToArrayAsync(
                    cancellationToken);

        var nonTerminal =
            reviews
                .Where(
                    value =>
                        !ComplianceOperationsScheduledReviewStatuses
                            .IsTerminal(
                                value.Status))
                .ToArray();

        return new(
            reviews.Count(
                value =>
                    value.Status ==
                        ComplianceOperationsScheduledReviewStatuses
                            .Pending),

            reviews.Count(
                value =>
                    value.Status ==
                        ComplianceOperationsScheduledReviewStatuses
                            .InProgress),

            nonTerminal.Count(
                value =>
                    value.DueAtUtc <
                        evaluatedAtUtc),

            nonTerminal.Count(
                value =>
                    value.DueAtUtc >=
                        evaluatedAtUtc),

            reviews.Count(
                value =>
                    value.Status ==
                        ComplianceOperationsScheduledReviewStatuses
                            .Completed));
    }

    private static async Task<int?>
        PendingChangeReviewsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<string> permissions,
            string subject,
            CancellationToken cancellationToken)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    subject))
        {
            return null;
        }

        return await db
            .Set<ComplianceChangeReview>()
            .AsNoTracking()
            .CountAsync(
                value =>
                    value.TargetOrganizationId ==
                        targetOrganizationId &&
                    value.Status ==
                        ComplianceOperationsChangeReviewStatuses
                            .Pending &&
                    value.CategoryKey ==
                        subject,
                cancellationToken);
    }

    private static string[] AuthorizedSubjects(
        IReadOnlySet<string> permissions,
        string permission) =>
        CanonicalSubjects
            .Where(
                subject =>
                    ComplianceOperationsPermissionCatalog
                        .CanAccessSubject(
                            permissions,
                            permission,
                            subject))
            .ToArray();

    private static bool CanView(
        IReadOnlySet<string> permissions,
        string permission) =>
        ComplianceOperationsPermissionCatalog
            .IsGranted(
                permissions,
                permission);
}