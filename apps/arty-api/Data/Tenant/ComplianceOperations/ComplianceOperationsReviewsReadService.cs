using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsReviewUserReference(
    bool Visible,
    Guid? UserId,
    string? DisplayName,
    string? UserPrincipalName);

public sealed record ComplianceOperationsReviewLinkedWorkReference(
    string Kind,
    Guid Id);

public sealed record ComplianceOperationsChangeReviewCapabilities(
    bool CanExport,
    bool CanViewSourceEvidence,
    bool CanApprove,
    bool CanDecline,
    bool CanBulkApprove,
    bool CanManageSupportCase);

public sealed record ComplianceOperationsScheduledReviewCapabilities(
    bool CanExport,
    bool CanExecute,
    bool CanBulkApprove,
    bool CanAttest);

public sealed class ComplianceOperationsReviewsReadException
    : Exception
{
    public ComplianceOperationsReviewsReadException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

internal static class ComplianceOperationsReviewsReadSupport
{
    internal static readonly string[] CanonicalSubjects =
    [
        ComplianceOperationsChangeCategories.Users,
        ComplianceOperationsChangeCategories.Devices,
        ComplianceOperationsChangeCategories.Groups,
        ComplianceOperationsChangeCategories.PrivilegedAccess,
        ComplianceOperationsChangeCategories.ServiceAccounts,
        ComplianceOperationsChangeCategories.Software
    ];

    internal static string[] AuthorizedSubjects(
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

    internal static string[] NormalizeSubjectFilter(
        string? value,
        IReadOnlySet<string> authorizedSubjects,
        string invalidCode,
        string deniedCode,
        string noun)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var result =
            new List<string>();

        foreach (
            var item
            in value.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries))
        {
            var canonical =
                CanonicalSubjects.FirstOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            item,
                            StringComparison.OrdinalIgnoreCase));

            if (canonical is null)
            {
                throw Error(
                    400,
                    invalidCode,
                    $"Unsupported {noun} '{item}'.");
            }

            if (!authorizedSubjects.Contains(canonical))
            {
                throw Error(
                    403,
                    deniedCode,
                    $"The active security context is not authorized for {noun} '{canonical}'.");
            }

            result.Add(
                canonical);
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    internal static string[] NormalizeValues(
        string? value,
        IReadOnlyCollection<string> allowed,
        string code,
        string noun)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var result =
            new List<string>();

        foreach (
            var item
            in value.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries))
        {
            var canonical =
                allowed.FirstOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            item,
                            StringComparison.OrdinalIgnoreCase));

            if (canonical is null)
            {
                throw Error(
                    400,
                    code,
                    $"Unsupported {noun} '{item}'.");
            }

            result.Add(
                canonical);
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    internal static string? Optional(
        string? value,
        int maximumLength,
        string code,
        string noun)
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
                code,
                $"{noun} exceeds the supported length.");
        }

        return normalized;
    }

    internal static bool CanViewLinkedWork(
        IReadOnlySet<string> permissions,
        string? kind)
    {
        var permission =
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
            permission is not null &&
            permissions.Contains(
                permission);
    }

    internal static ComplianceOperationsReviewLinkedWorkReference?
        LinkedWork(
            IReadOnlySet<string> permissions,
            string? kind,
            Guid? id)
    {
        if (
            kind is null ||
            !id.HasValue ||
            !CanViewLinkedWork(
                permissions,
                kind))
        {
            return null;
        }

        return new(
            kind,
            id.Value);
    }

    internal static async Task<Dictionary<Guid, ComplianceUser>>
        LoadUsersAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            bool visible,
            IEnumerable<Guid?> ids,
            CancellationToken cancellationToken)
    {
        if (!visible)
        {
            return new();
        }

        var userIds =
            ids
                .Where(
                    value =>
                        value.HasValue &&
                        value.Value != Guid.Empty)
                .Select(
                    value =>
                        value!.Value)
                .Distinct()
                .ToArray();

        if (userIds.Length == 0)
        {
            return new();
        }

        return (
            await db
                .Set<ComplianceUser>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        userIds.Contains(
                            value.Id))
                .ToArrayAsync(
                    cancellationToken)
        )
        .ToDictionary(
            value =>
                value.Id);
    }

    internal static ComplianceOperationsReviewUserReference
        UserReference(
            bool visible,
            Guid? userId,
            IReadOnlyDictionary<Guid, ComplianceUser> users)
    {
        if (!visible)
        {
            return new(
                false,
                null,
                null,
                null);
        }

        if (!userId.HasValue)
        {
            return new(
                true,
                null,
                null,
                null);
        }

        users.TryGetValue(
            userId.Value,
            out var user);

        return new(
            true,
            userId,
            user?.DisplayName,
            user?.UserPrincipalName);
    }

    internal static ComplianceOperationsReviewsReadException Error(
        int statusCode,
        string code,
        string message) =>
        new(
            statusCode,
            code,
            message);
}

public sealed record ComplianceOperationsChangeReviewsListQuery(
    string? Search = null,
    string? Statuses = null,
    string? Categories = null,
    bool AssignedToMeOnly = false,
    bool OverdueOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null);

