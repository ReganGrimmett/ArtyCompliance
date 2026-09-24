using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsGroupsListQuery(
    string? Search = null,
    string? GroupTypes = null,
    string? MembershipTypes = null,
    bool RoleAssignableOnly = false,
    bool SecurityEnabledOnly = false,
    bool PrivilegedOnly = false,
    bool PendingReviewOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null);

public sealed record ComplianceOperationsGroupsSummary(
    int TotalGroups,
    int SecurityEnabledGroups,
    int DynamicGroups,
    int RoleAssignableGroups,
    int? PrivilegedGroups,
    int? PendingReviewGroups);

public sealed record ComplianceOperationsGroupListItem(
    Guid Id,
    string DisplayName,
    string GroupType,
    string MembershipType,
    string? Email,
    bool IsRoleAssignable,
    bool IsSecurityEnabled,
    int? UserMemberCount,
    int NestedGroupMemberCount,
    int? OwnerCount,
    int? PrivilegedAssignmentCount,
    int? PendingReviewCount,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsGroupsListResponse(
    ComplianceOperationsGroupsSummary Summary,
    IReadOnlyList<ComplianceOperationsGroupListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record ComplianceOperationsGroupDetailOverview(
    Guid Id,
    string DisplayName,
    string GroupType,
    string MembershipType,
    string? Email,
    bool IsRoleAssignable,
    bool IsSecurityEnabled,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc,
    int Version);

public sealed record ComplianceOperationsGroupMemberDetail(
    Guid MembershipId,
    string MemberKind,
    Guid MemberCanonicalId,
    bool CanonicalTargetAvailable,
    string? DisplayName,
    string? UserPrincipalName,
    string MembershipType,
    DateTime? AddedAtSourceUtc,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsGroupOwnerDetail(
    Guid OwnerRelationshipId,
    Guid ComplianceUserId,
    bool CanonicalUserAvailable,
    string? DisplayName,
    string? UserPrincipalName,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsGroupPrivilegedAssignmentDetail(
    Guid AssignmentId,
    Guid ComplianceUserId,
    bool CanonicalUserAvailable,
    string? UserDisplayName,
    string? UserPrincipalName,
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
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsGroupChangeDetail(
    Guid Id,
    string FriendlyNumber,
    string ChangeType,
    string SubjectObjectKind,
    Guid SubjectObjectId,
    string Title,
    string Status,
    DateTime? DueAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsGroupScheduledReviewDetail(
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

public sealed record ComplianceOperationsGroupLinkedWorkReference(
    string Kind,
    Guid Id,
    string AssociationSource,
    Guid AssociationSourceId);

public sealed record ComplianceOperationsGroupSourceDetail(
    Guid BindingId,
    string ObjectKind,
    Guid? CanonicalObjectId,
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

public sealed record ComplianceOperationsGroupDetailResponse(
    ComplianceOperationsGroupDetailOverview Overview,
    bool UserMembersVisible,
    IReadOnlyList<ComplianceOperationsGroupMemberDetail>? UserMembers,
    IReadOnlyList<ComplianceOperationsGroupMemberDetail> NestedGroupMembers,
    bool OwnersVisible,
    IReadOnlyList<ComplianceOperationsGroupOwnerDetail>? Owners,
    IReadOnlyList<ComplianceOperationsGroupPrivilegedAssignmentDetail>?
        PrivilegedAssignments,
    IReadOnlyList<ComplianceOperationsGroupChangeDetail>? Changes,
    IReadOnlyList<ComplianceOperationsGroupScheduledReviewDetail>? Reviews,
    IReadOnlyList<ComplianceOperationsGroupLinkedWorkReference> LinkedWork,
    IReadOnlyList<ComplianceOperationsGroupSourceDetail>? SourceDetails);

public sealed class ComplianceOperationsGroupsPrivilegedReadException
    : Exception
{
    public ComplianceOperationsGroupsPrivilegedReadException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

internal readonly record struct ComplianceOperationsGroupSubjectKey(
    string Kind,
    Guid Id);

internal static class ComplianceOperationsGroupReadLineage
{
    public static async Task<
        Dictionary<Guid, HashSet<ComplianceOperationsGroupSubjectKey>>>
        ResolveRelatedSubjectsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> groupIds,
            CancellationToken cancellationToken)
    {
        var ids =
            groupIds
                .Where(
                    value =>
                        value != Guid.Empty)
                .Distinct()
                .ToArray();

        var result =
            ids.ToDictionary(
                value =>
                    value,
                value =>
                    new HashSet<
                        ComplianceOperationsGroupSubjectKey>
                    {
                        new(
                            ComplianceOperationsSourceObjectKinds.Group,
                            value)
                    });

        if (ids.Length == 0)
        {
            return result;
        }

        var memberships =
            await db
                .Set<ComplianceGroupMembership>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        ids.Contains(
                            value.ComplianceGroupId))
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceGroupId,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in memberships)
        {
            result[value.ComplianceGroupId]
                .Add(
                    new(
                        ComplianceOperationsSourceObjectKinds
                            .GroupMembership,
                        value.Id));
        }

        var owners =
            await db
                .Set<ComplianceGroupOwner>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        ids.Contains(
                            value.ComplianceGroupId))
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceGroupId,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in owners)
        {
            result[value.ComplianceGroupId]
                .Add(
                    new(
                        ComplianceOperationsSourceObjectKinds
                            .GroupOwner,
                        value.Id));
        }

        var privileged =
            await db
                .Set<CompliancePrivilegedAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceGroupId.HasValue &&
                        ids.Contains(
                            value.ComplianceGroupId.Value))
                .Select(
                    value =>
                        new
                        {
                            GroupId =
                                value.ComplianceGroupId!.Value,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in privileged)
        {
            result[value.GroupId]
                .Add(
                    new(
                        ComplianceOperationsSourceObjectKinds
                            .PrivilegedAssignment,
                        value.Id));
        }

        var sharePoint =
            await db
                .Set<ComplianceSharePointAccessRelationship>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.PrincipalKind ==
                            ComplianceOperationsPrincipalKinds.Group &&
                        ids.Contains(
                            value.PrincipalCanonicalId))
                .Select(
                    value =>
                        new
                        {
                            GroupId =
                                value.PrincipalCanonicalId,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in sharePoint)
        {
            result[value.GroupId]
                .Add(
                    new(
                        ComplianceOperationsSourceObjectKinds
                            .SharePointAccess,
                        value.Id));
        }

        return result;
    }

    public static async Task<Dictionary<Guid, int>>
        ResolvePendingReviewCountsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> groupIds,
            CancellationToken cancellationToken)
    {
        var related =
            await ResolveRelatedSubjectsAsync(
                db,
                targetOrganizationId,
                groupIds,
                cancellationToken);

        if (related.Count == 0)
        {
            return new();
        }

        var reverse =
            new Dictionary<
                ComplianceOperationsGroupSubjectKey,
                Guid>();

        foreach (var group in related)
        {
            foreach (var subject in group.Value)
            {
                reverse[subject] =
                    group.Key;
            }
        }

        var subjectIds =
            reverse
                .Keys
                .Select(
                    value =>
                        value.Id)
                .Distinct()
                .ToArray();

        var candidates =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.CategoryKey ==
                            ComplianceOperationsChangeCategories.Groups &&
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Pending &&
                        subjectIds.Contains(
                            value.SubjectObjectId))
                .Select(
                    value =>
                        new
                        {
                            value.SubjectObjectKind,
                            value.SubjectObjectId
                        })
                .ToArrayAsync(
                    cancellationToken);

        var counts =
            new Dictionary<Guid, int>();

        foreach (var candidate in candidates)
        {
            var key =
                new ComplianceOperationsGroupSubjectKey(
                    candidate.SubjectObjectKind,
                    candidate.SubjectObjectId);

            if (
                !reverse.TryGetValue(
                    key,
                    out var groupId))
            {
                continue;
            }

            counts[groupId] =
                counts.TryGetValue(
                    groupId,
                    out var current)
                    ? current + 1
                    : 1;
        }

        return counts;
    }
}

public sealed class ComplianceOperationsGroupsReadService
{
    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "name",
                "type",
                "membership",
                "roleassignable",
                "security",
                "lastseen"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsGroupsListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsGroupsListQuery query,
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

        RequireGroupsView(
            permissions);

        var normalized =
            Normalize(
                query);

        var canViewUsers =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View);

        var canViewPrivileged =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.PrivilegedAccess.View);

        var canViewChanges =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories.Groups);

        if (
            normalized.PrivilegedOnly &&
            !canViewPrivileged)
        {
            throw Error(
                403,
                "compliance.groups.privileged_filter_denied",
                "Filtering Groups by privileged assignment requires Privileged Access view permission.");
        }

        if (
            normalized.PendingReviewOnly &&
            !canViewChanges)
        {
            throw Error(
                403,
                "compliance.groups.pending_review_filter_denied",
                "Filtering Groups by pending Change Review requires authorized Group Change Review visibility.");
        }

        var baseQuery =
            db
                .Set<ComplianceGroup>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var allGroupIds =
            await baseQuery
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var summary =
            await ProjectSummaryAsync(
                db,
                baseQuery,
                targetOrganizationId,
                allGroupIds,
                canViewPrivileged,
                canViewChanges,
                cancellationToken);

        var filtered =
            baseQuery;

        if (normalized.Search is not null)
        {
            var search =
                normalized.Search;

            filtered =
                filtered.Where(
                    value =>
                        value.DisplayName
                            .ToLower()
                            .Contains(search) ||
                        (
                            value.Email != null &&
                            value.Email
                                .ToLower()
                                .Contains(search)
                        ) ||
                        value.GroupType
                            .ToLower()
                            .Contains(search) ||
                        value.MembershipType
                            .ToLower()
                            .Contains(search));
        }

        if (normalized.GroupTypes.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.GroupTypes.Contains(
                            value.GroupType.ToLower()));
        }

        if (normalized.MembershipTypes.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.MembershipTypes.Contains(
                            value.MembershipType.ToLower()));
        }

        if (normalized.RoleAssignableOnly)
        {
            filtered =
                filtered.Where(
                    value =>
                        value.IsRoleAssignable);
        }

        if (normalized.SecurityEnabledOnly)
        {
            filtered =
                filtered.Where(
                    value =>
                        value.IsSecurityEnabled);
        }

        if (normalized.PrivilegedOnly)
        {
            filtered =
                filtered.Where(
                    group =>
                        group.IsRoleAssignable ||
                        db
                            .Set<CompliancePrivilegedAssignment>()
                            .Any(
                                assignment =>
                                    assignment.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    assignment.IsCurrent &&
                                    assignment.ComplianceGroupId ==
                                        group.Id));
        }

        Dictionary<Guid, int>? pendingCounts =
            null;

        if (canViewChanges)
        {
            var candidateIds =
                await filtered
                    .Select(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            pendingCounts =
                await ComplianceOperationsGroupReadLineage
                    .ResolvePendingReviewCountsAsync(
                        db,
                        targetOrganizationId,
                        candidateIds,
                        cancellationToken);

            if (normalized.PendingReviewOnly)
            {
                var pendingIds =
                    pendingCounts
                        .Where(
                            value =>
                                value.Value > 0)
                        .Select(
                            value =>
                                value.Key)
                        .ToArray();

                filtered =
                    filtered.Where(
                        value =>
                            pendingIds.Contains(
                                value.Id));
            }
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
                "compliance.groups.page_invalid",
                "Groups page offset exceeds the supported range.");
        }

        var pageGroups =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        if (pageGroups.Length == 0)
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

        var pageIds =
            pageGroups
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var memberships =
            await db
                .Set<ComplianceGroupMembership>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        pageIds.Contains(
                            value.ComplianceGroupId) &&
                        value.IsCurrent)
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceGroupId,
                            value.MemberKind
                        })
                .ToArrayAsync(
                    cancellationToken);

        Dictionary<Guid, int>? userMemberCounts =
            null;

        if (canViewUsers)
        {
            userMemberCounts =
                memberships
                    .Where(
                        value =>
                            value.MemberKind ==
                                ComplianceOperationsPrincipalKinds.User)
                    .GroupBy(
                        value =>
                            value.ComplianceGroupId)
                    .ToDictionary(
                        value =>
                            value.Key,
                        value =>
                            value.Count());
        }

        var nestedGroupCounts =
            memberships
                .Where(
                    value =>
                        value.MemberKind ==
                            ComplianceOperationsPrincipalKinds.Group)
                .GroupBy(
                    value =>
                        value.ComplianceGroupId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.Count());

        Dictionary<Guid, int>? ownerCounts =
            null;

        if (canViewUsers)
        {
            ownerCounts =
                (
                    await db
                        .Set<ComplianceGroupOwner>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                pageIds.Contains(
                                    value.ComplianceGroupId) &&
                                value.IsCurrent)
                        .Select(
                            value =>
                                value.ComplianceGroupId)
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

        Dictionary<Guid, int>? privilegedCounts =
            null;

        if (canViewPrivileged)
        {
            privilegedCounts =
                (
                    await db
                        .Set<CompliancePrivilegedAssignment>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.IsCurrent &&
                                value.ComplianceGroupId.HasValue &&
                                pageIds.Contains(
                                    value.ComplianceGroupId.Value))
                        .Select(
                            value =>
                                value.ComplianceGroupId!.Value)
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

        if (
            canViewChanges &&
            pendingCounts is null)
        {
            pendingCounts =
                await ComplianceOperationsGroupReadLineage
                    .ResolvePendingReviewCountsAsync(
                        db,
                        targetOrganizationId,
                        pageIds,
                        cancellationToken);
        }

        var items =
            pageGroups
                .Select(
                    group =>
                        new ComplianceOperationsGroupListItem(
                            group.Id,
                            group.DisplayName,
                            group.GroupType,
                            group.MembershipType,
                            group.Email,
                            group.IsRoleAssignable,
                            group.IsSecurityEnabled,
                            canViewUsers
                                ? Count(
                                    userMemberCounts,
                                    group.Id)
                                : null,
                            Count(
                                nestedGroupCounts,
                                group.Id),
                            canViewUsers
                                ? Count(
                                    ownerCounts,
                                    group.Id)
                                : null,
                            canViewPrivileged
                                ? Count(
                                    privilegedCounts,
                                    group.Id)
                                : null,
                            canViewChanges
                                ? Count(
                                    pendingCounts,
                                    group.Id)
                                : null,
                            group.LastObservedAtUtc))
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

    private static async Task<ComplianceOperationsGroupsSummary>
        ProjectSummaryAsync(
            TenantDbContext db,
            IQueryable<ComplianceGroup> query,
            Guid targetOrganizationId,
            Guid[] groupIds,
            bool canViewPrivileged,
            bool canViewChanges,
            CancellationToken cancellationToken)
    {
        var total =
            await query.CountAsync(
                cancellationToken);

        var security =
            await query.CountAsync(
                value =>
                    value.IsSecurityEnabled,
                cancellationToken);

        var dynamic =
            await query.CountAsync(
                value =>
                    value.MembershipType.ToLower() ==
                        "dynamic",
                cancellationToken);

        var roleAssignable =
            await query.CountAsync(
                value =>
                    value.IsRoleAssignable,
                cancellationToken);

        int? privileged =
            null;

        if (canViewPrivileged)
        {
            var privilegedGroupIds =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.IsCurrent &&
                            value.ComplianceGroupId.HasValue)
                    .Select(
                        value =>
                            value.ComplianceGroupId!.Value)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken);

            privileged =
                await query.CountAsync(
                    value =>
                        value.IsRoleAssignable ||
                        privilegedGroupIds.Contains(
                            value.Id),
                    cancellationToken);
        }

        int? pending =
            null;

        if (canViewChanges)
        {
            var counts =
                await ComplianceOperationsGroupReadLineage
                    .ResolvePendingReviewCountsAsync(
                        db,
                        targetOrganizationId,
                        groupIds,
                        cancellationToken);

            pending =
                counts.Count(
                    value =>
                        value.Value > 0);
        }

        return new(
            total,
            security,
            dynamic,
            roleAssignable,
            privileged,
            pending);
    }

    private static int Count(
        IReadOnlyDictionary<Guid, int>? values,
        Guid id) =>
        values is not null &&
        values.TryGetValue(
            id,
            out var count)
            ? count
            : 0;

    private static IOrderedQueryable<ComplianceGroup>
        ApplySort(
            IQueryable<ComplianceGroup> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "type" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.GroupType)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "type" =>
                query
                    .OrderBy(
                        value =>
                            value.GroupType)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "membership" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.MembershipType)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "membership" =>
                query
                    .OrderBy(
                        value =>
                            value.MembershipType)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "roleassignable" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.IsRoleAssignable)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "roleassignable" =>
                query
                    .OrderBy(
                        value =>
                            value.IsRoleAssignable)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "security" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.IsSecurityEnabled)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "security" =>
                query
                    .OrderBy(
                        value =>
                            value.IsSecurityEnabled)
                    .ThenBy(
                        value =>
                            value.DisplayName)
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
                            value.DisplayName)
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
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "name" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            _ =>
                query
                    .OrderBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id)
        };
    }

    private static NormalizedQuery Normalize(
        ComplianceOperationsGroupsListQuery query)
    {
        if (query.Page < 1)
        {
            throw Error(
                400,
                "compliance.groups.page_invalid",
                "Groups page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Error(
                400,
                "compliance.groups.page_size_invalid",
                "Groups pageSize must be between 1 and 200.");
        }

        var sort =
            Optional(
                query.Sort,
                50)?
                .ToLowerInvariant() ??
            "name";

        if (!SortFields.Contains(sort))
        {
            throw Error(
                400,
                "compliance.groups.sort_invalid",
                "Groups sort field is invalid.");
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
                "compliance.groups.direction_invalid",
                "Groups sort direction must be asc or desc.");
        }

        return new(
            Optional(
                query.Search,
                200)?
                .ToLowerInvariant(),
            Csv(
                query.GroupTypes,
                "groupTypes"),
            Csv(
                query.MembershipTypes,
                "membershipTypes"),
            query.RoleAssignableOnly,
            query.SecurityEnabledOnly,
            query.PrivilegedOnly,
            query.PendingReviewOnly,
            query.Page,
            query.PageSize,
            sort,
            direction);
    }

    private static string[] Csv(
        string? value,
        string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var values =
            value
                .Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries);

        if (values.Length > 50)
        {
            throw Error(
                400,
                "compliance.groups.filter_too_large",
                $"Groups {fieldName} filter exceeds the supported value count.");
        }

        return values
            .Select(
                item =>
                {
                    if (
                        item.Length == 0 ||
                        item.Length > 200)
                    {
                        throw Error(
                            400,
                            "compliance.groups.filter_invalid",
                            $"Groups {fieldName} filter contains an invalid value.");
                    }

                    return item.ToLowerInvariant();
                })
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
                "compliance.groups.value_too_long",
                "A Groups query value exceeds the supported length.");
        }

        return normalized;
    }

    internal static void RequireGroupsView(
        IReadOnlySet<string> permissions)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.View))
        {
            throw Error(
                403,
                "compliance.groups.permission_denied",
                "Groups inventory view permission is required.");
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
        string[] GroupTypes,
        string[] MembershipTypes,
        bool RoleAssignableOnly,
        bool SecurityEnabledOnly,
        bool PrivilegedOnly,
        bool PendingReviewOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}

