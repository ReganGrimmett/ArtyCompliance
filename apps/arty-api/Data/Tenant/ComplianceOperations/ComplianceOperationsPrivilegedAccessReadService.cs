using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsPrivilegedAccessListQuery(
    string? Search = null,
    string? AssignmentStates = null,
    string? AssignmentPaths = null,
    bool PimOnly = false,
    bool PendingReviewOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null);

public sealed record ComplianceOperationsPrivilegedAccessSummary(
    int DistinctPrivilegedUsers,
    int DirectPrivilegedUsers,
    int GroupBasedPrivilegedUsers,
    int TotalAssignments,
    int ActiveAssignments,
    int EligibleAssignments,
    int DirectAssignments,
    int GroupBasedAssignments,
    int PimAssignments,
    int? PendingReviewAssignments);

public sealed record ComplianceOperationsPrivilegedAccessListItem(
    Guid AssignmentId,
    Guid ComplianceUserId,
    bool CanonicalUserAvailable,
    string? UserDisplayName,
    string? UserPrincipalName,
    string RoleStableKey,
    string RoleDisplayName,
    string AssignmentState,
    string AssignmentPath,
    bool GroupDetailsVisible,
    Guid? ComplianceGroupId,
    string? GroupDisplayName,
    string? ScopeType,
    string? ScopeObjectId,
    string? ScopeDisplayName,
    bool IsPimAssignment,
    DateTime? AssignmentDateUtc,
    DateTime? ExpirationUtc,
    DateTime LastObservedAtUtc,
    int? PendingReviewCount);