public sealed record ComplianceOperationsChangeReviewsSummary(
    int Total,
    int Pending,
    int Approved,
    int Declined,
    int Resolved,
    int Overdue,
    int AssignedToCurrentUser);

public sealed record ComplianceOperationsChangeReviewListItem(
    Guid Id,
    string FriendlyNumber,
    string ChangeType,
    string CategoryKey,
    string SubjectObjectKind,
    Guid SubjectObjectId,
    string Title,
    string Status,
    ComplianceOperationsReviewUserReference AssignedReviewer,
    bool AssignedToCurrentUser,
    DateTime? DueAtUtc,
    string? SupportCaseReference,
    string? SupportCaseUrl,
    ComplianceOperationsReviewLinkedWorkReference? LinkedWork,
    string? SourceKey,
    DateTime DetectedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken,
    ComplianceOperationsChangeReviewCapabilities Capabilities);

public sealed record ComplianceOperationsChangeReviewsListResponse(
    ComplianceOperationsChangeReviewsSummary Summary,
    IReadOnlyList<ComplianceOperationsChangeReviewListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record ComplianceOperationsChangeReviewSourceEvidence(
    Guid NormalizedChangeId,
    string SourceKey,
    string SourceAuthorityKey,
    Guid? SourceBindingId,
    Guid? BeforeObservationId,
    Guid? TriggerObservationId,
    Guid? AutomationConditionId,
    Guid? SoftwareGovernanceHistoryId,
    Guid? ServiceAccountGovernanceHistoryId,
    string? BeforeSnapshotJson,
    string? AfterSnapshotJson);

public sealed record ComplianceOperationsChangeReviewRecipientDetail(
    Guid Id,
    string PrincipalKind,
    Guid? PrincipalId,
    string ResolutionSource,
    DateTime CreatedAtUtc);

public sealed record ComplianceOperationsChangeReviewEventDetail(
    Guid Id,
    string EventType,
    ComplianceOperationsReviewUserReference ActorUser,
    Guid? ActorOrganizationId,
    string? AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    string? Reason,
    string? DetailsJson,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsChangeReviewDetailResponse(
    ComplianceOperationsChangeReviewListItem Overview,
    string? DecisionReason,
    ComplianceOperationsReviewUserReference DecisionActor,
    DateTime? DecidedAtUtc,
    DateTime? ResolvedAtUtc,
    ComplianceOperationsChangeReviewSourceEvidence? SourceEvidence,
    IReadOnlyList<ComplianceOperationsChangeReviewRecipientDetail> Recipients,
    IReadOnlyList<ComplianceOperationsChangeReviewEventDetail> Events);

public sealed class ComplianceOperationsChangeReviewsReadService
{
    private static readonly string[] Statuses =
    [
        ComplianceOperationsChangeReviewStatuses.Pending,
        ComplianceOperationsChangeReviewStatuses.Approved,
        ComplianceOperationsChangeReviewStatuses.Declined,
        ComplianceOperationsChangeReviewStatuses.Resolved
    ];

    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "friendlynumber",
                "status",
                "category",
                "due",
                "detected",
                "updated"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsChangeReviewsListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid currentUserId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsChangeReviewsListQuery query,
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

        var authorizedSubjects =
            ComplianceOperationsReviewsReadSupport
                .AuthorizedSubjects(
                    permissions,
                    P.ChangeReviews.View);

        var authorizedSet =
            authorizedSubjects.ToHashSet(
                StringComparer.Ordinal);

        var normalized =
            Normalize(
                query,
                authorizedSet);

        var now =
            DateTime.UtcNow;

        var authorizedQuery =
            db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorizedSubjects.Contains(
                            value.CategoryKey));

        var summary =
            new ComplianceOperationsChangeReviewsSummary(
                await authorizedQuery.CountAsync(
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Pending,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Approved,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Declined,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Resolved,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Pending &&
                        value.DueAtUtc.HasValue &&
                        value.DueAtUtc.Value <
                            now,
                    cancellationToken),
                currentUserId == Guid.Empty
                    ? 0
                    : await authorizedQuery.CountAsync(
                        value =>
                            value.AssignedReviewerUserId ==
                                currentUserId,
                        cancellationToken));

        var filtered =
            authorizedQuery;

        if (normalized.Search is not null)
        {
            var search =
                normalized.Search;

            filtered =
                filtered.Where(
                    value =>
                        value.FriendlyNumber
                            .ToLower()
                            .Contains(search) ||
                        value.Title
                            .ToLower()
                            .Contains(search) ||
                        value.ChangeType
                            .ToLower()
                            .Contains(search));
        }

        if (normalized.Statuses.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.Statuses.Contains(
                            value.Status));
        }

        if (normalized.Categories.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.Categories.Contains(
                            value.CategoryKey));
        }

        if (normalized.AssignedToMeOnly)
        {
            if (currentUserId == Guid.Empty)
            {
                throw ComplianceOperationsReviewsReadSupport.Error(
                    401,
                    "compliance.change_reviews.current_user_required",
                    "An active user identity is required for the assigned-to-me filter.");
            }

            filtered =
                filtered.Where(
                    value =>
                        value.AssignedReviewerUserId ==
                            currentUserId);
        }

        if (normalized.OverdueOnly)
        {
            filtered =
                filtered.Where(
                    value =>
                        value.Status ==
                            ComplianceOperationsChangeReviewStatuses.Pending &&
                        value.DueAtUtc.HasValue &&
                        value.DueAtUtc.Value <
                            now);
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
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.change_reviews.page_invalid",
                "Change Review page offset exceeds the supported range.");
        }

        var rows =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        var canViewUsers =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View);

        var users =
            await ComplianceOperationsReviewsReadSupport
                .LoadUsersAsync(
                    db,
                    targetOrganizationId,
                    canViewUsers,
                    rows.Select(
                        value =>
                            value.AssignedReviewerUserId),
                    cancellationToken);

        var items =
            rows
                .Select(
                    value =>
                        ProjectListItem(
                            value,
                            currentUserId,
                            permissions,
                            canViewUsers,
                            users))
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

    internal static ComplianceOperationsChangeReviewListItem
        ProjectListItem(
            ComplianceChangeReview value,
            Guid currentUserId,
            IReadOnlySet<string> permissions,
            bool canViewUsers,
            IReadOnlyDictionary<Guid, ComplianceUser> users)
    {
        var capabilities =
            Capabilities(
                permissions,
                value.CategoryKey);

        return new(
            value.Id,
            value.FriendlyNumber,
            value.ChangeType,
            value.CategoryKey,
            value.SubjectObjectKind,
            value.SubjectObjectId,
            value.Title,
            value.Status,
            ComplianceOperationsReviewsReadSupport
                .UserReference(
                    canViewUsers,
                    value.AssignedReviewerUserId,
                    users),
            currentUserId != Guid.Empty &&
            value.AssignedReviewerUserId ==
                currentUserId,
            value.DueAtUtc,
            value.SupportCaseReference,
            value.SupportCaseUrl,
            ComplianceOperationsReviewsReadSupport
                .LinkedWork(
                    permissions,
                    value.LinkedWorkKind,
                    value.LinkedWorkId),
            capabilities.CanViewSourceEvidence
                ? value.SourceKey
                : null,
            value.DetectedAtUtc,
            value.CreatedAtUtc,
            value.UpdatedAtUtc,
            value.ConcurrencyToken,
            capabilities);
    }

    internal static ComplianceOperationsChangeReviewCapabilities
        Capabilities(
            IReadOnlySet<string> permissions,
            string category) =>
        new(
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.Export,
                    category),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.ViewSourceEvidence,
                    category),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.Approve,
                    category),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.Decline,
                    category),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.BulkApprove,
                    category),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.ManageSupportCase,
                    category));

    internal static void RequireView(
        IReadOnlySet<string> permissions)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ChangeReviews.View))
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                403,
                "compliance.change_reviews.permission_denied",
                "Change Review view permission is required.");
        }
    }

    private static NormalizedQuery Normalize(
        ComplianceOperationsChangeReviewsListQuery query,
        IReadOnlySet<string> authorizedSubjects)
    {
        if (query.Page < 1)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.change_reviews.page_invalid",
                "Change Review page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.change_reviews.page_size_invalid",
                "Change Review pageSize must be between 1 and 200.");
        }

        var sort =
            ComplianceOperationsReviewsReadSupport
                .Optional(
                    query.Sort,
                    50,
                    "compliance.change_reviews.sort_invalid",
                    "Change Review sort")?
                .ToLowerInvariant() ??
            "detected";

        if (!SortFields.Contains(sort))
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.change_reviews.sort_invalid",
                "Change Review sort field is invalid.");
        }

        var direction =
            ComplianceOperationsReviewsReadSupport
                .Optional(
                    query.Direction,
                    10,
                    "compliance.change_reviews.direction_invalid",
                    "Change Review sort direction")?
                .ToLowerInvariant() ??
            "desc";

        if (
            direction is not
                "asc" and not
                "desc")
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.change_reviews.direction_invalid",
                "Change Review sort direction must be asc or desc.");
        }

        return new(
            ComplianceOperationsReviewsReadSupport
                .Optional(
                    query.Search,
                    200,
                    "compliance.change_reviews.search_invalid",
                    "Change Review search")?
                .ToLowerInvariant(),
            ComplianceOperationsReviewsReadSupport
                .NormalizeValues(
                    query.Statuses,
                    Statuses,
                    "compliance.change_reviews.status_invalid",
                    "Change Review status"),
            ComplianceOperationsReviewsReadSupport
                .NormalizeSubjectFilter(
                    query.Categories,
                    authorizedSubjects,
                    "compliance.change_reviews.category_invalid",
                    "compliance.change_reviews.category_denied",
                    "Change Review category"),
            query.AssignedToMeOnly,
            query.OverdueOnly,
            query.Page,
            query.PageSize,
            sort,
            direction);
    }

    private static IOrderedQueryable<ComplianceChangeReview>
        ApplySort(
            IQueryable<ComplianceChangeReview> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "friendlynumber" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.FriendlyNumber)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "friendlynumber" =>
                query
                    .OrderBy(
                        value =>
                            value.FriendlyNumber)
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
                            value.DetectedAtUtc),

            "status" =>
                query
                    .OrderBy(
                        value =>
                            value.Status)
                    .ThenBy(
                        value =>
                            value.DetectedAtUtc),

            "category" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.CategoryKey)
                    .ThenByDescending(
                        value =>
                            value.DetectedAtUtc),

            "category" =>
                query
                    .OrderBy(
                        value =>
                            value.CategoryKey)
                    .ThenBy(
                        value =>
                            value.DetectedAtUtc),

            "due" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.DueAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DetectedAtUtc),

            "due" =>
                query
                    .OrderBy(
                        value =>
                            value.DueAtUtc)
                    .ThenBy(
                        value =>
                            value.DetectedAtUtc),

            "updated" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "updated" =>
                query
                    .OrderBy(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenBy(
                        value =>
                            value.Id),

            "detected" when !descending =>
                query
                    .OrderBy(
                        value =>
                            value.DetectedAtUtc)
                    .ThenBy(
                        value =>
                            value.Id),

            _ =>
                query
                    .OrderByDescending(
                        value =>
                            value.DetectedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
        };
    }

    private sealed record NormalizedQuery(
        string? Search,
        string[] Statuses,
        string[] Categories,
        bool AssignedToMeOnly,
        bool OverdueOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}

