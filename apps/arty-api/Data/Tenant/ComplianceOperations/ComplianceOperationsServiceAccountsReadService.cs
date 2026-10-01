using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsServiceAccountsListQuery(
    string? Search = null,
    string? DetectionStatuses = null,
    string? Subtypes = null,
    bool IncludeInactive = false,
    bool PrivilegedOnly = false,
    bool PendingReviewOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null,
    bool InactiveOnly = false);

public sealed record ComplianceOperationsServiceAccountsSummary(
    int TotalProfiles,
    int ConfirmedServiceAccounts,
    int CandidateServiceAccounts,
    int NotServiceAccountUsers,
    int InactiveProfiles,
    int? PrivilegedServiceAccounts,
    int? PendingReviewProfiles);

public sealed record ComplianceOperationsServiceAccountListItem(
    Guid ProfileId,
    Guid ComplianceUserId,
    string DisplayName,
    string? UserPrincipalName,
    string? Email,
    string UserStatus,
    bool UserDeleted,
    string DetectionStatus,
    bool IsActive,
    string? Subtype,
    int CandidateSignalCount,
    bool? IsPrivileged,
    int? PrivilegedRoleCount,
    int? PendingReviewCount,
    DateTime? LastReviewedAtUtc,
    DateTime? NextReviewAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsServiceAccountsListResponse(
    ComplianceOperationsServiceAccountsSummary Summary,
    IReadOnlyList<ComplianceOperationsServiceAccountListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record ComplianceOperationsServiceAccountOwnerReference(
    bool Visible,
    Guid? UserId,
    bool? CanonicalUserAvailable,
    string? DisplayName,
    string? UserPrincipalName);

public sealed record ComplianceOperationsServiceAccountPrivilegedDetail(
    Guid AssignmentId,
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
    DateTime? ExpirationUtc);

public sealed record ComplianceOperationsServiceAccountChangeDetail(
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

public sealed record ComplianceOperationsServiceAccountScheduledReviewDetail(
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

public sealed record ComplianceOperationsServiceAccountLinkedWorkReference(
    string Kind,
    Guid Id,
    string AssociationSource,
    Guid AssociationSourceId);

public sealed record ComplianceOperationsServiceAccountClassificationHistoryDetail(
    Guid Id,
    string? PreviousDetectionStatus,
    string DetectionStatus,
    string? PreviousSubtype,
    string? Subtype,
    string? Reason,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsServiceAccountGovernanceHistoryDetail(
    Guid Id,
    string BeforeSnapshotJson,
    string AfterSnapshotJson,
    string? Reason,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsServiceAccountSourceDetail(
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

public sealed record ComplianceOperationsServiceAccountDetectionSignalDetail(
    string SignalKey,
    string DisplayName,
    bool Enabled,
    bool Observed,
    string State);

public sealed record ComplianceOperationsServiceAccountDetailResponse(
    Guid ProfileId,
    Guid ComplianceUserId,
    string DisplayName,
    string? UserPrincipalName,
    string? Email,
    string UserStatus,
    bool UserDeleted,
    string DetectionStatus,
    bool IsActive,
    string? Subtype,
    IReadOnlyList<string> CandidateSignals,
    string? Purpose,
    ComplianceOperationsServiceAccountOwnerReference BusinessOwner,
    ComplianceOperationsServiceAccountOwnerReference TechnicalOwner,
    string? AssociatedApplicationService,
    bool? InteractiveSignInAllowed,
    string? ExpectedPrivilegeLevel,
    IReadOnlyList<string> ExpectedSystems,
    DateTime? ExpirationOrReviewDateUtc,
    string? ReviewCadence,
    string? Notes,
    string? ExceptionJustification,
    DateTime? ConfirmedAtUtc,
    Guid? ConfirmedByUserId,
    DateTime? NotServiceAccountAtUtc,
    Guid? NotServiceAccountByUserId,
    DateTime? LastReviewedAtUtc,
    DateTime? NextReviewAtUtc,
    Guid ConcurrencyToken,
    DateTime UpdatedAtUtc,
    IReadOnlyList<ComplianceOperationsServiceAccountPrivilegedDetail>?
        PrivilegedAccess,
    IReadOnlyList<ComplianceOperationsServiceAccountChangeDetail>? Changes,
    IReadOnlyList<ComplianceOperationsServiceAccountScheduledReviewDetail>?
        Reviews,
    IReadOnlyList<ComplianceOperationsServiceAccountLinkedWorkReference>
        LinkedWork,
    IReadOnlyList<ComplianceOperationsServiceAccountClassificationHistoryDetail>
        ClassificationHistory,
    IReadOnlyList<ComplianceOperationsServiceAccountGovernanceHistoryDetail>
        GovernanceHistory,
    IReadOnlyList<ComplianceOperationsServiceAccountSourceDetail>?
        SourceDetails)
{
    public IReadOnlyList<
        ComplianceOperationsServiceAccountDetectionSignalDetail>
        DetectionSignals { get; init; } =
            [];
    public DateTime? ReviewAnchorUtc { get; init; }
    public DateTime? GovernanceExpiresAtUtc { get; init; }
    public ComplianceServiceAccountReviewPolicyProjection? ReviewPolicy { get; init; }
}

public sealed class ComplianceOperationsServiceAccountsSoftwareReadException
    : Exception
{
    public ComplianceOperationsServiceAccountsSoftwareReadException(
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

public sealed class ComplianceOperationsServiceAccountsReadService
{
    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "name",
                "status",
                "subtype",
                "lastreviewed",
                "nextreview",
                "updated"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsServiceAccountsListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsServiceAccountsListQuery query,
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
                    ComplianceOperationsChangeCategories
                        .ServiceAccounts);

        if (
            normalized.PrivilegedOnly &&
            !canViewPrivileged)
        {
            throw Error(
                403,
                "compliance.service_accounts.privileged_filter_denied",
                "Filtering Service Accounts by privileged access requires Privileged Access view permission.");
        }

        if (
            normalized.PendingReviewOnly &&
            !canViewChanges)
        {
            throw Error(
                403,
                "compliance.service_accounts.pending_review_filter_denied",
                "Filtering Service Accounts by pending Change Review requires authorized Service Account Change Review visibility.");
        }

        var summary =
            await ProjectSummaryAsync(
                db,
                targetOrganizationId,
                canViewPrivileged,
                canViewChanges,
                cancellationToken);

        var baseQuery =
            from profile in
                db.Set<ComplianceServiceAccountProfile>()
                    .AsNoTracking()
            join user in
                db.Set<ComplianceUser>()
                    .AsNoTracking()
                on new
                {
                    profile.TargetOrganizationId,
                    Id =
                        profile.ComplianceUserId
                }
                equals new
                {
                    user.TargetOrganizationId,
                    Id =
                        user.Id
                }
            where
                profile.TargetOrganizationId ==
                    targetOrganizationId
            select new ServiceAccountSeed
                {
                    ProfileId =
                        profile.Id,

                    ComplianceUserId =
                        profile.ComplianceUserId,

                    DisplayName =
                        user.DisplayName,

                    UserPrincipalName =
                        user.UserPrincipalName,

                    Email =
                        user.Email,

                    UserStatus =
                        user.Status,

                    UserDeleted =
                        user.IsDeleted,

                    DetectionStatus =
                        profile.DetectionStatus,

                    CandidateSignalsJson =
                        profile.CandidateSignalsJson,

                    IsActive =
                        profile.IsActive,

                    Subtype =
                        profile.Subtype,

                    LastReviewedAtUtc =
                        profile.LastReviewedAtUtc,

                    NextReviewAtUtc =
                        profile.NextReviewAtUtc,

                    UpdatedAtUtc =
                        profile.UpdatedAtUtc
                };

        if (normalized.InactiveOnly)
        {
            baseQuery =
                baseQuery.Where(
                    value =>
                        !value.IsActive);
        }
        else if (!normalized.IncludeInactive)
        {
            /*
             * Human NotServiceAccount decisions remain durable records
             * but are never part of the default active Service Account
             * inventory, including pre-R33.B rows that may still carry
             * the historical IsActive=true value.
             */
            baseQuery =
                baseQuery.Where(
                    value =>
                        value.IsActive &&
                        value.DetectionStatus !=
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .NotServiceAccount &&
                        value.DetectionStatus !=
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .LegacyExcluded);
        }

        if (normalized.Search is not null)
        {
            var search =
                normalized.Search;

            baseQuery =
                baseQuery.Where(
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
                            value.Subtype != null &&
                            value.Subtype
                                .ToLower()
                                .Contains(search)
                        ));
        }

        if (normalized.StoredDetectionStatuses.Length > 0)
        {
            baseQuery =
                baseQuery.Where(
                    value =>
                        normalized.StoredDetectionStatuses.Contains(
                            value.DetectionStatus));
        }

        if (normalized.Subtypes.Length > 0)
        {
            baseQuery =
                baseQuery.Where(
                    value =>
                        value.Subtype != null &&
                        normalized.Subtypes.Contains(
                            value.Subtype));
        }

        if (normalized.PrivilegedOnly)
        {
            var privilegedUserIds =
                db.Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.IsCurrent)
                    .Select(
                        value =>
                            value.ComplianceUserId)
                    .Distinct();

            baseQuery =
                baseQuery.Where(
                    value =>
                        privilegedUserIds.Contains(
                            value.ComplianceUserId));
        }

        if (normalized.PendingReviewOnly)
        {
            var pendingUserIds =
                db.Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories
                                    .ServiceAccounts &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending)
                    .Select(
                        value =>
                            value.SubjectObjectId)
                    .Distinct();

            baseQuery =
                baseQuery.Where(
                    value =>
                        pendingUserIds.Contains(
                            value.ComplianceUserId));
        }

        var totalCount =
            await baseQuery.CountAsync(
                cancellationToken);

        var ordered =
            ApplySort(
                baseQuery,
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
                "compliance.service_accounts.page_invalid",
                "Service Account page offset exceeds the supported range.");
        }

        var pageRows =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        if (pageRows.Length == 0)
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
            pageRows
                .Select(
                    value =>
                        value.ComplianceUserId)
                .Distinct()
                .ToArray();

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
                    value =>
                        value.Key,
                    value =>
                        value.Count());
        }

        Dictionary<Guid, int>? pendingReviewCounts =
            null;

        if (canViewChanges)
        {
            pendingReviewCounts =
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
                                        .ServiceAccounts &&
                                value.Status ==
                                    ComplianceOperationsChangeReviewStatuses
                                        .Pending &&
                                userIds.Contains(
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
            pageRows
                .Select(
                    value =>
                    {
                        var count =
                            privilegedCounts is not null &&
                            privilegedCounts.TryGetValue(
                                value.ComplianceUserId,
                                out var roleCount)
                                ? roleCount
                                : 0;

                        var pendingReviewCount =
                            pendingReviewCounts is not null &&
                            pendingReviewCounts.TryGetValue(
                                value.ComplianceUserId,
                                out var reviewCount)
                                ? reviewCount
                                : 0;

                        return new
                            ComplianceOperationsServiceAccountListItem(
                                value.ProfileId,
                                value.ComplianceUserId,
                                value.DisplayName,
                                value.UserPrincipalName,
                                value.Email,
                                value.UserStatus,
                                value.UserDeleted,
                                NormalizeStatus(
                                    value.DetectionStatus),
                                value.IsActive,
                                value.Subtype,
                                ParseStringArray(
                                    value.CandidateSignalsJson,
                                    "compliance.service_accounts.signals_invalid")
                                    .Length,
                                canViewPrivileged
                                    ? count > 0
                                    : null,
                                canViewPrivileged
                                    ? count
                                    : null,
                                canViewChanges
                                    ? pendingReviewCount
                                    : null,
                                value.LastReviewedAtUtc,
                                value.NextReviewAtUtc,
                                value.UpdatedAtUtc);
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
        ComplianceOperationsServiceAccountsSummary>
        ProjectSummaryAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            bool canViewPrivileged,
            bool canViewChanges,
            CancellationToken cancellationToken)
    {
        var profiles =
            db.Set<ComplianceServiceAccountProfile>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId);

        var total =
            await profiles.CountAsync(
                cancellationToken);

        var confirmed =
            await profiles.CountAsync(
                value =>
                    value.IsActive &&
                    value.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .Confirmed,
                cancellationToken);

        var candidates =
            await profiles.CountAsync(
                value =>
                    value.IsActive &&
                    (
                        value.DetectionStatus ==
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .Possible ||
                        value.DetectionStatus ==
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .Likely ||
                        value.DetectionStatus ==
                            ComplianceOperationsServiceAccountDetectionStatuses
                                .LegacyCandidate
                    ),
                cancellationToken);

        var notService =
            await profiles.CountAsync(
                value =>
                    value.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .NotServiceAccount ||
                    value.DetectionStatus ==
                        ComplianceOperationsServiceAccountDetectionStatuses
                            .LegacyExcluded,
                cancellationToken);

        var inactive =
            await profiles.CountAsync(
                value =>
                    !value.IsActive,
                cancellationToken);

        int? privileged =
            null;

        if (canViewPrivileged)
        {
            var privilegedUserIds =
                await db
                    .Set<CompliancePrivilegedAssignment>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.IsCurrent)
                    .Select(
                        value =>
                            value.ComplianceUserId)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken);

            privileged =
                await profiles.CountAsync(
                    value =>
                        value.IsActive &&
                        privilegedUserIds.Contains(
                            value.ComplianceUserId),
                    cancellationToken);
        }

        int? pending =
            null;

        if (canViewChanges)
        {
            var profileUserIds =
                await profiles
                    .Select(
                        value =>
                            value.ComplianceUserId)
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
                                    .ServiceAccounts &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending &&
                            profileUserIds.Contains(
                                value.SubjectObjectId))
                    .Select(
                        value =>
                            value.SubjectObjectId)
                    .Distinct()
                    .CountAsync(
                        cancellationToken);
        }

        return new(
            total,
            confirmed,
            candidates,
            notService,
            inactive,
            privileged,
            pending);
    }

    private static IOrderedQueryable<ServiceAccountSeed>
        ApplySort(
            IQueryable<ServiceAccountSeed> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "status" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.DetectionStatus)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.ProfileId),

            "status" =>
                query
                    .OrderBy(
                        value =>
                            value.DetectionStatus)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.ProfileId),

            "subtype" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.Subtype)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.ProfileId),

            "subtype" =>
                query
                    .OrderBy(
                        value =>
                            value.Subtype)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.ProfileId),

            "lastreviewed" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.LastReviewedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DisplayName),

            "lastreviewed" =>
                query
                    .OrderBy(
                        value =>
                            value.LastReviewedAtUtc)
                    .ThenBy(
                        value =>
                            value.DisplayName),

            "nextreview" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.NextReviewAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DisplayName),

            "nextreview" =>
                query
                    .OrderBy(
                        value =>
                            value.NextReviewAtUtc)
                    .ThenBy(
                        value =>
                            value.DisplayName),

            "updated" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DisplayName),

            "updated" =>
                query
                    .OrderBy(
                        value =>
                            value.UpdatedAtUtc)
                    .ThenBy(
                        value =>
                            value.DisplayName),

            "name" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.ProfileId),

            _ =>
                query
                    .OrderBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.ProfileId)
        };
    }

    private static NormalizedQuery Normalize(
        ComplianceOperationsServiceAccountsListQuery query)
    {
        if (query.Page < 1)
        {
            throw Error(
                400,
                "compliance.service_accounts.page_invalid",
                "Service Account page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Error(
                400,
                "compliance.service_accounts.page_size_invalid",
                "Service Account pageSize must be between 1 and 200.");
        }

        var canonicalStatuses =
            CanonicalStatuses(
                query.DetectionStatuses);

        var storedStatuses =
            canonicalStatuses
                .SelectMany(
                    value =>
                        value switch
                        {
                            var candidate
                                when candidate ==
                                    ComplianceOperationsServiceAccountDetectionStatuses
                                        .Likely =>
                                new[]
                                {
                                    ComplianceOperationsServiceAccountDetectionStatuses
                                        .Likely,
                                    ComplianceOperationsServiceAccountDetectionStatuses
                                        .LegacyCandidate
                                },

                            var excluded
                                when excluded ==
                                    ComplianceOperationsServiceAccountDetectionStatuses
                                        .NotServiceAccount =>
                                new[]
                                {
                                    ComplianceOperationsServiceAccountDetectionStatuses
                                        .NotServiceAccount,
                                    ComplianceOperationsServiceAccountDetectionStatuses
                                        .LegacyExcluded
                                },

                            _ =>
                                new[]
                                {
                                    value
                                }
                        })
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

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
                "compliance.service_accounts.sort_invalid",
                "Service Account sort field is invalid.");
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
                "compliance.service_accounts.direction_invalid",
                "Service Account sort direction must be asc or desc.");
        }

        return new(
            Optional(
                query.Search,
                200)?
                .ToLowerInvariant(),
            canonicalStatuses,
            storedStatuses,
            CanonicalSubtypes(
                query.Subtypes),
            query.IncludeInactive,
            query.PrivilegedOnly,
            query.PendingReviewOnly,
            query.InactiveOnly,
            query.Page,
            query.PageSize,
            sort,
            direction);
    }

    private static string[] CanonicalStatuses(
        string? value)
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
            var accepted =
                ComplianceOperationsServiceAccountDetectionStatuses
                    .AcceptedFilterValues
                    .FirstOrDefault(
                        candidate =>
                            string.Equals(
                                candidate,
                                item,
                                StringComparison.OrdinalIgnoreCase));

            if (accepted is null)
            {
                throw Error(
                    400,
                    "compliance.service_accounts.detection_status_invalid",
                    $"Unsupported Service Account detection status '{item}'.");
            }

            result.Add(
                NormalizeStatus(
                    accepted));
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string[] CanonicalSubtypes(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var allowed =
            ComplianceOperationsServiceAccountSubtypes
                .Values
                .Concat(
                    new[]
                    {
                        ComplianceOperationsServiceAccountSubtypes
                            .LegacyUnspecified
                    })
                .ToArray();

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
                    "compliance.service_accounts.subtype_invalid",
                    $"Unsupported Service Account subtype '{item}'.");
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
                "compliance.service_accounts.value_too_long",
                "A Service Account query value exceeds the supported length.");
        }

        return normalized;
    }

    internal static string NormalizeStatus(
        string value)
    {
        try
        {
            return ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    value);
        }
        catch (ArgumentException)
        {
            throw Error(
                409,
                "compliance.service_accounts.persisted_status_invalid",
                "A persisted Service Account detection status is invalid.");
        }
    }

    internal static string[] ParseStringArray(
        string value,
        string code)
    {
        try
        {
            return
                JsonSerializer.Deserialize<string[]>(
                    value)
                ??
                [];
        }
        catch (JsonException)
        {
            throw Error(
                409,
                code,
                "Persisted Service Account JSON data is invalid.");
        }
    }

    internal static void RequireView(
        IReadOnlySet<string> permissions)
    {
        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ServiceAccounts.View))
        {
            throw Error(
                403,
                "compliance.service_accounts.permission_denied",
                "Service Account view permission is required.");
        }
    }

    internal static ComplianceOperationsServiceAccountsSoftwareReadException
        Error(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);

    /*
     * STEP240M_SERVICE_ACCOUNT_RELATIONAL_PROJECTION
     *
     * Member initialization is intentionally used so EF Core
     * relational providers can translate downstream filters,
     * counts, sorting and paging completely in PostgreSQL.
     * Client-side query evaluation is not permitted here.
     */
    private sealed class ServiceAccountSeed
    {
        public Guid ProfileId { get; init; }

        public Guid ComplianceUserId { get; init; }

        public string DisplayName { get; init; } =
            string.Empty;

        public string? UserPrincipalName { get; init; }

        public string? Email { get; init; }

        public string UserStatus { get; init; } =
            string.Empty;

        public bool UserDeleted { get; init; }

        public string DetectionStatus { get; init; } =
            string.Empty;

        public string CandidateSignalsJson { get; init; } =
            "[]";

        public bool IsActive { get; init; }

        public string? Subtype { get; init; }

        public DateTime? LastReviewedAtUtc { get; init; }

        public DateTime? NextReviewAtUtc { get; init; }

        public DateTime UpdatedAtUtc { get; init; }
    }
    private sealed record NormalizedQuery(
        string? Search,
        string[] DetectionStatuses,
        string[] StoredDetectionStatuses,
        string[] Subtypes,
        bool IncludeInactive,
        bool PrivilegedOnly,
        bool PendingReviewOnly,
        bool InactiveOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}