public sealed record ComplianceOperationsPrivilegedAccessListResponse(
    ComplianceOperationsPrivilegedAccessSummary Summary,
    IReadOnlyList<ComplianceOperationsPrivilegedAccessListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record ComplianceOperationsPrivilegedAssignmentOverview(
    Guid AssignmentId,
    string RoleStableKey,
    string RoleDisplayName,
    string AssignmentState,
    string AssignmentPath,
    string? ScopeType,
    string? ScopeObjectId,
    string? ScopeDisplayName,
    bool IsPimAssignment,
    DateTime? AssignmentDateUtc,
    DateTime? ExpirationUtc,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc,
    int Version);

public sealed record ComplianceOperationsPrivilegedUserDetail(
    Guid ComplianceUserId,
    bool CanonicalUserAvailable,
    string? DisplayName,
    string? UserPrincipalName);

public sealed record ComplianceOperationsPrivilegedGroupDetail(
    bool Visible,
    Guid? ComplianceGroupId,
    bool CanonicalGroupAvailable,
    string? DisplayName,
    bool? IsRoleAssignable,
    bool? IsSecurityEnabled);

public sealed record ComplianceOperationsPrivilegedChangeDetail(
    Guid Id,
    string FriendlyNumber,
    string ChangeType,
    string Title,
    string Status,
    DateTime? DueAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsPrivilegedScheduledReviewDetail(
    Guid ItemId,
    Guid ScheduledReviewId,
    string? FriendlyNumber,
    string? Title,
    string? ReviewStatus,
    DateTime? ScheduledForUtc,
    DateTime? DueAtUtc,
    string SubjectKind,
    string Disposition,
    string? DispositionReason,
    DateTime? DispositionAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsPrivilegedLinkedWorkReference(
    string Kind,
    Guid Id,
    string AssociationSource,
    Guid AssociationSourceId);

public sealed record ComplianceOperationsPrivilegedSourceDetail(
    Guid BindingId,
    string SourceKey,
    string SourceAuthorityKey,
    string SourceObjectId,
    string BindingState,
    string? MatchMethod,
    int? MatchConfidence,
    DateTime? LatestSourceModifiedAtUtc,
    DateTime LatestObservedAtUtc,
    int Version,
    Guid? LatestObservationId,
    string? SourceEventId,
    string? SourceVersion,
    Guid? ConnectionId,
    Guid? ConnectionVersionId,
    Guid? SyncRunId,
    DateTime? SourceModifiedAtUtc,
    DateTime? ObservedAtUtc,
    DateTime? IngestedAtUtc,
    bool? ObservationDeleted,
    string? NormalizedPayloadJson,
    string? TechnicalMetadataJson){
    public ComplianceOperationsSourceDetailPresentation?
        Presentation { get; init; }
}

public sealed record ComplianceOperationsPrivilegedAccessDetailResponse(
    ComplianceOperationsPrivilegedAssignmentOverview Overview,
    ComplianceOperationsPrivilegedUserDetail User,
    ComplianceOperationsPrivilegedGroupDetail Group,
    IReadOnlyList<ComplianceOperationsPrivilegedChangeDetail>? Changes,
    IReadOnlyList<ComplianceOperationsPrivilegedScheduledReviewDetail>? Reviews,
    IReadOnlyList<ComplianceOperationsPrivilegedLinkedWorkReference>
        LinkedWork,
    IReadOnlyList<ComplianceOperationsPrivilegedSourceDetail>?
        SourceDetails);

public sealed class ComplianceOperationsPrivilegedAccessReadService
{
    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "role",
                "state",
                "path",
                "scope",
                "expiration",
                "lastseen"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsPrivilegedAccessListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsPrivilegedAccessListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);
        ArgumentNullException.ThrowIfNull(query);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        RequireView(
            permissions);

        var normalized =
            Normalize(
                query);

        var canViewGroups =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.View);

        var canViewChanges =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories
                        .PrivilegedAccess);

        if (
            normalized.PendingReviewOnly &&
            !canViewChanges)
        {
            throw Error(
                403,
                "compliance.privileged_access.pending_review_filter_denied",
                "Filtering Privileged Access by pending Change Review requires authorized Privileged Access Change Review visibility.");
        }

        var baseQuery =
            db
                .Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IsCurrent);

        var summary =
            await ProjectSummaryAsync(
                db,
                baseQuery,
                targetOrganizationId,
                canViewChanges,
                cancellationToken);

        var filtered =
            baseQuery;

        if (normalized.Search is not null)
        {
            var search =
                normalized.Search;

            var matchingUsers =
                await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            !value.IsDeleted &&
                            (
                                value.DisplayName
                                    .ToLower()
                                    .Contains(search) ||
                                (
                                    value.UserPrincipalName != null &&
                                    value.UserPrincipalName
                                        .ToLower()
                                        .Contains(search)
                                )
                            ))
                    .Select(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            Guid[] matchingGroups =
                [];

            if (canViewGroups)
            {
                matchingGroups =
                    await db
                        .Set<ComplianceGroup>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                !value.IsDeleted &&
                                value.DisplayName
                                    .ToLower()
                                    .Contains(search))
                        .Select(
                            value =>
                                value.Id)
                        .ToArrayAsync(
                            cancellationToken);
            }

            filtered =
                filtered.Where(
                    value =>
                        value.RoleDisplayName
                            .ToLower()
                            .Contains(search) ||
                        value.RoleStableKey
                            .ToLower()
                            .Contains(search) ||
                        (
                            value.ScopeDisplayName != null &&
                            value.ScopeDisplayName
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.ScopeObjectId != null &&
                            value.ScopeObjectId
                                .ToLower()
                                .Contains(search)
                        ) ||
                        matchingUsers.Contains(
                            value.ComplianceUserId) ||
                        (
                            canViewGroups &&
                            value.ComplianceGroupId.HasValue &&
                            matchingGroups.Contains(
                                value.ComplianceGroupId.Value)
                        ));
        }

        if (normalized.AssignmentStates.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.AssignmentStates.Contains(
                            value.AssignmentState));
        }

        if (normalized.AssignmentPaths.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.AssignmentPaths.Contains(
                            value.AssignmentPath));
        }

        if (normalized.PimOnly)
        {
            filtered =
                filtered.Where(
                    value =>
                        value.IsPimAssignment);
        }

        if (normalized.PendingReviewOnly)
        {
            var pendingIds =
                db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories
                                    .PrivilegedAccess &&
                            value.SubjectObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending)
                    .Select(
                        value =>
                            value.SubjectObjectId);

            filtered =
                filtered.Where(
                    value =>
                        pendingIds.Contains(
                            value.Id));
        }

        var totalCount =
            await filtered.CountAsync(
                cancellationToken);

        var ordered =
            ApplySort(
                filtered,
                normalized.Sort,
                normalized.Direction);

        int skip;

        try
        {
            skip =
                checked(
                    (normalized.Page - 1) *
                    normalized.PageSize);
        }
        catch (OverflowException)
        {
            throw Error(
                400,
                "compliance.privileged_access.page_invalid",
                "Privileged Access page offset exceeds the supported range.");
        }

        var assignments =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        if (assignments.Length == 0)
        {
            return new(
                summary,
                [],
                normalized.Page,
                normalized.PageSize,
                totalCount,
                normalized.Sort,
                normalized.Direction);
        }

        var userIds =
            assignments
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .ToArray();

        var userMap =
            (
                await db
                    .Set<ComplianceUser>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            userIds.Contains(
                                value.Id) &&
                            !value.IsDeleted)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .ToDictionary(
                value =>
                    value.Id);

        var groupMap =
            new Dictionary<Guid, ComplianceGroup>();

        if (canViewGroups)
        {
            var groupIds =
                assignments
                    .Where(
                        value =>
                            value.ComplianceGroupId.HasValue)
                    .Select(
                        value =>
                            value.ComplianceGroupId!.Value)
                    .Distinct()
                    .ToArray();

            if (groupIds.Length > 0)
            {
                groupMap =
                    (
                        await db
                            .Set<ComplianceGroup>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    groupIds.Contains(
                                        value.Id) &&
                                    !value.IsDeleted)
                            .ToArrayAsync(
                                cancellationToken)
                    )
                    .ToDictionary(
                        value =>
                            value.Id);
            }
        }

        Dictionary<Guid, int>? pendingCounts =
            null;

        if (canViewChanges)
        {
            var assignmentIds =
                assignments
                    .Select(
                        value =>
                            value.Id)
                    .ToArray();

            pendingCounts =
                (
                    await db
                        .Set<ComplianceChangeReview>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.CategoryKey ==
                                    ComplianceOperationsChangeCategories
                                        .PrivilegedAccess &&
                                value.SubjectObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .PrivilegedAssignment &&
                                value.Status ==
                                    ComplianceOperationsChangeReviewStatuses
                                        .Pending &&
                                assignmentIds.Contains(
                                    value.SubjectObjectId))
                        .Select(
                            value =>
                                value.SubjectObjectId)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .GroupBy(
                    value =>
                        value)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.Count());
        }

        var items =
            assignments
                .Select(
                    assignment =>
                    {
                        userMap.TryGetValue(
                            assignment.ComplianceUserId,
                            out var user);

                        ComplianceGroup? group =
                            null;

                        if (
                            canViewGroups &&
                            assignment.ComplianceGroupId.HasValue)
                        {
                            groupMap.TryGetValue(
                                assignment.ComplianceGroupId.Value,
                                out group);
                        }

                        var pending =
                            canViewChanges &&
                            pendingCounts is not null &&
                            pendingCounts.TryGetValue(
                                assignment.Id,
                                out var count)
                                ? count
                                : 0;

                        return new
                            ComplianceOperationsPrivilegedAccessListItem(
                                assignment.Id,
                                assignment.ComplianceUserId,
                                user is not null,
                                user?.DisplayName,
                                user?.UserPrincipalName,
                                assignment.RoleStableKey,
                                assignment.RoleDisplayName,
                                assignment.AssignmentState,
                                assignment.AssignmentPath,
                                canViewGroups,
                                canViewGroups
                                    ? assignment.ComplianceGroupId
                                    : null,
                                group?.DisplayName,
                                assignment.ScopeType,
                                assignment.ScopeObjectId,
                                assignment.ScopeDisplayName,
                                assignment.IsPimAssignment,
                                assignment.AssignmentDateUtc,
                                assignment.ExpirationUtc,
                                assignment.LastObservedAtUtc,
                                canViewChanges
                                    ? pending
                                    : null);
                    })
                .ToArray();

        return new(
            summary,
            items,
            normalized.Page,
            normalized.PageSize,
            totalCount,
            normalized.Sort,
            normalized.Direction);
    }

    private static async Task<
        ComplianceOperationsPrivilegedAccessSummary>
        ProjectSummaryAsync(
            TenantDbContext db,
            IQueryable<CompliancePrivilegedAssignment> query,
            Guid targetOrganizationId,
            bool canViewChanges,
            CancellationToken cancellationToken)
    {
        var distinctUsers =
            await query
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .CountAsync(
                    cancellationToken);

        var directUsers =
            await query
                .Where(
                    value =>
                        value.AssignmentPath ==
                            ComplianceOperationsPrivilegedAssignmentPaths
                                .Direct)
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .CountAsync(
                    cancellationToken);

        var groupBasedUsers =
            await query
                .Where(
                    value =>
                        value.AssignmentPath ==
                            ComplianceOperationsPrivilegedAssignmentPaths
                                .GroupBased)
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .CountAsync(
                    cancellationToken);

        var total =
            await query.CountAsync(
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

        var direct =
            await query.CountAsync(
                value =>
                    value.AssignmentPath ==
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .Direct,
                cancellationToken);

        var groupBased =
            await query.CountAsync(
                value =>
                    value.AssignmentPath ==
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .GroupBased,
                cancellationToken);

        var pim =
            await query.CountAsync(
                value =>
                    value.IsPimAssignment,
                cancellationToken);

        int? pending =
            null;

        if (canViewChanges)
        {
            var currentIds =
                await query
                    .Select(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            pending =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories
                                    .PrivilegedAccess &&
                            value.SubjectObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending &&
                            currentIds.Contains(
                                value.SubjectObjectId))
                    .Select(
                        value =>
                            value.SubjectObjectId)
                    .Distinct()
                    .CountAsync(
                        cancellationToken);
        }

        return new(
            distinctUsers,
            directUsers,
            groupBasedUsers,
            total,
            active,
            eligible,
            direct,
            groupBased,
            pim,
            pending);
    }

    private static IOrderedQueryable<
        CompliancePrivilegedAssignment>
        ApplySort(
            IQueryable<CompliancePrivilegedAssignment> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "state" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.AssignmentState)
                    .ThenByDescending(
                        value =>
                            value.RoleDisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "state" =>
                query
                    .OrderBy(
                        value =>
                            value.AssignmentState)
                    .ThenBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "path" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.AssignmentPath)
                    .ThenByDescending(
                        value =>
                            value.RoleDisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "path" =>
                query
                    .OrderBy(
                        value =>
                            value.AssignmentPath)
                    .ThenBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "scope" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.ScopeDisplayName)
                    .ThenByDescending(
                        value =>
                            value.RoleDisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "scope" =>
                query
                    .OrderBy(
                        value =>
                            value.ScopeDisplayName)
                    .ThenBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "expiration" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.ExpirationUtc)
                    .ThenByDescending(
                        value =>
                            value.RoleDisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "expiration" =>
                query
                    .OrderBy(
                        value =>
                            value.ExpirationUtc)
                    .ThenBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "lastseen" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.LastObservedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.RoleDisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "lastseen" =>
                query
                    .OrderBy(
                        value =>
                            value.LastObservedAtUtc)
                    .ThenBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "role" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.RoleDisplayName)
                    .ThenByDescending(
                        value =>
                            value.RoleStableKey)
                    .ThenByDescending(
                        value =>
                            value.Id),

            _ =>
                query
                    .OrderBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.RoleStableKey)
                    .ThenBy(
                        value =>
                            value.Id)
        };
    }

    private static NormalizedQuery Normalize(
        ComplianceOperationsPrivilegedAccessListQuery query)
    {
        if (query.Page < 1)
        {
            throw Error(
                400,
                "compliance.privileged_access.page_invalid",
                "Privileged Access page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Error(
                400,
                "compliance.privileged_access.page_size_invalid",
                "Privileged Access pageSize must be between 1 and 200.");
        }

        var states =
            CanonicalValues(
                query.AssignmentStates,
                new[]
                {
                    ComplianceOperationsPrivilegedAssignmentStates.Active,
                    ComplianceOperationsPrivilegedAssignmentStates.Eligible
                },
                "assignmentStates");

        var paths =
            CanonicalValues(
                query.AssignmentPaths,
                new[]
                {
                    ComplianceOperationsPrivilegedAssignmentPaths.Direct,
                    ComplianceOperationsPrivilegedAssignmentPaths.GroupBased
                },
                "assignmentPaths");

        var sort =
            Optional(
                query.Sort,
                50)?
                .ToLowerInvariant() ??
            "role";

        if (!SortFields.Contains(sort))
        {
            throw Error(
                400,
                "compliance.privileged_access.sort_invalid",
                "Privileged Access sort field is invalid.");
        }

        var direction =
            Optional(
                query.Direction,
                10)?
                .ToLowerInvariant() ??
            "asc";

        if (
            direction is not
                "asc" and not
                "desc")
        {
            throw Error(
                400,
                "compliance.privileged_access.direction_invalid",
                "Privileged Access sort direction must be asc or desc.");
        }

        return new(
            Optional(
                query.Search,
                200)?
                .ToLowerInvariant(),
            states,
            paths,
            query.PimOnly,
            query.PendingReviewOnly,
            query.Page,
            query.PageSize,
            sort,
            direction);
    }

    private static string[] CanonicalValues(
        string? value,
        IReadOnlyList<string> allowed,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var requested =
            value
                .Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        var result =
            new List<string>();

        foreach (var item in requested)
        {
            var canonical =
                allowed
                    .FirstOrDefault(
                        candidate =>
                            string.Equals(
                                candidate,
                                item,
                                StringComparison.OrdinalIgnoreCase));

            if (canonical is null)
            {
                throw Error(
                    400,
                    "compliance.privileged_access.filter_invalid",
                    $"Unsupported Privileged Access {fieldName} value '{item}'.");
            }

            result.Add(
                canonical);
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string? Optional(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw Error(
                400,
                "compliance.privileged_access.value_too_long",
                "A Privileged Access query value exceeds the supported length.");
        }

        return normalized;
    }

    internal static void RequireView(
        IReadOnlySet<string> permissions)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.PrivilegedAccess.View))
        {
            throw Error(
                403,
                "compliance.privileged_access.permission_denied",
                "Privileged Access view permission is required.");
        }
    }

    internal static ComplianceOperationsGroupsPrivilegedReadException
        Error(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);

    private sealed record NormalizedQuery(
        string? Search,
        string[] AssignmentStates,
        string[] AssignmentPaths,
        bool PimOnly,
        bool PendingReviewOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}