public sealed class ComplianceOperationsChangeReviewDetailReadService
{
    public async Task<ComplianceOperationsChangeReviewDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid currentUserId,
            Guid changeReviewId,
            IEnumerable<string> effectivePermissions,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);

        if (
            targetOrganizationId == Guid.Empty ||
            changeReviewId == Guid.Empty)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.change_reviews.id_invalid",
                "Valid target and Change Review identifiers are required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        ComplianceOperationsChangeReviewsReadService
            .RequireView(
                permissions);

        var review =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            changeReviewId,
                    cancellationToken);

        if (review is null)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                404,
                "compliance.change_reviews.not_found",
                "The requested Change Review was not found.");
        }

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    review.CategoryKey))
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                403,
                "compliance.change_reviews.subject_denied",
                "The active security context is not authorized for the Change Review subject area.");
        }

        var canViewUsers =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View);

        var capabilities =
            ComplianceOperationsChangeReviewsReadService
                .Capabilities(
                    permissions,
                    review.CategoryKey);

        var events =
            await db
                .Set<ComplianceChangeReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ChangeReviewId ==
                            changeReviewId)
                .OrderByDescending(
                    value =>
                        value.OccurredAtUtc)
                .ThenByDescending(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var users =
            await ComplianceOperationsReviewsReadSupport
                .LoadUsersAsync(
                    db,
                    targetOrganizationId,
                    canViewUsers,
                    new Guid?[]
                    {
                        review.AssignedReviewerUserId,
                        review.DecidedByUserId
                    }
                    .Concat(
                        events.Select(
                            value =>
                                value.UserId)),
                    cancellationToken);

        var recipients =
            (
                await db
                    .Set<ComplianceChangeReviewRecipient>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ChangeReviewId ==
                                changeReviewId)
                    .OrderBy(
                        value =>
                            value.PrincipalKind)
                    .ThenBy(
                        value =>
                            value.PrincipalId)
                    .ThenBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .Select(
                value =>
                    new ComplianceOperationsChangeReviewRecipientDetail(
                        value.Id,
                        value.PrincipalKind,
                        string.Equals(
                            value.PrincipalKind,
                            "User",
                            StringComparison.Ordinal) &&
                        !canViewUsers
                            ? null
                            : value.PrincipalId,
                        value.ResolutionSource,
                        value.CreatedAtUtc))
            .ToArray();

        var eventDetails =
            events
                .Select(
                    value =>
                        new ComplianceOperationsChangeReviewEventDetail(
                            value.Id,
                            value.EventType,
                            ComplianceOperationsReviewsReadSupport
                                .UserReference(
                                    canViewUsers,
                                    value.UserId,
                                    users),
                            value.ActorOrganizationId,
                            value.AccessPath,
                            value.Designation,
                            value.AccessGrantId,
                            value.Reason,
                            capabilities.CanViewSourceEvidence
                                ? value.DetailsJson
                                : null,
                            value.OccurredAtUtc))
                .ToArray();

        ComplianceOperationsChangeReviewSourceEvidence?
            sourceEvidence =
                null;

        if (capabilities.CanViewSourceEvidence)
        {
            sourceEvidence =
                new(
                    review.NormalizedChangeId,
                    review.SourceKey,
                    review.SourceAuthorityKey,
                    review.SourceBindingId,
                    review.BeforeObservationId,
                    review.TriggerObservationId,
                    review.AutomationConditionId,
                    review.SoftwareGovernanceHistoryId,
                    review.ServiceAccountGovernanceHistoryId,
                    review.BeforeSnapshotJson,
                    review.AfterSnapshotJson);
        }

        var overview =
            ComplianceOperationsChangeReviewsReadService
                .ProjectListItem(
                    review,
                    currentUserId,
                    permissions,
                    canViewUsers,
                    users);

        return new(
            overview,
            review.DecisionReason,
            ComplianceOperationsReviewsReadSupport
                .UserReference(
                    canViewUsers,
                    review.DecidedByUserId,
                    users),
            review.DecidedAtUtc,
            review.ResolvedAtUtc,
            sourceEvidence,
            recipients,
            eventDetails);
    }
}

