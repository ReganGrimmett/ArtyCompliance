using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsUsersListQuery(
    string? Search = null,
    string? Statuses = null,
    string? UserTypes = null,
    string? ClassificationKeys = null,
    string? Departments = null,
    bool InactiveOnly = false,
    bool PendingReviewOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null,
    bool PrivilegedOnly = false);

public sealed record ComplianceOperationsUsersSummary(
    int TotalUsers,
    int ActiveUsers,
    int GuestUsers,
    int? PrivilegedUsers,
    int? InactiveUsers,
    int DisabledUsers,
    int? PendingReviewUsers);

public sealed record ComplianceOperationsUserListItem(
    Guid Id,
    string DisplayName,
    string? UserPrincipalName,
    string? Email,
    string UserType,
    string Status,
    string ClassificationKey,
    string? Department,
    int LicenseCount,
    int? GroupCount,
    int? PrivilegedRoleCount,
    DateTime? LastSignInAtUtc,
    int? InactiveDays,
    DateTime? LastReviewedAtUtc,
    string? ReviewStatus);

public sealed record ComplianceOperationsUsersListResponse(
    ComplianceOperationsUsersSummary Summary,
    IReadOnlyList<ComplianceOperationsUserListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed class ComplianceOperationsUsersReadException
    : Exception
{
    public ComplianceOperationsUsersReadException(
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

public sealed class ComplianceOperationsUsersReadService
{
    private static readonly string[] ActiveStatuses =
    [
        "enabled",
        "active",
        "true",
        "1"
    ];

    private static readonly string[] DisabledStatuses =
    [
        "disabled",
        "blocked",
        "inactive",
        "false",
        "0"
    ];

    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "name",
                "upn",
                "usertype",
                "status",
                "classification",
                "department",
                "lastsignin"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsUsersListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsUsersListQuery query,
            DateTime evaluatedAtUtc,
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

        if (evaluatedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Users read evaluation time must be UTC.",
                nameof(evaluatedAtUtc));
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View))
        {
            throw Forbidden(
                "compliance.users.permission_denied",
                "Users inventory view permission is required.");
        }

        var normalized =
            NormalizeQuery(
                query);

        var canViewChangeReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories.Users);

        var canViewScheduledReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories.Users);

        var canViewGroups =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.View);

        var canViewPrivilegedAccess =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.PrivilegedAccess.View);

        if (
            normalized.PendingReviewOnly &&
            !canViewChangeReviews)
        {
            throw Forbidden(
                "compliance.users.pending_review_filter_denied",
                "Filtering Users by pending Change Review requires authorized User Change Review visibility.");
        }

        if (
            normalized.PrivilegedOnly &&
            !canViewPrivilegedAccess)
        {
            throw Forbidden(
                "compliance.users.privileged_filter_denied",
                "Filtering Users by privileged access requires authorized Privileged Access visibility.");
        }

        var inactivity =
            await LoadInactivityConfigurationAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        DateTime? inactivityCutoffUtc =
            inactivity.UserInactiveDays.HasValue
                ? evaluatedAtUtc.AddDays(
                    -inactivity.UserInactiveDays.Value)
                : null;

        if (
            normalized.InactiveOnly &&
            !inactivityCutoffUtc.HasValue)
        {
            throw Conflict(
                "compliance.users.inactivity_not_configured",
                "Inactive Users filtering requires UserInactiveDays to be configured.");
        }

        var baseQuery =
            db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var summary =
            await ProjectSummaryAsync(
                db,
                baseQuery,
                targetOrganizationId,
                inactivityCutoffUtc,
                canViewChangeReviews,
                canViewPrivilegedAccess,
                cancellationToken);

        var filtered =
            ApplyFilters(
                db,
                baseQuery,
                targetOrganizationId,
                normalized,
                inactivityCutoffUtc);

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
            throw Invalid(
                "compliance.users.page_invalid",
                "Users page offset exceeds the supported range.");
        }

        var pageUsers =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .Select(
                    value =>
                        new UserSeed(
                            value.Id,
                            value.DisplayName,
                            value.UserPrincipalName,
                            value.Email,
                            value.UserType,
                            value.Status,
                            value.ClassificationKey,
                            value.Department,
                            value.LastSignInAtUtc,
                            value.LastNonInteractiveSignInAtUtc,
                            value.SourceCreatedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        if (pageUsers.Length == 0)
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
            pageUsers
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var licenseCounts =
            (
                await db
                    .Set<ComplianceUserLicense>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.IsCurrent &&
                            userIds.Contains(
                                value.ComplianceUserId))
                    .Select(
                        value =>
                            value.ComplianceUserId)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .GroupBy(
                value =>
                    value)
            .ToDictionary(
                group =>
                    group.Key,
                group =>
                    group.Count());

        Dictionary<Guid, int>? groupCounts =
            null;

        if (canViewGroups)
        {
            groupCounts =
                (
                    await db
                        .Set<ComplianceGroupMembership>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.IsCurrent &&
                                value.MemberKind ==
                                    ComplianceOperationsPrincipalKinds.User &&
                                userIds.Contains(
                                    value.MemberCanonicalId))
                        .Select(
                            value =>
                                value.MemberCanonicalId)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .GroupBy(
                    value =>
                        value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.Count());
        }

        Dictionary<Guid, int>? privilegedCounts =
            null;

        if (canViewPrivilegedAccess)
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
                                userIds.Contains(
                                    value.ComplianceUserId))
                        .Select(
                            value =>
                                value.ComplianceUserId)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .GroupBy(
                    value =>
                        value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.Count());
        }

        Dictionary<Guid, ReviewSeed>? reviews =
            null;

        if (canViewScheduledReviews)
        {
            var reviewRows =
                await db
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SubjectKind ==
                                ComplianceScheduledReviewSubjectKinds.User &&
                            userIds.Contains(
                                value.SubjectObjectId))
                    .Select(
                        value =>
                            new
                            {
                                value.Id,
                                value.SubjectObjectId,
                                value.Disposition,
                                value.UpdatedAtUtc
                            })
                    .ToArrayAsync(
                        cancellationToken);

            reviews =
                reviewRows
                    .GroupBy(
                        value =>
                            value.SubjectObjectId)
                    .ToDictionary(
                        group =>
                            group.Key,
                        group =>
                        {
                            var latest =
                                group
                                    .OrderByDescending(
                                        value =>
                                            value.UpdatedAtUtc)
                                    .ThenByDescending(
                                        value =>
                                            value.Id)
                                    .First();

                            var lastReviewed =
                                group
                                    .Where(
                                        value =>
                                            ComplianceOperationsScheduledReviewItemDispositions
                                                .IsTerminal(
                                                    value.Disposition))
                                    .OrderByDescending(
                                        value =>
                                            value.UpdatedAtUtc)
                                    .ThenByDescending(
                                        value =>
                                            value.Id)
                                    .Select(
                                        value =>
                                            (DateTime?)
                                            value.UpdatedAtUtc)
                                    .FirstOrDefault();

                            return new ReviewSeed(
                                latest.Disposition,
                                lastReviewed);
                        });
        }

        var items =
            pageUsers
                .Select(
                    user =>
                    {
                        var latestActivity =
                            Latest(
                                user.LastSignInAtUtc,
                                user.LastNonInteractiveSignInAtUtc,
                                user.SourceCreatedAtUtc);

                        int? inactiveDays =
                            latestActivity.HasValue
                                ? Math.Max(
                                    0,
                                    (int)Math.Floor(
                                        (
                                            evaluatedAtUtc -
                                            latestActivity.Value
                                        ).TotalDays))
                                : null;

                        var licenseCount =
                            licenseCounts.TryGetValue(
                                user.Id,
                                out var licenses)
                                ? licenses
                                : 0;

                        int? groupCount =
                            groupCounts is null
                                ? null
                                : groupCounts.TryGetValue(
                                    user.Id,
                                    out var groups)
                                    ? groups
                                    : 0;

                        int? privilegedRoleCount =
                            privilegedCounts is null
                                ? null
                                : privilegedCounts.TryGetValue(
                                    user.Id,
                                    out var privileged)
                                    ? privileged
                                    : 0;

                        ReviewSeed? review =
                            null;

                        if (reviews is not null)
                        {
                            reviews.TryGetValue(
                                user.Id,
                                out review);
                        }

                        return new ComplianceOperationsUserListItem(
                            user.Id,
                            user.DisplayName,
                            user.UserPrincipalName,
                            user.Email,
                            user.UserType,
                            user.Status,
                            user.ClassificationKey,
                            user.Department,
                            licenseCount,
                            groupCount,
                            privilegedRoleCount,
                            user.LastSignInAtUtc,
                            inactiveDays,
                            review?.LastReviewedAtUtc,
                            review?.Status);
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

    private static async Task<ComplianceOperationsUsersSummary>
        ProjectSummaryAsync(
            TenantDbContext db,
            IQueryable<ComplianceUser> query,
            Guid targetOrganizationId,
            DateTime? inactivityCutoffUtc,
            bool canViewChangeReviews,
            bool canViewPrivilegedAccess,
            CancellationToken cancellationToken)
    {
        var total =
            await query.CountAsync(
                cancellationToken);

        var active =
            await query.CountAsync(
                value =>
                    ActiveStatuses.Contains(
                        value.Status.ToLower()),
                cancellationToken);

        var guests =
            await query.CountAsync(
                value =>
                    value.UserType.ToLower() ==
                        "guest",
                cancellationToken);

        int? privilegedUsers =
            null;

        if (canViewPrivilegedAccess)
        {
            var visibleUserIds =
                query.Select(
                    value =>
                        value.Id);

            privilegedUsers =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.IsCurrent &&
                            visibleUserIds.Contains(
                                value.ComplianceUserId))
                    .Select(
                        value =>
                            value.ComplianceUserId)
                    .Distinct()
                    .CountAsync(
                        cancellationToken);
        }
        var disabled =
            await query.CountAsync(
                value =>
                    DisabledStatuses.Contains(
                        value.Status.ToLower()),
                cancellationToken);

        int? inactive =
            null;

        if (inactivityCutoffUtc.HasValue)
        {
            var cutoff =
                inactivityCutoffUtc.Value;

            inactive =
                await query.CountAsync(
                    value =>
                        (
                            !value.LastSignInAtUtc.HasValue ||
                            value.LastSignInAtUtc.Value <=
                                cutoff
                        ) &&
                        (
                            !value.LastNonInteractiveSignInAtUtc.HasValue ||
                            value.LastNonInteractiveSignInAtUtc.Value <=
                                cutoff
                        ) &&
                        (
                            !value.SourceCreatedAtUtc.HasValue ||
                            value.SourceCreatedAtUtc.Value <=
                                cutoff
                        ),
                    cancellationToken);
        }

        int? pendingReviewUsers =
            null;

        if (canViewChangeReviews)
        {
            pendingReviewUsers =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories.Users &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending)
                    .Select(
                        value =>
                            value.SubjectObjectId)
                    .Distinct()
                    .CountAsync(
                        cancellationToken);
        }

        return new(
            total,
            active,
            guests,
            privilegedUsers,
            inactive,
            disabled,
            pendingReviewUsers);
    }

    private static IQueryable<ComplianceUser>
        ApplyFilters(
            TenantDbContext db,
            IQueryable<ComplianceUser> query,
            Guid targetOrganizationId,
            NormalizedQuery filter,
            DateTime? inactivityCutoffUtc)
    {
        if (filter.Search is not null)
        {
            var search =
                filter.Search;

            query =
                query.Where(
                    value =>
                        value.DisplayName
                            .ToLower()
                            .Contains(search) ||
                        (
                            value.UserPrincipalName != null &&
                            value.UserPrincipalName
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.Email != null &&
                            value.Email
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.Department != null &&
                            value.Department
                                .ToLower()
                                .Contains(search)
                        ));
        }

        if (filter.Statuses.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        filter.Statuses.Contains(
                            value.Status.ToLower()));
        }

        if (filter.UserTypes.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        filter.UserTypes.Contains(
                            value.UserType.ToLower()));
        }

        if (filter.ClassificationKeys.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        filter.ClassificationKeys.Contains(
                            value.ClassificationKey));
        }

        if (filter.Departments.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        value.Department != null &&
                        filter.Departments.Contains(
                            value.Department.ToLower()));
        }

        if (
            filter.InactiveOnly &&
            inactivityCutoffUtc.HasValue)
        {
            var cutoff =
                inactivityCutoffUtc.Value;

            query =
                query.Where(
                    value =>
                        (
                            !value.LastSignInAtUtc.HasValue ||
                            value.LastSignInAtUtc.Value <=
                                cutoff
                        ) &&
                        (
                            !value.LastNonInteractiveSignInAtUtc.HasValue ||
                            value.LastNonInteractiveSignInAtUtc.Value <=
                                cutoff
                        ) &&
                        (
                            !value.SourceCreatedAtUtc.HasValue ||
                            value.SourceCreatedAtUtc.Value <=
                                cutoff
                        ));
        }

        if (filter.PendingReviewOnly)
        {
            var pendingUserIds =
                db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories.Users &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending)
                    .Select(
                        value =>
                            value.SubjectObjectId);

            query =
                query.Where(
                    value =>
                        pendingUserIds.Contains(
                            value.Id));
        }

        if (filter.PrivilegedOnly)
        {
            var privilegedUserIds =
                db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.IsCurrent)
                    .Select(
                        value =>
                            value.ComplianceUserId);

            query =
                query.Where(
                    value =>
                        privilegedUserIds.Contains(
                            value.Id));
        }

        return query;
    }

    private static IOrderedQueryable<ComplianceUser>
        ApplySort(
            IQueryable<ComplianceUser> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "upn" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.UserPrincipalName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "upn" =>
                query
                    .OrderBy(
                        value =>
                            value.UserPrincipalName)
                    .ThenBy(
                        value =>
                            value.Id),

            "usertype" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.UserType)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "usertype" =>
                query
                    .OrderBy(
                        value =>
                            value.UserType)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "status" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.Status)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "status" =>
                query
                    .OrderBy(
                        value =>
                            value.Status)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "classification" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.ClassificationKey)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "classification" =>
                query
                    .OrderBy(
                        value =>
                            value.ClassificationKey)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "department" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.Department)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "department" =>
                query
                    .OrderBy(
                        value =>
                            value.Department)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "lastsignin" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.LastSignInAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "lastsignin" =>
                query
                    .OrderBy(
                        value =>
                            value.LastSignInAtUtc)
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

    private static NormalizedQuery NormalizeQuery(
        ComplianceOperationsUsersListQuery query)
    {
        if (
            query.Page < 1)
        {
            throw Invalid(
                "compliance.users.page_invalid",
                "Users page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Invalid(
                "compliance.users.page_size_invalid",
                "Users pageSize must be between 1 and 200.");
        }

        var search =
            NormalizeOptional(
                query.Search,
                200);

        search =
            search?.ToLowerInvariant();

        var statuses =
            NormalizeCsv(
                query.Statuses,
                "statuses",
                canonicalize:
                    false);

        var userTypes =
            NormalizeCsv(
                query.UserTypes,
                "userTypes",
                canonicalize:
                    false);

        var departments =
            NormalizeCsv(
                query.Departments,
                "departments",
                canonicalize:
                    false);

        var classifications =
            NormalizeCsv(
                query.ClassificationKeys,
                "classificationKeys",
                canonicalize:
                    true);

        var sort =
            NormalizeOptional(
                query.Sort,
                50)?
                .ToLowerInvariant() ??
            "name";

        if (!SortFields.Contains(sort))
        {
            throw Invalid(
                "compliance.users.sort_invalid",
                "Users sort field is invalid.");
        }

        var direction =
            NormalizeOptional(
                query.Direction,
                10)?
                .ToLowerInvariant() ??
            "asc";

        if (
            direction is not
                "asc" and not
                "desc")
        {
            throw Invalid(
                "compliance.users.direction_invalid",
                "Users sort direction must be asc or desc.");
        }

        return new(
            search,
            statuses,
            userTypes,
            classifications,
            departments,
            query.InactiveOnly,
            query.PendingReviewOnly,
            query.Page,
            query.PageSize,
            sort,
            direction,
            query.PrivilegedOnly);
    }

    private static string[] NormalizeCsv(
        string? value,
        string fieldName,
        bool canonicalize)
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
            throw Invalid(
                "compliance.users.filter_too_large",
                $"Users {fieldName} filter exceeds the supported value count.");
        }

        var result =
            new List<string>();

        foreach (var item in values)
        {
            if (
                item.Length == 0 ||
                item.Length > 200)
            {
                throw Invalid(
                    "compliance.users.filter_invalid",
                    $"Users {fieldName} filter contains an invalid value.");
            }

            if (canonicalize)
            {
                var canonical =
                    ComplianceUserClassificationKeys
                        .All
                        .FirstOrDefault(
                            candidate =>
                                string.Equals(
                                    candidate,
                                    item,
                                    StringComparison.OrdinalIgnoreCase));

                if (canonical is null)
                {
                    throw Invalid(
                        "compliance.users.classification_invalid",
                        $"Unsupported User classification '{item}'.");
                }

                result.Add(
                    canonical);
            }
            else
            {
                result.Add(
                    item.ToLowerInvariant());
            }
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static async Task<ComplianceInactivityRulesConfiguration>
        LoadInactivityConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var persisted =
            await db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            ComplianceOperationsSettingsSectionKeys
                                .InactivityRules,
                    cancellationToken);

        var json =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .InactivityRules);

        try
        {
            using var document =
                JsonDocument.Parse(
                    json);

            var normalized =
                ComplianceOperationsSettingsSchema
                    .Normalize(
                        ComplianceOperationsSettingsSectionKeys
                            .InactivityRules,
                        document.RootElement);

            return JsonSerializer.Deserialize<
                       ComplianceInactivityRulesConfiguration>(
                           normalized.ConfigurationJson,
                           ComplianceOperationsSettingsDefaults
                               .JsonOptions)
                   ??
                   throw new JsonException(
                       "Inactivity Rules configuration is empty.");
        }
        catch (
            Exception exception)
            when (
                exception is JsonException or
                ComplianceOperationsSettingsValidationException)
        {
            throw Conflict(
                "compliance.users.inactivity_settings_invalid",
                "Users inventory cannot evaluate inactivity because the effective Inactivity Rules settings are invalid.");
        }
    }

    private static DateTime? Latest(
        params DateTime?[] values)
    {
        DateTime? latest =
            null;

        foreach (var value in values)
        {
            if (
                value.HasValue &&
                (
                    !latest.HasValue ||
                    value.Value >
                        latest.Value
                ))
            {
                latest =
                    value;
            }
        }

        return latest;
    }

    private static string? NormalizeOptional(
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
            throw Invalid(
                "compliance.users.query_value_too_long",
                "Users query value exceeds the supported length.");
        }

        return normalized;
    }

    private static ComplianceOperationsUsersReadException
        Invalid(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static ComplianceOperationsUsersReadException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static ComplianceOperationsUsersReadException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private sealed record UserSeed(
        Guid Id,
        string DisplayName,
        string? UserPrincipalName,
        string? Email,
        string UserType,
        string Status,
        string ClassificationKey,
        string? Department,
        DateTime? LastSignInAtUtc,
        DateTime? LastNonInteractiveSignInAtUtc,
        DateTime? SourceCreatedAtUtc);

    private sealed record ReviewSeed(
        string Status,
        DateTime? LastReviewedAtUtc);

    private sealed record NormalizedQuery(
        string? Search,
        string[] Statuses,
        string[] UserTypes,
        string[] ClassificationKeys,
        string[] Departments,
        bool InactiveOnly,
        bool PendingReviewOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction,
        bool PrivilegedOnly);
}