public sealed class ComplianceOperationsServiceAccountDetailReadService
{
    public async Task<ComplianceOperationsServiceAccountDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid profileId,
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

        if (profileId == Guid.Empty)
        {
            throw ComplianceOperationsServiceAccountsReadService.Error(
                400,
                "compliance.service_accounts.profile_id_invalid",
                "A valid Service Account profile identifier is required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        ComplianceOperationsServiceAccountsReadService
            .RequireView(
                permissions);

        var profile =
            await db
                .Set<ComplianceServiceAccountProfile>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            profileId,
                    cancellationToken);

        if (profile is null)
        {
            throw ComplianceOperationsServiceAccountsReadService.Error(
                404,
                "compliance.service_accounts.not_found",
                "The requested Service Account profile was not found.");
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
                            profile.ComplianceUserId,
                    cancellationToken);

        if (user is null)
        {
            throw ComplianceOperationsServiceAccountsReadService.Error(
                409,
                "compliance.service_accounts.canonical_user_missing",
                "The Service Account profile no longer resolves to its canonical User.");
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

        var canViewGroups =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Groups.View);

        var canViewSourceDetails =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.ServiceAccounts.ViewSourceDetails);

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
                        .ServiceAccounts);

        var canViewReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories
                        .ServiceAccounts);

        var ownerMap =
            new Dictionary<Guid, ComplianceUser>();

        if (canViewUsers)
        {
            var ownerIds =
                new[]
                {
                    profile.BusinessOwnerUserId,
                    profile.TechnicalOwnerUserId
                }
                .Where(
                    value =>
                        value.HasValue)
                .Select(
                    value =>
                        value!.Value)
                .Distinct()
                .ToArray();

            if (ownerIds.Length > 0)
            {
                ownerMap =
                    (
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
            }
        }

        var businessOwner =
            Owner(
                canViewUsers,
                profile.BusinessOwnerUserId,
                ownerMap);

        var technicalOwner =
            Owner(
                canViewUsers,
                profile.TechnicalOwnerUserId,
                ownerMap);

        IReadOnlyList<
            ComplianceOperationsServiceAccountPrivilegedDetail>?
            privilegedAccess =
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
                            value.ComplianceUserId ==
                                profile.ComplianceUserId &&
                            value.IsCurrent)
                    .OrderBy(
                        value =>
                            value.RoleDisplayName)
                    .ThenBy(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken);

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

            privilegedAccess =
                assignments
                    .Select(
                        assignment =>
                        {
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

                            return new
                                ComplianceOperationsServiceAccountPrivilegedDetail(
                                    assignment.Id,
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
                                    assignment.ExpirationUtc);
                        })
                    .ToArray();
        }

        ComplianceChangeReview[] changeRows =
            [];

        IReadOnlyList<ComplianceOperationsServiceAccountChangeDetail>?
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
                                    .ServiceAccounts &&
                            value.SubjectObjectId ==
                                profile.ComplianceUserId)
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
                            new
                                ComplianceOperationsServiceAccountChangeDetail(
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
            ComplianceOperationsServiceAccountScheduledReviewDetail>?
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
                                    .ServiceAccounts &&
                            value.SubjectKind ==
                                ComplianceScheduledReviewSubjectKinds
                                    .ServiceAccount &&
                            value.SubjectObjectId ==
                                profile.ComplianceUserId)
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
                                ComplianceOperationsServiceAccountScheduledReviewDetail(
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
                            ComplianceOperationsServiceAccountLinkedWorkReference(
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
                                    ComplianceOperationsServiceAccountLinkedWorkReference(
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

        var classificationHistory =
            (
                await db
                    .Set<ComplianceServiceAccountClassificationHistory>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceServiceAccountProfileId ==
                                profileId)
                    .OrderByDescending(
                        value =>
                            value.OccurredAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .Select(
                value =>
                    new
                        ComplianceOperationsServiceAccountClassificationHistoryDetail(
                            value.Id,
                            value.PreviousDetectionStatus is null
                                ? null
                                : ComplianceOperationsServiceAccountsReadService
                                    .NormalizeStatus(
                                        value.PreviousDetectionStatus),
                            ComplianceOperationsServiceAccountsReadService
                                .NormalizeStatus(
                                    value.DetectionStatus),
                            value.PreviousSubtype,
                            value.Subtype,
                            value.Reason,
                            value.OccurredAtUtc))
            .ToArray();

        var governanceHistory =
            (
                await db
                    .Set<ComplianceServiceAccountGovernanceHistory>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceServiceAccountProfileId ==
                                profileId)
                    .OrderByDescending(
                        value =>
                            value.OccurredAtUtc)
                    .ThenByDescending(
                        value =>
                            value.Id)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .Select(
                value =>
                    new
                        ComplianceOperationsServiceAccountGovernanceHistoryDetail(
                            value.Id,
                            value.BeforeSnapshotJson,
                            value.AfterSnapshotJson,
                            value.Reason,
                            value.OccurredAtUtc))
            .ToArray();

        IReadOnlyList<ComplianceOperationsServiceAccountSourceDetail>?
            sourceDetails =
                null;

        if (canViewSourceDetails)
        {
            sourceDetails =
                await ProjectSourceDetailsAsync(
                    db,
                    targetOrganizationId,
                    profile.ComplianceUserId,
                    cancellationToken);
        }

        // STEP240OBR32EB_SERVICE_ACCOUNT_SOURCE_PRESENTATION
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
                                            user.DisplayName,
                                            ComplianceOperationsSourceObjectKinds
                                                .User,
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
        // STEP240OBR33B_DETECTION_SIGNAL_PRESENTATION
        var candidateSignals =
            ComplianceOperationsServiceAccountsReadService
                .ParseStringArray(
                    profile.CandidateSignalsJson,
                    "compliance.service_accounts.signals_invalid");

        var detectionSignals =
            await ProjectDetectionSignalsAsync(
                db,
                targetOrganizationId,
                candidateSignals,
                cancellationToken);
        return new(
            profile.Id,
            profile.ComplianceUserId,
            user.DisplayName,
            user.UserPrincipalName,
            user.Email,
            user.Status,
            user.IsDeleted,
            ComplianceOperationsServiceAccountsReadService
                .NormalizeStatus(
                    profile.DetectionStatus),
            profile.IsActive,
            profile.Subtype,
            candidateSignals,
            profile.Purpose,
            businessOwner,
            technicalOwner,
            profile.AssociatedApplicationService,
            profile.InteractiveSignInAllowed,
            profile.ExpectedPrivilegeLevel,
            ComplianceOperationsServiceAccountsReadService
                .ParseStringArray(
                    profile.ExpectedSystemsJson,
                    "compliance.service_accounts.expected_systems_invalid"),
            profile.ExpirationOrReviewDateUtc,
            profile.ReviewCadence,
            profile.Notes,
            profile.ExceptionJustification,
            profile.ConfirmedAtUtc,
            profile.ConfirmedByUserId,
            profile.ExcludedAtUtc,
            profile.ExcludedByUserId,
            profile.LastReviewedAtUtc,
            profile.NextReviewAtUtc,
            profile.ConcurrencyToken,
            profile.UpdatedAtUtc,
            privilegedAccess,
            changes,
            reviews,
            linkedWork,
            classificationHistory,
            governanceHistory,
            sourceDetails)
        {
            DetectionSignals =
                detectionSignals,
            ReviewAnchorUtc = profile.ReviewAnchorUtc,
            GovernanceExpiresAtUtc = profile.GovernanceExpiresAtUtc,
            ReviewPolicy = await ComplianceServiceAccountReviewScheduling.ProjectForDetailAsync(
                db, targetOrganizationId, cancellationToken)
        };
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsServiceAccountDetectionSignalDetail>>
        ProjectDetectionSignalsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyList<string> observedSignals,
            CancellationToken cancellationToken)
    {
        var settings =
            new ComplianceOperationsSettingsTenantService(
                db);

        var section =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .ServiceAccountRules,
                "Service Account Rules",
                cancellationToken);

        var rules =
            section.Configuration
                .Deserialize<
                    ComplianceServiceAccountRulesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw ComplianceOperationsServiceAccountsReadService
                .Error(
                    409,
                    "compliance.service_accounts.rules_invalid",
                    "Service Account detection rules could not be read.");

        var enabled =
            rules.EnabledSignalKeys
                .ToHashSet(
                    StringComparer.Ordinal);

        var observed =
            observedSignals
                .ToHashSet(
                    StringComparer.Ordinal);

        return ComplianceOperationsSettingsDefaults
            .ServiceAccountSignalKeys
            .Select(
                signal =>
                {
                    var isEnabled =
                        enabled.Contains(
                            signal);

                    var isObserved =
                        isEnabled &&
                        observed.Contains(
                            signal);

                    var state =
                        !isEnabled
                            ? "Disabled"
                            : isObserved
                                ? "Observed"
                                : "Not Observed";

                    return new
                        ComplianceOperationsServiceAccountDetectionSignalDetail(
                            signal,
                            ServiceAccountSignalDisplayName(
                                signal),
                            isEnabled,
                            isObserved,
                            state);
                })
            .ToArray();
    }

    private static string ServiceAccountSignalDisplayName(
        string signal) =>
        signal switch
        {
            "name-pattern" =>
                "Name Pattern",

            "sign-in-pattern" =>
                "Sign-In Pattern",

            "application-association" =>
                "Application Association",

            "privileged-assignment" =>
                "Privileged Assignment",

            "source-type" =>
                "Source Type",

            _ =>
                signal
        };
    private static ComplianceOperationsServiceAccountOwnerReference
        Owner(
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
                null,
                null);
        }

        if (!userId.HasValue)
        {
            return new(
                true,
                null,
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
            user is not null,
            user?.DisplayName,
            user?.UserPrincipalName);
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsServiceAccountSourceDetail>>
        ProjectSourceDetailsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid complianceUserId,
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
                            ComplianceOperationsSourceObjectKinds.User &&
                        value.CanonicalObjectId ==
                            complianceUserId)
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
                        ComplianceOperationsServiceAccountSourceDetail(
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