public sealed record ComplianceOperationsScheduledReviewsListQuery(
    string? Search = null,
    string? Statuses = null,
    string? ScopeKeys = null,
    bool AssignedToMeOnly = false,
    bool OverdueOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null);

public sealed record ComplianceOperationsScheduledReviewsSummary(
    int Total,
    int Pending,
    int InProgress,
    int Completed,
    int Cancelled,
    int Overdue,
    int AssignedToCurrentUser);

public sealed record ComplianceOperationsScheduledReviewListItem(
    Guid Id,
    string FriendlyNumber,
    string Title,
    string ScopeKey,
    string ResponsibilityArea,
    string Status,
    ComplianceOperationsReviewUserReference AssignedReviewer,
    bool AssignedToCurrentUser,
    DateTime ScheduledForUtc,
    DateTime DueAtUtc,
    DateTime GeneratedAtUtc,
    int PendingItemCount,
    int ApprovedItemCount,
    int ExceptionItemCount,
    DateTime? AttestedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken,
    ComplianceOperationsScheduledReviewCapabilities Capabilities);

public sealed record ComplianceOperationsScheduledReviewsListResponse(
    ComplianceOperationsScheduledReviewsSummary Summary,
    IReadOnlyList<ComplianceOperationsScheduledReviewListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record ComplianceOperationsScheduledReviewRecipientDetail(
    Guid Id,
    string PrincipalKind,
    Guid PrincipalOrganizationId,
    Guid? PrincipalId,
    string ResolutionSource,
    DateTime CreatedAtUtc);

public sealed record ComplianceOperationsScheduledReviewItemDetail(
    Guid Id,
    string ScopeKey,
    string SubjectKind,
    Guid SubjectObjectId,
    int SourceVersion,
    Guid SourceConcurrencyToken,
    int SnapshotSchemaVersion,
    string SnapshotFingerprint,
    string SnapshotJson,
    string Disposition,
    string? DispositionReason,
    string? DispositionDetailsJson,
    ComplianceOperationsReviewLinkedWorkReference? LinkedWork,
    ComplianceOperationsReviewUserReference DispositionActor,
    Guid? ActorOrganizationId,
    string? AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    DateTime? DispositionAtUtc,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsScheduledReviewEventDetail(
    Guid Id,
    Guid? ScheduledReviewItemId,
    string EventType,
    ComplianceOperationsReviewUserReference ActorUser,
    Guid? ActorOrganizationId,
    string? AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    string? Reason,
    string DetailsJson,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsScheduledReviewDetailResponse(
    ComplianceOperationsScheduledReviewListItem Overview,
    Guid ReviewScheduleId,
    Guid ScheduleVersionId,
    Guid? ReviewTemplateId,
    Guid? TemplateVersionId,
    string OccurrenceKey,
    string ReminderOffsetsDaysJson,
    int? EscalateDaysPastDue,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    ComplianceOperationsReviewUserReference AttestationActor,
    Guid? AttestedActorOrganizationId,
    string? AttestedAccessPath,
    string? AttestedDesignation,
    Guid? AttestedAccessGrantId,
    DateTime? AttestedAtUtc,
    int? AttestationSnapshotSchemaVersion,
    string? AttestationSnapshotFingerprint,
    string? AttestationJson,
    IReadOnlyList<ComplianceOperationsScheduledReviewRecipientDetail>
        Recipients,
    IReadOnlyList<ComplianceOperationsScheduledReviewItemDetail> Items,
    IReadOnlyList<ComplianceOperationsScheduledReviewEventDetail> Events);

public sealed class ComplianceOperationsScheduledReviewsReadService
{
    private static readonly string[] Statuses =
    [
        ComplianceOperationsScheduledReviewStatuses.Pending,
        ComplianceOperationsScheduledReviewStatuses.InProgress,
        ComplianceOperationsScheduledReviewStatuses.Completed,
        ComplianceOperationsScheduledReviewStatuses.Cancelled
    ];

    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "friendlynumber",
                "status",
                "scope",
                "scheduled",
                "due",
                "updated"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsScheduledReviewsListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid currentUserId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsScheduledReviewsListQuery query,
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

        var authorizedSubjects =
            ComplianceOperationsReviewsReadSupport
                .AuthorizedSubjects(
                    permissions,
                    P.ScheduledReviews.View);

        var authorizedSet =
            authorizedSubjects.ToHashSet(
                StringComparer.Ordinal);

        var normalized =
            Normalize(
                query,
                authorizedSet);

        var now =
            DateTime.UtcNow;

        var authorizedQuery =
            db
                .Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        authorizedSubjects.Contains(
                            value.ScopeKey));

        var summary =
            new ComplianceOperationsScheduledReviewsSummary(
                await authorizedQuery.CountAsync(
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsScheduledReviewStatuses.Pending,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsScheduledReviewStatuses.InProgress,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsScheduledReviewStatuses.Completed,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        value.Status ==
                            ComplianceOperationsScheduledReviewStatuses.Cancelled,
                    cancellationToken),
                await authorizedQuery.CountAsync(
                    value =>
                        (
                            value.Status ==
                                ComplianceOperationsScheduledReviewStatuses.Pending ||
                            value.Status ==
                                ComplianceOperationsScheduledReviewStatuses.InProgress
                        ) &&
                        value.DueAtUtc <
                            now,
                    cancellationToken),
                currentUserId == Guid.Empty
                    ? 0
                    : await authorizedQuery.CountAsync(
                        value =>
                            value.AssignedReviewerUserId ==
                                currentUserId,
                        cancellationToken));

        var filtered =
            authorizedQuery;

        if (normalized.Search is not null)
        {
            var search =
                normalized.Search;

            filtered =
                filtered.Where(
                    value =>
                        value.FriendlyNumber
                            .ToLower()
                            .Contains(search) ||
                        value.Title
                            .ToLower()
                            .Contains(search) ||
                        value.OccurrenceKey
                            .ToLower()
                            .Contains(search));
        }

        if (normalized.Statuses.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.Statuses.Contains(
                            value.Status));
        }

        if (normalized.ScopeKeys.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.ScopeKeys.Contains(
                            value.ScopeKey));
        }

        if (normalized.AssignedToMeOnly)
        {
            if (currentUserId == Guid.Empty)
            {
                throw ComplianceOperationsReviewsReadSupport.Error(
                    401,
                    "compliance.scheduled_reviews.current_user_required",
                    "An active user identity is required for the assigned-to-me filter.");
            }

            filtered =
                filtered.Where(
                    value =>
                        value.AssignedReviewerUserId ==
                            currentUserId);
        }

        if (normalized.OverdueOnly)
        {
            filtered =
                filtered.Where(
                    value =>
                        (
                            value.Status ==
                                ComplianceOperationsScheduledReviewStatuses.Pending ||
                            value.Status ==
                                ComplianceOperationsScheduledReviewStatuses.InProgress
                        ) &&
                        value.DueAtUtc <
                            now);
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
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.scheduled_reviews.page_invalid",
                "Scheduled Review page offset exceeds the supported range.");
        }

        var rows =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        var reviewIds =
            rows
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var itemCounts =
            reviewIds.Length == 0
                ? Array.Empty<ScheduledItemCountSeed>()
                : (
                    await db
                        .Set<ComplianceScheduledReviewItem>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                reviewIds.Contains(
                                    value.ScheduledReviewId))
                        .Select(
                            value =>
                                new
                                {
                                    value.ScheduledReviewId,
                                    value.Disposition
                                })
                        .ToArrayAsync(
                            cancellationToken)
                )
                .GroupBy(
                    value =>
                        value.ScheduledReviewId)
                .Select(
                    group =>
                        new ScheduledItemCountSeed(
                            group.Key,
                            group.Count(
                                value =>
                                    value.Disposition ==
                                        ComplianceOperationsScheduledReviewItemDispositions.Pending),
                            group.Count(
                                value =>
                                    value.Disposition ==
                                        ComplianceOperationsScheduledReviewItemDispositions.Approved),
                            group.Count(
                                value =>
                                    value.Disposition ==
                                        ComplianceOperationsScheduledReviewItemDispositions.Exception)))
                .ToArray();

        var countMap =
            itemCounts.ToDictionary(
                value =>
                    value.ScheduledReviewId);

        var canViewUsers =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View);

        var users =
            await ComplianceOperationsReviewsReadSupport
                .LoadUsersAsync(
                    db,
                    targetOrganizationId,
                    canViewUsers,
                    rows.Select(
                        value =>
                            value.AssignedReviewerUserId),
                    cancellationToken);

        var items =
            rows
                .Select(
                    value =>
                    {
                        countMap.TryGetValue(
                            value.Id,
                            out var counts);

                        return ProjectListItem(
                            value,
                            currentUserId,
                            permissions,
                            canViewUsers,
                            users,
                            counts);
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

    internal static ComplianceOperationsScheduledReviewListItem
        ProjectListItem(
            ComplianceScheduledReview value,
            Guid currentUserId,
            IReadOnlySet<string> permissions,
            bool canViewUsers,
            IReadOnlyDictionary<Guid, ComplianceUser> users,
            ScheduledItemCountSeed? counts)
    {
        return new(
            value.Id,
            value.FriendlyNumber,
            value.Title,
            value.ScopeKey,
            value.ResponsibilityArea,
            value.Status,
            ComplianceOperationsReviewsReadSupport
                .UserReference(
                    canViewUsers,
                    value.AssignedReviewerUserId,
                    users),
            currentUserId != Guid.Empty &&
            value.AssignedReviewerUserId ==
                currentUserId,
            value.ScheduledForUtc,
            value.DueAtUtc,
            value.GeneratedAtUtc,
            counts?.Pending ?? 0,
            counts?.Approved ?? 0,
            counts?.Exception ?? 0,
            value.AttestedAtUtc,
            value.UpdatedAtUtc,
            value.ConcurrencyToken,
            Capabilities(
                permissions,
                value.ScopeKey));
    }

    internal static ComplianceOperationsScheduledReviewCapabilities
        Capabilities(
            IReadOnlySet<string> permissions,
            string scopeKey) =>
        new(
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.Export,
                    scopeKey),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.Execute,
                    scopeKey),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.BulkApprove,
                    scopeKey),
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.Attest,
                    scopeKey));

    internal static void RequireView(
        IReadOnlySet<string> permissions)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ScheduledReviews.View))
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                403,
                "compliance.scheduled_reviews.permission_denied",
                "Scheduled Review view permission is required.");
        }
    }

    private static NormalizedQuery Normalize(
        ComplianceOperationsScheduledReviewsListQuery query,
        IReadOnlySet<string> authorizedSubjects)
    {
        if (query.Page < 1)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.scheduled_reviews.page_invalid",
                "Scheduled Review page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.scheduled_reviews.page_size_invalid",
                "Scheduled Review pageSize must be between 1 and 200.");
        }

        var sort =
            ComplianceOperationsReviewsReadSupport
                .Optional(
                    query.Sort,
                    50,
                    "compliance.scheduled_reviews.sort_invalid",
                    "Scheduled Review sort")?
                .ToLowerInvariant() ??
            "due";

        if (!SortFields.Contains(sort))
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.scheduled_reviews.sort_invalid",
                "Scheduled Review sort field is invalid.");
        }

        var direction =
            ComplianceOperationsReviewsReadSupport
                .Optional(
                    query.Direction,
                    10,
                    "compliance.scheduled_reviews.direction_invalid",
                    "Scheduled Review sort direction")?
                .ToLowerInvariant() ??
            "asc";

        if (
            direction is not
                "asc" and not
                "desc")
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.scheduled_reviews.direction_invalid",
                "Scheduled Review sort direction must be asc or desc.");
        }

        return new(
            ComplianceOperationsReviewsReadSupport
                .Optional(
                    query.Search,
                    200,
                    "compliance.scheduled_reviews.search_invalid",
                    "Scheduled Review search")?
                .ToLowerInvariant(),
            ComplianceOperationsReviewsReadSupport
                .NormalizeValues(
                    query.Statuses,
                    Statuses,
                    "compliance.scheduled_reviews.status_invalid",
                    "Scheduled Review status"),
            ComplianceOperationsReviewsReadSupport
                .NormalizeSubjectFilter(
                    query.ScopeKeys,
                    authorizedSubjects,
                    "compliance.scheduled_reviews.scope_invalid",
                    "compliance.scheduled_reviews.scope_denied",
                    "Scheduled Review scope"),
            query.AssignedToMeOnly,
            query.OverdueOnly,
            query.Page,
            query.PageSize,
            sort,
            direction);
    }

    private static IOrderedQueryable<ComplianceScheduledReview>
        ApplySort(
            IQueryable<ComplianceScheduledReview> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "friendlynumber" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.FriendlyNumber)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "friendlynumber" =>
                query
                    .OrderBy(
                        value =>
                            value.FriendlyNumber)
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
                            value.DueAtUtc),

            "status" =>
                query
                    .OrderBy(
                        value =>
                            value.Status)
                    .ThenBy(
                        value =>
                            value.DueAtUtc),

            "scope" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.ScopeKey)
                    .ThenByDescending(
                        value =>
                            value.DueAtUtc),

            "scope" =>
                query
                    .OrderBy(
                        value =>
                            value.ScopeKey)
                    .ThenBy(
                        value =>
                            value.DueAtUtc),

            "scheduled" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.ScheduledForUtc)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "scheduled" =>
                query
                    .OrderBy(
                        value =>
                            value.ScheduledForUtc)
                    .ThenBy(
                        value =>
                            value.Id),

            "updated" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "updated" =>
                query
                    .OrderBy(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenBy(
                        value =>
                            value.Id),

            "due" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.DueAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id),

            _ =>
                query
                    .OrderBy(
                        value =>
                            value.DueAtUtc)
                    .ThenBy(
                        value =>
                            value.Id)
        };
    }

    internal sealed record ScheduledItemCountSeed(
        Guid ScheduledReviewId,
        int Pending,
        int Approved,
        int Exception);

    private sealed record NormalizedQuery(
        string? Search,
        string[] Statuses,
        string[] ScopeKeys,
        bool AssignedToMeOnly,
        bool OverdueOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}