public sealed class ComplianceOperationsGroupDetailReadService
{
    public async Task<ComplianceOperationsGroupDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid groupId,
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

        if (groupId == Guid.Empty)
        {
            throw ComplianceOperationsGroupsReadService.Error(
                400,
                "compliance.groups.group_id_invalid",
                "A valid Group identifier is required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        ComplianceOperationsGroupsReadService
            .RequireGroupsView(
                permissions);

        var group =
            await db
                .Set<ComplianceGroup>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            groupId &&
                        !value.IsDeleted,
                    cancellationToken);

        if (group is null)
        {
            throw ComplianceOperationsGroupsReadService.Error(
                404,
                "compliance.groups.not_found",
                "The requested Group was not found.");
        }

        var canViewUsers =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View);

        var canViewPrivileged =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.PrivilegedAccess.View);

        var canViewSourceDetails =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.ViewSourceDetails);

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
                    ComplianceOperationsChangeCategories.Groups);

        var canViewReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories.Groups);

        var memberships =
            await db
                .Set<ComplianceGroupMembership>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceGroupId ==
                            groupId &&
                        value.IsCurrent)
                .OrderBy(
                    value =>
                        value.MemberKind)
                .ThenBy(
                    value =>
                        value.MemberCanonicalId)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var nestedRows =
            memberships
                .Where(
                    value =>
                        value.MemberKind ==
                            ComplianceOperationsPrincipalKinds.Group)
                .ToArray();

        var nestedIds =
            nestedRows
                .Select(
                    value =>
                        value.MemberCanonicalId)
                .Distinct()
                .ToArray();

        var nestedMap =
            nestedIds.Length == 0
                ? new Dictionary<Guid, ComplianceGroup>()
                : (
                    await db
                        .Set<ComplianceGroup>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                nestedIds.Contains(
                                    value.Id) &&
                                !value.IsDeleted)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .ToDictionary(
                    value =>
                        value.Id);

        var nestedMembers =
            nestedRows
                .Select(
                    membership =>
                    {
                        nestedMap.TryGetValue(
                            membership.MemberCanonicalId,
                            out var target);

                        return new ComplianceOperationsGroupMemberDetail(
                            membership.Id,
                            membership.MemberKind,
                            membership.MemberCanonicalId,
                            target is not null,
                            target?.DisplayName,
                            null,
                            membership.MembershipType,
                            membership.AddedAtSourceUtc,
                            membership.LastObservedAtUtc);
                    })
                .OrderBy(
                    value =>
                        value.DisplayName,
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(
                    value =>
                        value.MemberCanonicalId)
                .ToArray();

        IReadOnlyList<ComplianceOperationsGroupMemberDetail>?
            userMembers =
                null;

        IReadOnlyList<ComplianceOperationsGroupOwnerDetail>?
            owners =
                null;

        if (canViewUsers)
        {
            var userRows =
                memberships
                    .Where(
                        value =>
                            value.MemberKind ==
                                ComplianceOperationsPrincipalKinds.User)
                    .ToArray();

            var userIds =
                userRows
                    .Select(
                        value =>
                            value.MemberCanonicalId)
                    .Distinct()
                    .ToArray();

            var userMap =
                userIds.Length == 0
                    ? new Dictionary<Guid, ComplianceUser>()
                    : (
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

            userMembers =
                userRows
                    .Select(
                        membership =>
                        {
                            userMap.TryGetValue(
                                membership.MemberCanonicalId,
                                out var target);

                            return new ComplianceOperationsGroupMemberDetail(
                                membership.Id,
                                membership.MemberKind,
                                membership.MemberCanonicalId,
                                target is not null,
                                target?.DisplayName,
                                target?.UserPrincipalName,
                                membership.MembershipType,
                                membership.AddedAtSourceUtc,
                                membership.LastObservedAtUtc);
                        })
                    .OrderBy(
                        value =>
                            value.DisplayName,
                        StringComparer.OrdinalIgnoreCase)
                    .ThenBy(
                        value =>
                            value.MemberCanonicalId)
                    .ToArray();

            var ownerRows =
                await db
                    .Set<ComplianceGroupOwner>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceGroupId ==
                                groupId &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.ComplianceUserId)
                    .ThenBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            var ownerIds =
                ownerRows
                    .Select(
                        value =>
                            value.ComplianceUserId)
                    .Distinct()
                    .ToArray();

            var ownerMap =
                ownerIds.Length == 0
                    ? new Dictionary<Guid, ComplianceUser>()
                    : (
                        await db
                            .Set<ComplianceUser>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    ownerIds.Contains(
                                        value.Id) &&
                                    !value.IsDeleted)
                            .ToArrayAsync(
                                cancellationToken)
                    )
                    .ToDictionary(
                        value =>
                            value.Id);

            owners =
                ownerRows
                    .Select(
                        owner =>
                        {
                            ownerMap.TryGetValue(
                                owner.ComplianceUserId,
                                out var target);

                            return new ComplianceOperationsGroupOwnerDetail(
                                owner.Id,
                                owner.ComplianceUserId,
                                target is not null,
                                target?.DisplayName,
                                target?.UserPrincipalName,
                                owner.LastObservedAtUtc);
                        })
                    .OrderBy(
                        value =>
                            value.DisplayName,
                        StringComparer.OrdinalIgnoreCase)
                    .ThenBy(
                        value =>
                            value.ComplianceUserId)
                    .ToArray();
        }

        IReadOnlyList<
            ComplianceOperationsGroupPrivilegedAssignmentDetail>?
            privilegedAssignments =
                null;

        if (canViewPrivileged)
        {
            var assignments =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceGroupId ==
                                groupId &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.ComplianceUserId)
                    .ThenBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

            var userIds =
                assignments
                    .Select(
                        value =>
                            value.ComplianceUserId)
                    .Distinct()
                    .ToArray();

            var users =
                userIds.Length == 0
                    ? new Dictionary<Guid, ComplianceUser>()
                    : (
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

            privilegedAssignments =
                assignments
                    .Select(
                        assignment =>
                        {
                            users.TryGetValue(
                                assignment.ComplianceUserId,
                                out var user);

                            return new
                                ComplianceOperationsGroupPrivilegedAssignmentDetail(
                                    assignment.Id,
                                    assignment.ComplianceUserId,
                                    user is not null,
                                    user?.DisplayName,
                                    user?.UserPrincipalName,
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
                                    assignment.LastObservedAtUtc);
                        })
                    .ToArray();
        }

        ComplianceChangeReview[] changeRows =
            [];

        IReadOnlyList<ComplianceOperationsGroupChangeDetail>?
            changes =
                null;

        if (canViewChanges)
        {
            var related =
                await ComplianceOperationsGroupReadLineage
                    .ResolveRelatedSubjectsAsync(
                        db,
                        targetOrganizationId,
                        [groupId],
                        cancellationToken);

            var keys =
                related[groupId];

            var ids =
                keys
                    .Select(
                        value =>
                            value.Id)
                    .Distinct()
                    .ToArray();

            var candidates =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories.Groups &&
                            ids.Contains(
                                value.SubjectObjectId))
                    .ToArrayAsync(
                        cancellationToken);

            changeRows =
                candidates
                    .Where(
                        value =>
                            keys.Contains(
                                new(
                                    value.SubjectObjectKind,
                                    value.SubjectObjectId)))
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArray();

            changes =
                changeRows
                    .Select(
                        value =>
                            new ComplianceOperationsGroupChangeDetail(
                                value.Id,
                                value.FriendlyNumber,
                                value.ChangeType,
                                value.SubjectObjectKind,
                                value.SubjectObjectId,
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
            ComplianceOperationsGroupScheduledReviewDetail>?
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
                                ComplianceScheduledReviewScopeKeys.Groups &&
                            value.SubjectObjectId ==
                                groupId)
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
                                ComplianceOperationsGroupScheduledReviewDetail(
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
                        new ComplianceOperationsGroupLinkedWorkReference(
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
                                    ComplianceOperationsGroupLinkedWorkReference(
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

        IReadOnlyList<ComplianceOperationsGroupSourceDetail>?
            sourceDetails =
                null;

        if (canViewSourceDetails)
        {
            sourceDetails =
                await ProjectSourceDetailsAsync(
                    db,
                    targetOrganizationId,
                    groupId,
                    cancellationToken);
        }

        // STEP240OBR32EB_GROUP_SOURCE_PRESENTATION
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
                                            group.DisplayName,
                                            value.ObjectKind,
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
                group.Id,
                group.DisplayName,
                group.GroupType,
                group.MembershipType,
                group.Email,
                group.IsRoleAssignable,
                group.IsSecurityEnabled,
                group.FirstObservedAtUtc,
                group.LastObservedAtUtc,
                group.Version),
            canViewUsers,
            userMembers,
            nestedMembers,
            canViewUsers,
            owners,
            privilegedAssignments,
            changes,
            reviews,
            linkedWork,
            sourceDetails);
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsGroupSourceDetail>>
        ProjectSourceDetailsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid groupId,
            CancellationToken cancellationToken)
    {
        var membershipIds =
            await db
                .Set<ComplianceGroupMembership>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceGroupId ==
                            groupId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var ownerIds =
            await db
                .Set<ComplianceGroupOwner>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceGroupId ==
                            groupId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var sharePointIds =
            await db
                .Set<ComplianceSharePointAccessRelationship>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.PrincipalKind ==
                            ComplianceOperationsPrincipalKinds.Group &&
                        value.PrincipalCanonicalId ==
                            groupId)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var bindings =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.CanonicalObjectId.HasValue &&
                        (
                            (
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .Group &&
                                value.CanonicalObjectId.Value ==
                                    groupId
                            ) ||
                            (
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .GroupMembership &&
                                membershipIds.Contains(
                                    value.CanonicalObjectId.Value)
                            ) ||
                            (
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .GroupOwner &&
                                ownerIds.Contains(
                                    value.CanonicalObjectId.Value)
                            ) ||
                            (
                                value.ObjectKind ==
                                    ComplianceOperationsSourceObjectKinds
                                        .SharePointAccess &&
                                sharePointIds.Contains(
                                    value.CanonicalObjectId.Value)
                            )
                        ))
                .OrderBy(
                    value =>
                        value.ObjectKind)
                .ThenBy(
                    value =>
                        value.SourceKey)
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

                    return new ComplianceOperationsGroupSourceDetail(
                        binding.Id,
                        binding.ObjectKind,
                        binding.CanonicalObjectId,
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