public sealed class ComplianceOperationsPrivilegedAccessDetailReadService
{
    public async Task<
        ComplianceOperationsPrivilegedAccessDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid assignmentId,
            IEnumerable<string> effectivePermissions,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }

        if (assignmentId == Guid.Empty)
        {
            throw ComplianceOperationsPrivilegedAccessReadService.Error(
                400,
                "compliance.privileged_access.assignment_id_invalid",
                "A valid Privileged Access assignment identifier is required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        ComplianceOperationsPrivilegedAccessReadService
            .RequireView(
                permissions);

        var assignment =
            await db
                .Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            assignmentId &&
                        value.IsCurrent,
                    cancellationToken);

        if (assignment is null)
        {
            throw ComplianceOperationsPrivilegedAccessReadService.Error(
                404,
                "compliance.privileged_access.not_found",
                "The requested Privileged Access assignment was not found.");
        }

        var user =
            await db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            assignment.ComplianceUserId &&
                        !value.IsDeleted,
                    cancellationToken);

        var canViewGroups =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.View);

        ComplianceGroup? group =
            null;

        if (
            canViewGroups &&
            assignment.ComplianceGroupId.HasValue)
        {
            group =
                await db
                    .Set<ComplianceGroup>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.Id ==
                                assignment.ComplianceGroupId.Value &&
                            !value.IsDeleted,
                        cancellationToken);
        }

        var canViewSourceDetails =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.PrivilegedAccess.ViewSourceDetails);

        var canViewSourceHealth =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Sources.ViewHealth);

        var canViewTechnical =
            canViewSourceDetails &&
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Sources.ViewTechnical);
        var canViewChanges =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories
                        .PrivilegedAccess);

        var canViewReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories
                        .PrivilegedAccess);

        ComplianceChangeReview[] changeRows =
            [];

        IReadOnlyList<ComplianceOperationsPrivilegedChangeDetail>?
            changes =
                null;

        if (canViewChanges)
        {
            changeRows =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories
                                    .PrivilegedAccess &&
                            value.SubjectObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment &&
                            value.SubjectObjectId ==
                                assignmentId)
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            changes =
                changeRows
                    .Select(
                        value =>
                            new ComplianceOperationsPrivilegedChangeDetail(
                                value.Id,
                                value.FriendlyNumber,
                                value.ChangeType,
                                value.Title,
                                value.Status,
                                value.DueAtUtc,
                                value.LinkedWorkKind,
                                value.LinkedWorkId,
                                value.CreatedAtUtc,
                                value.UpdatedAtUtc))
                    .ToArray();
        }

        ComplianceScheduledReviewItem[] reviewItems =
            [];

        IReadOnlyList<
            ComplianceOperationsPrivilegedScheduledReviewDetail>?
            reviews =
                null;

        if (canViewReviews)
        {
            reviewItems =
                await db
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ScopeKey ==
                                ComplianceScheduledReviewScopeKeys
                                    .PrivilegedAccess &&
                            value.SubjectObjectId ==
                                assignmentId)
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            var reviewIds =
                reviewItems
                    .Select(
                        value =>
                            value.ScheduledReviewId)
                    .Distinct()
                    .ToArray();

            var reviewMap =
                reviewIds.Length == 0
                    ? new Dictionary<Guid, ComplianceScheduledReview>()
                    : (
                        await db
                            .Set<ComplianceScheduledReview>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    reviewIds.Contains(
                                        value.Id))
                            .ToArrayAsync(
                                cancellationToken)
                    )
                    .ToDictionary(
                        value =>
                            value.Id);

            reviews =
                reviewItems
                    .Select(
                        item =>
                        {
                            reviewMap.TryGetValue(
                                item.ScheduledReviewId,
                                out var review);

                            return new
                                ComplianceOperationsPrivilegedScheduledReviewDetail(
                                    item.Id,
                                    item.ScheduledReviewId,
                                    review?.FriendlyNumber,
                                    review?.Title,
                                    review?.Status,
                                    review?.ScheduledForUtc,
                                    review?.DueAtUtc,
                                    item.SubjectKind,
                                    item.Disposition,
                                    item.DispositionReason,
                                    item.DispositionAtUtc,
                                    item.LinkedWorkKind,
                                    item.LinkedWorkId,
                                    item.UpdatedAtUtc);
                        })
                    .ToArray();
        }

        var linkedWork =
            changeRows
                .Where(
                    value =>
                        value.LinkedWorkKind is not null &&
                        value.LinkedWorkId.HasValue &&
                        CanViewLinkedWork(
                            permissions,
                            value.LinkedWorkKind))
                .Select(
                    value =>
                        new
                            ComplianceOperationsPrivilegedLinkedWorkReference(
                                value.LinkedWorkKind!,
                                value.LinkedWorkId!.Value,
                                "ChangeReview",
                                value.Id))
                .Concat(
                    reviewItems
                        .Where(
                            value =>
                                value.LinkedWorkKind is not null &&
                                value.LinkedWorkId.HasValue &&
                                CanViewLinkedWork(
                                    permissions,
                                    value.LinkedWorkKind))
                        .Select(
                            value =>
                                new
                                    ComplianceOperationsPrivilegedLinkedWorkReference(
                                        value.LinkedWorkKind!,
                                        value.LinkedWorkId!.Value,
                                        "ScheduledReview",
                                        value.Id)))
                .DistinctBy(
                    value =>
                        new
                        {
                            value.Kind,
                            value.Id,
                            value.AssociationSource,
                            value.AssociationSourceId
                        })
                .OrderBy(
                    value =>
                        value.Kind,
                    StringComparer.Ordinal)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArray();

        IReadOnlyList<ComplianceOperationsPrivilegedSourceDetail>?
            sourceDetails =
                null;

        if (canViewSourceDetails)
        {
            sourceDetails =
                await ProjectSourceDetailsAsync(
                    db,
                    targetOrganizationId,
                    assignmentId,
                    cancellationToken);
        }

        // STEP240OBR32EB_PRIVILEGED_SOURCE_PRESENTATION
        if (sourceDetails is not null)
        {
            var sourceHealth =
                await ComplianceOperationsSourceDetailProjection
                    .LoadHealthAsync(
                        db,
                        targetOrganizationId,
                        sourceDetails.Select(
                            value =>
                                new ComplianceOperationsSourceAuthority(
                                    value.SourceKey,
                                    value.SourceAuthorityKey)),
                        canViewSourceHealth,
                        cancellationToken);

            sourceDetails =
                sourceDetails
                    .Select(
                        value =>
                            value with
                            {
                                Presentation =
                                    ComplianceOperationsSourceDetailProjection
                                        .Create(
                                            value.SourceKey,
                                            value.SourceAuthorityKey,
                                            assignment.RoleDisplayName,
                                            ComplianceOperationsSourceObjectKinds
                                                .PrivilegedAssignment,
                                            value.BindingState,
                                            value.LatestObservedAtUtc,
                                            canViewSourceHealth,
                                            sourceHealth),

                                NormalizedPayloadJson =
                                    ComplianceOperationsSourceDetailProjection
                                        .RestrictedTechnical(
                                            canViewTechnical,
                                            value.NormalizedPayloadJson),

                                TechnicalMetadataJson =
                                    ComplianceOperationsSourceDetailProjection
                                        .RestrictedTechnical(
                                            canViewTechnical,
                                            value.TechnicalMetadataJson)
                            })
                    .ToArray();
        }
        return new(
            new(
                assignment.Id,
                assignment.RoleStableKey,
                assignment.RoleDisplayName,
                assignment.AssignmentState,
                assignment.AssignmentPath,
                assignment.ScopeType,
                assignment.ScopeObjectId,
                assignment.ScopeDisplayName,
                assignment.IsPimAssignment,
                assignment.AssignmentDateUtc,
                assignment.ExpirationUtc,
                assignment.FirstObservedAtUtc,
                assignment.LastObservedAtUtc,
                assignment.Version),
            new(
                assignment.ComplianceUserId,
                user is not null,
                user?.DisplayName,
                user?.UserPrincipalName),
            new(
                canViewGroups,
                canViewGroups
                    ? assignment.ComplianceGroupId
                    : null,
                group is not null,
                group?.DisplayName,
                canViewGroups
                    ? group?.IsRoleAssignable
                    : null,
                canViewGroups
                    ? group?.IsSecurityEnabled
                    : null),
            changes,
            reviews,
            linkedWork,
            sourceDetails);
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsPrivilegedSourceDetail>>
        ProjectSourceDetailsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid assignmentId,
            CancellationToken cancellationToken)
    {
        var bindings =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ObjectKind ==
                            ComplianceOperationsSourceObjectKinds
                                .PrivilegedAssignment &&
                        value.CanonicalObjectId ==
                            assignmentId)
                .OrderBy(
                    value =>
                        value.SourceKey)
                .ThenBy(
                    value =>
                        value.SourceAuthorityKey)
                .ThenBy(
                    value =>
                        value.SourceObjectId)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var bindingIds =
            bindings
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var observations =
            bindingIds.Length == 0
                ? Array.Empty<ComplianceSourceObservation>()
                : await db
                    .Set<ComplianceSourceObservation>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .PrivilegedAssignment &&
                            bindingIds.Contains(
                                value.SourceBindingId))
                    .ToArrayAsync(
                        cancellationToken);

        var latest =
            observations
                .GroupBy(
                    value =>
                        value.SourceBindingId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group
                            .OrderByDescending(
                                value =>
                                    value.IngestedAtUtc)
                            .ThenByDescending(
                                value =>
                                    value.ObservedAtUtc)
                            .ThenByDescending(
                                value =>
                                    value.Id)
                            .First());

        return bindings
            .Select(
                binding =>
                {
                    latest.TryGetValue(
                        binding.Id,
                        out var observation);

                    return new
                        ComplianceOperationsPrivilegedSourceDetail(
                            binding.Id,
                            binding.SourceKey,
                            binding.SourceAuthorityKey,
                            binding.SourceObjectId,
                            binding.BindingState,
                            binding.MatchMethod,
                            binding.MatchConfidence,
                            binding.LatestSourceModifiedAtUtc,
                            binding.LatestObservedAtUtc,
                            binding.Version,
                            observation?.Id,
                            observation?.SourceEventId,
                            observation?.SourceVersion,
                            observation?.ConnectionId,
                            observation?.ConnectionVersionId,
                            observation?.SyncRunId,
                            observation?.SourceModifiedAtUtc,
                            observation?.ObservedAtUtc,
                            observation?.IngestedAtUtc,
                            observation?.IsDeleted,
                            observation?.NormalizedPayloadJson,
                            observation?.TechnicalMetadataJson);
                })
            .ToArray();
    }

    private static bool CanViewLinkedWork(
        IReadOnlySet<string> permissions,
        string kind)
    {
        var required =
            kind switch
            {
                ComplianceOperationsLinkedWorkKinds.Task =>
                    ArtyPermissions.Work.View,

                ComplianceOperationsLinkedWorkKinds.Finding =>
                    ArtyPermissions.Finding.View,

                ComplianceOperationsLinkedWorkKinds.Poam =>
                    ArtyPermissions.Poam.View,

                _ =>
                    null
            };

        return
            required is not null &&
            permissions.Contains(
                required);
    }
}