public sealed class ComplianceOperationsScheduledReviewDetailReadService
{
    public async Task<ComplianceOperationsScheduledReviewDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid currentUserId,
            Guid scheduledReviewId,
            IEnumerable<string> effectivePermissions,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(effectivePermissions);

        if (
            targetOrganizationId == Guid.Empty ||
            scheduledReviewId == Guid.Empty)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                400,
                "compliance.scheduled_reviews.id_invalid",
                "Valid target and Scheduled Review identifiers are required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        ComplianceOperationsScheduledReviewsReadService
            .RequireView(
                permissions);

        var review =
            await db
                .Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            scheduledReviewId,
                    cancellationToken);

        if (review is null)
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                404,
                "compliance.scheduled_reviews.not_found",
                "The requested Scheduled Review was not found.");
        }

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    review.ScopeKey))
        {
            throw ComplianceOperationsReviewsReadSupport.Error(
                403,
                "compliance.scheduled_reviews.subject_denied",
                "The active security context is not authorized for the Scheduled Review subject area.");
        }

        var items =
            await db
                .Set<ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ScheduledReviewId ==
                            scheduledReviewId)
                .OrderBy(
                    value =>
                        value.SubjectKind)
                .ThenBy(
                    value =>
                        value.SubjectObjectId)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var recipients =
            await db
                .Set<ComplianceScheduledReviewRecipient>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ScheduledReviewId ==
                            scheduledReviewId)
                .OrderBy(
                    value =>
                        value.PrincipalKind)
                .ThenBy(
                    value =>
                        value.PrincipalId)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var events =
            await db
                .Set<ComplianceScheduledReviewEvent>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ScheduledReviewId ==
                            scheduledReviewId)
                .OrderByDescending(
                    value =>
                        value.OccurredAtUtc)
                .ThenByDescending(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var canViewUsers =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Users.View);

        var users =
            await ComplianceOperationsReviewsReadSupport
                .LoadUsersAsync(
                    db,
                    targetOrganizationId,
                    canViewUsers,
                    new Guid?[]
                    {
                        review.AssignedReviewerUserId,
                        review.AttestedByUserId
                    }
                    .Concat(
                        items.Select(
                            value =>
                                value.DispositionByUserId))
                    .Concat(
                        events.Select(
                            value =>
                                value.UserId)),
                    cancellationToken);

        var counts =
            new ComplianceOperationsScheduledReviewsReadService
                .ScheduledItemCountSeed(
                    review.Id,
                    items.Count(
                        value =>
                            value.Disposition ==
                                ComplianceOperationsScheduledReviewItemDispositions.Pending),
                    items.Count(
                        value =>
                            value.Disposition ==
                                ComplianceOperationsScheduledReviewItemDispositions.Approved),
                    items.Count(
                        value =>
                            value.Disposition ==
                                ComplianceOperationsScheduledReviewItemDispositions.Exception));

        var overview =
            ComplianceOperationsScheduledReviewsReadService
                .ProjectListItem(
                    review,
                    currentUserId,
                    permissions,
                    canViewUsers,
                    users,
                    counts);

        var itemDetails =
            items
                .Select(
                    value =>
                        new ComplianceOperationsScheduledReviewItemDetail(
                            value.Id,
                            value.ScopeKey,
                            value.SubjectKind,
                            value.SubjectObjectId,
                            value.SourceVersion,
                            value.SourceConcurrencyToken,
                            value.SnapshotSchemaVersion,
                            value.SnapshotFingerprint,
                            value.SnapshotJson,
                            value.Disposition,
                            value.DispositionReason,
                            value.DispositionDetailsJson,
                            ComplianceOperationsReviewsReadSupport
                                .LinkedWork(
                                    permissions,
                                    value.LinkedWorkKind,
                                    value.LinkedWorkId),
                            ComplianceOperationsReviewsReadSupport
                                .UserReference(
                                    canViewUsers,
                                    value.DispositionByUserId,
                                    users),
                            value.ActorOrganizationId,
                            value.AccessPath,
                            value.Designation,
                            value.AccessGrantId,
                            value.DispositionAtUtc,
                            value.ConcurrencyToken,
                            value.CreatedAtUtc,
                            value.UpdatedAtUtc))
                .ToArray();

        var recipientDetails =
            recipients
                .Select(
                    value =>
                        new ComplianceOperationsScheduledReviewRecipientDetail(
                            value.Id,
                            value.PrincipalKind,
                            value.PrincipalOrganizationId,
                            string.Equals(
                                value.PrincipalKind,
                                "User",
                                StringComparison.Ordinal) &&
                            !canViewUsers
                                ? null
                                : value.PrincipalId,
                            value.ResolutionSource,
                            value.CreatedAtUtc))
                .ToArray();

        var eventDetails =
            events
                .Select(
                    value =>
                        new ComplianceOperationsScheduledReviewEventDetail(
                            value.Id,
                            value.ScheduledReviewItemId,
                            value.EventType,
                            ComplianceOperationsReviewsReadSupport
                                .UserReference(
                                    canViewUsers,
                                    value.UserId,
                                    users),
                            value.ActorOrganizationId,
                            value.AccessPath,
                            value.Designation,
                            value.AccessGrantId,
                            value.Reason,
                            value.DetailsJson,
                            value.OccurredAtUtc))
                .ToArray();

        return new(
            overview,
            review.ReviewScheduleId,
            review.ScheduleVersionId,
            review.ReviewTemplateId,
            review.TemplateVersionId,
            review.OccurrenceKey,
            review.ReminderOffsetsDaysJson,
            review.EscalateDaysPastDue,
            review.StartedAtUtc,
            review.CompletedAtUtc,
            ComplianceOperationsReviewsReadSupport
                .UserReference(
                    canViewUsers,
                    review.AttestedByUserId,
                    users),
            review.AttestedActorOrganizationId,
            review.AttestedAccessPath,
            review.AttestedDesignation,
            review.AttestedAccessGrantId,
            review.AttestedAtUtc,
            review.AttestationSnapshotSchemaVersion,
            review.AttestationSnapshotFingerprint,
            review.AttestationJson,
            recipientDetails,
            itemDetails,
            eventDetails);
    }
}