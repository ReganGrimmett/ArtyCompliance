using Arty.Api.Data.Tenant.Findings;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsSoftwareListQuery(
    string? Search = null,
    string? GovernanceStatuses = null,
    string? Publishers = null,
    bool InstalledOnly = false,
    bool PendingReviewOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null);

public sealed record ComplianceOperationsSoftwareSummary(
    int TotalProducts,
    int ReviewRequiredProducts,
    int AuthorizedProducts,
    int UnauthorizedProducts,
    int ExceptionProducts,
    int TotalVersions,
    int TotalInstallations,
    int PublisherCount,
    int? PendingReviewProducts);

public sealed record ComplianceOperationsSoftwareListItem(
    Guid ProductId,
    string DisplayName,
    string? Publisher,
    string GovernanceStatus,
    string? GovernanceReason,
    int VersionCount,
    int InstallationCount,
    int DeviceCount,
    int? PendingReviewCount,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsSoftwareListResponse(
    ComplianceOperationsSoftwareSummary Summary,
    IReadOnlyList<ComplianceOperationsSoftwareListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record ComplianceOperationsSoftwareProductOverview(
    Guid ProductId,
    string NormalizedKey,
    string DisplayName,
    string? Publisher,
    string GovernanceStatus,
    string? GovernanceReason,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc,
    int Version,
    Guid ConcurrencyToken);

public sealed record ComplianceOperationsSoftwareVersionDetail(
    Guid VersionId,
    string NormalizedVersion,
    string DisplayVersion,
    string GovernanceStatus,
    string? GovernanceReason,
    int InstallationCount,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc,
    int Version,
    Guid ConcurrencyToken);

public sealed record ComplianceOperationsSoftwareInstallationDetail(
    Guid InstallationId,
    bool DeviceDetailsVisible,
    Guid? DeviceId,
    string? DeviceDisplayName,
    Guid? SoftwareVersionId,
    string? DisplayVersion,
    string? SourceKey,
    string? SourceAuthorityKey,
    string? SourceInstallationKey,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsSoftwareChangeDetail(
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

public sealed record ComplianceOperationsSoftwareScheduledReviewDetail(
    Guid ItemId,
    Guid ScheduledReviewId,
    string? FriendlyNumber,
    string? Title,
    string? ReviewStatus,
    DateTime? ScheduledForUtc,
    DateTime? DueAtUtc,
    string SubjectKind,
    Guid SubjectObjectId,
    string Disposition,
    string? DispositionReason,
    DateTime? DispositionAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsSoftwareLinkedWorkReference(
    string Kind,
    Guid Id,
    string AssociationSource,
    Guid AssociationSourceId);

public sealed record ComplianceOperationsSoftwareGovernanceHistoryDetail(
    Guid Id,
    Guid ProductId,
    Guid? VersionId,
    string GovernanceLevel,
    string PreviousGovernanceStatus,
    string GovernanceStatus,
    string? PreviousGovernanceReason,
    string? GovernanceReason,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsSoftwareSourceDetail(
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

public sealed record ComplianceOperationsSoftwareDetailResponse(
    ComplianceOperationsSoftwareProductOverview Overview,
    IReadOnlyList<ComplianceOperationsSoftwareVersionDetail> Versions,
    IReadOnlyList<ComplianceOperationsSoftwareInstallationDetail>
        Installations,
    IReadOnlyList<ComplianceOperationsSoftwareChangeDetail>? Changes,
    IReadOnlyList<ComplianceOperationsSoftwareScheduledReviewDetail>? Reviews,
    IReadOnlyList<ComplianceOperationsSoftwareLinkedWorkReference>
        LinkedWork,
    IReadOnlyList<ComplianceOperationsSoftwareGovernanceHistoryDetail>
        GovernanceHistory,
    IReadOnlyList<ComplianceOperationsSoftwareSourceDetail>? SourceDetails);

internal readonly record struct ComplianceOperationsSoftwareSubjectKey(
    string Kind,
    Guid Id);

internal static class ComplianceOperationsSoftwareReadLineage
{
    public static async Task<
        Dictionary<Guid, HashSet<ComplianceOperationsSoftwareSubjectKey>>>
        ResolveRelatedSubjectsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> productIds,
            CancellationToken cancellationToken)
    {
        var ids =
            productIds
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
                        ComplianceOperationsSoftwareSubjectKey>
                    {
                        new(
                            ComplianceOperationsSourceObjectKinds
                                .SoftwareProduct,
                            value)
                    });

        if (ids.Length == 0)
        {
            return result;
        }

        var versions =
            await db
                .Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        ids.Contains(
                            value.ComplianceSoftwareProductId))
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceSoftwareProductId,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in versions)
        {
            result[value.ComplianceSoftwareProductId]
                .Add(
                    new(
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareVersion,
                        value.Id));
        }

        var installations =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        ids.Contains(
                            value.ComplianceSoftwareProductId))
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceSoftwareProductId,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        foreach (var value in installations)
        {
            result[value.ComplianceSoftwareProductId]
                .Add(
                    new(
                        ComplianceOperationsSourceObjectKinds
                            .SoftwareInstallation,
                        value.Id));
        }

        return result;
    }

    public static async Task<Dictionary<Guid, int>>
        ResolvePendingReviewCountsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyCollection<Guid> productIds,
            CancellationToken cancellationToken)
    {
        var related =
            await ResolveRelatedSubjectsAsync(
                db,
                targetOrganizationId,
                productIds,
                cancellationToken);

        if (related.Count == 0)
        {
            return new();
        }

        var reverse =
            new Dictionary<
                ComplianceOperationsSoftwareSubjectKey,
                Guid>();

        foreach (var product in related)
        {
            foreach (var subject in product.Value)
            {
                reverse[subject] =
                    product.Key;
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
                            ComplianceOperationsChangeCategories.Software &&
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
                new ComplianceOperationsSoftwareSubjectKey(
                    candidate.SubjectObjectKind,
                    candidate.SubjectObjectId);

            if (
                !reverse.TryGetValue(
                    key,
                    out var productId))
            {
                continue;
            }

            counts[productId] =
                counts.TryGetValue(
                    productId,
                    out var current)
                    ? current + 1
                    : 1;
        }

        return counts;
    }
}

public sealed class ComplianceOperationsSoftwareReadService
{
    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "name",
                "publisher",
                "governance",
                "lastseen"
            },
            StringComparer.Ordinal);

    private static readonly string[] GovernanceStatuses =
    [
        ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired,
        ComplianceOperationsSoftwareGovernanceStatuses.Authorized,
        ComplianceOperationsSoftwareGovernanceStatuses.Unauthorized,
        ComplianceOperationsSoftwareGovernanceStatuses.Exception
    ];

    public async Task<ComplianceOperationsSoftwareListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsSoftwareListQuery query,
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

        var canViewChanges =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories.Software);

        if (
            normalized.PendingReviewOnly &&
            !canViewChanges)
        {
            throw Error(
                403,
                "compliance.software.pending_review_filter_denied",
                "Filtering Software by pending Change Review requires authorized Software Change Review visibility.");
        }

        var baseQuery =
            db
                .Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var allProductIds =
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
                allProductIds,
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
                        value.NormalizedKey
                            .ToLower()
                            .Contains(search) ||
                        (
                            value.Publisher != null &&
                            value.Publisher
                                .ToLower()
                                .Contains(search)
                        ));
        }

        if (normalized.GovernanceStatuses.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.GovernanceStatuses.Contains(
                            value.GovernanceStatus));
        }

        if (normalized.Publishers.Length > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        value.Publisher != null &&
                        normalized.Publishers.Contains(
                            value.Publisher.ToLower()));
        }

        if (normalized.InstalledOnly)
        {
            filtered =
                filtered.Where(
                    product =>
                        db
                            .Set<ComplianceSoftwareInstallation>()
                            .Any(
                                installation =>
                                    installation.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    installation.ComplianceSoftwareProductId ==
                                        product.Id &&
                                    installation.IsCurrent));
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
                await ComplianceOperationsSoftwareReadLineage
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
                "compliance.software.page_invalid",
                "Software page offset exceeds the supported range.");
        }

        var products =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        if (products.Length == 0)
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

        var productIds =
            products
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var versions =
            await db
                .Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        productIds.Contains(
                            value.ComplianceSoftwareProductId) &&
                        !value.IsDeleted)
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceSoftwareProductId,
                            value.Id
                        })
                .ToArrayAsync(
                    cancellationToken);

        var installations =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        productIds.Contains(
                            value.ComplianceSoftwareProductId) &&
                        value.IsCurrent)
                .Select(
                    value =>
                        new
                        {
                            value.ComplianceSoftwareProductId,
                            value.ComplianceDeviceId
                        })
                .ToArrayAsync(
                    cancellationToken);

        var versionCounts =
            versions
                .GroupBy(
                    value =>
                        value.ComplianceSoftwareProductId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.Count());

        var installationCounts =
            installations
                .GroupBy(
                    value =>
                        value.ComplianceSoftwareProductId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.Count());

        var deviceCounts =
            installations
                .GroupBy(
                    value =>
                        value.ComplianceSoftwareProductId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value
                            .Select(
                                item =>
                                    item.ComplianceDeviceId)
                            .Distinct()
                            .Count());

        var items =
            products
                .Select(
                    product =>
                        new ComplianceOperationsSoftwareListItem(
                            product.Id,
                            product.DisplayName,
                            product.Publisher,
                            product.GovernanceStatus,
                            product.GovernanceReason,
                            Count(
                                versionCounts,
                                product.Id),
                            Count(
                                installationCounts,
                                product.Id),
                            Count(
                                deviceCounts,
                                product.Id),
                            canViewChanges
                                ? Count(
                                    pendingCounts,
                                    product.Id)
                                : null,
                            product.LastObservedAtUtc))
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

    private static async Task<ComplianceOperationsSoftwareSummary>
        ProjectSummaryAsync(
            TenantDbContext db,
            IQueryable<ComplianceSoftwareProduct> products,
            Guid targetOrganizationId,
            Guid[] productIds,
            bool canViewChanges,
            CancellationToken cancellationToken)
    {
        var total =
            await products.CountAsync(
                cancellationToken);

        var reviewRequired =
            await products.CountAsync(
                value =>
                    value.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .ReviewRequired,
                cancellationToken);

        var authorized =
            await products.CountAsync(
                value =>
                    value.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Authorized,
                cancellationToken);

        var unauthorized =
            await products.CountAsync(
                value =>
                    value.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Unauthorized,
                cancellationToken);

        var exception =
            await products.CountAsync(
                value =>
                    value.GovernanceStatus ==
                        ComplianceOperationsSoftwareGovernanceStatuses
                            .Exception,
                cancellationToken);

        var versions =
            await db
                .Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted,
                    cancellationToken);

        var installations =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.IsCurrent,
                    cancellationToken);

        var publisherCount =
            await products
                .Where(
                    value =>
                        value.Publisher != null &&
                        value.Publisher.Trim() !=
                            string.Empty)
                .Select(
                    value =>
                        value.Publisher!
                            .Trim()
                            .ToLower())
                .Distinct()
                .CountAsync(
                    cancellationToken);

        int? pending =
            null;

        if (canViewChanges)
        {
            var counts =
                await ComplianceOperationsSoftwareReadLineage
                    .ResolvePendingReviewCountsAsync(
                        db,
                        targetOrganizationId,
                        productIds,
                        cancellationToken);

            pending =
                counts.Count(
                    value =>
                        value.Value > 0);
        }

        return new(
            total,
            reviewRequired,
            authorized,
            unauthorized,
            exception,
            versions,
            installations,
            publisherCount,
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

    private static IOrderedQueryable<ComplianceSoftwareProduct>
        ApplySort(
            IQueryable<ComplianceSoftwareProduct> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
            "publisher" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.Publisher)
                    .ThenByDescending(
                        value =>
                            value.DisplayName),

            "publisher" =>
                query
                    .OrderBy(
                        value =>
                            value.Publisher)
                    .ThenBy(
                        value =>
                            value.DisplayName),

            "governance" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.GovernanceStatus)
                    .ThenByDescending(
                        value =>
                            value.DisplayName),

            "governance" =>
                query
                    .OrderBy(
                        value =>
                            value.GovernanceStatus)
                    .ThenBy(
                        value =>
                            value.DisplayName),

            "lastseen" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.LastObservedAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DisplayName),

            "lastseen" =>
                query
                    .OrderBy(
                        value =>
                            value.LastObservedAtUtc)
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
        ComplianceOperationsSoftwareListQuery query)
    {
        if (query.Page < 1)
        {
            throw Error(
                400,
                "compliance.software.page_invalid",
                "Software page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Error(
                400,
                "compliance.software.page_size_invalid",
                "Software pageSize must be between 1 and 200.");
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
                "compliance.software.sort_invalid",
                "Software sort field is invalid.");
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
                "compliance.software.direction_invalid",
                "Software sort direction must be asc or desc.");
        }

        return new(
            Optional(
                query.Search,
                200)?
                .ToLowerInvariant(),
            CanonicalStatuses(
                query.GovernanceStatuses),
            Csv(
                query.Publishers,
                "publishers"),
            query.InstalledOnly,
            query.PendingReviewOnly,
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
            var canonical =
                GovernanceStatuses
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
                    "compliance.software.governance_status_invalid",
                    $"Unsupported Software governance status '{item}'.");
            }

            result.Add(
                canonical);
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string[] Csv(
        string? value,
        string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [];
        }

        var result =
            value
                .Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
                .Select(
                    item =>
                    {
                        if (
                            item.Length == 0 ||
                            item.Length > 300)
                        {
                            throw Error(
                                400,
                                "compliance.software.filter_invalid",
                                $"Software {field} filter contains an invalid value.");
                        }

                        return item.ToLowerInvariant();
                    })
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

        if (result.Length > 50)
        {
            throw Error(
                400,
                "compliance.software.filter_too_large",
                $"Software {field} filter exceeds the supported value count.");
        }

        return result;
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
                "compliance.software.value_too_long",
                "A Software query value exceeds the supported length.");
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
                    P.Software.View))
        {
            throw Error(
                403,
                "compliance.software.permission_denied",
                "Software view permission is required.");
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

    private sealed record NormalizedQuery(
        string? Search,
        string[] GovernanceStatuses,
        string[] Publishers,
        bool InstalledOnly,
        bool PendingReviewOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}

public sealed class ComplianceOperationsSoftwareDetailReadService
{
    public async Task<ComplianceOperationsSoftwareDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid productId,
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

        if (productId == Guid.Empty)
        {
            throw ComplianceOperationsSoftwareReadService.Error(
                400,
                "compliance.software.product_id_invalid",
                "A valid Software Product identifier is required.");
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        ComplianceOperationsSoftwareReadService
            .RequireView(
                permissions);

        var product =
            await db
                .Set<ComplianceSoftwareProduct>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            productId &&
                        !value.IsDeleted,
                    cancellationToken);

        if (product is null)
        {
            throw ComplianceOperationsSoftwareReadService.Error(
                404,
                "compliance.software.not_found",
                "The requested Software Product was not found.");
        }

        var canViewDevices =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Devices.View);

        var canViewSourceDetails =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Software.ViewSourceDetails);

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
                    ComplianceOperationsChangeCategories.Software);

        var canViewReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories.Software);

        var versions =
            await db
                .Set<ComplianceSoftwareVersion>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceSoftwareProductId ==
                            productId &&
                        !value.IsDeleted)
                .OrderBy(
                    value =>
                        value.NormalizedVersion)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var installations =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceSoftwareProductId ==
                            productId &&
                        value.IsCurrent)
                .OrderBy(
                    value =>
                        value.ComplianceDeviceId)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var versionInstallationCounts =
            installations
                .Where(
                    value =>
                        value.ComplianceSoftwareVersionId.HasValue)
                .GroupBy(
                    value =>
                        value.ComplianceSoftwareVersionId!.Value)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.Count());

        var versionMap =
            versions.ToDictionary(
                value =>
                    value.Id);

        var versionDetails =
            versions
                .Select(
                    value =>
                        new ComplianceOperationsSoftwareVersionDetail(
                            value.Id,
                            value.NormalizedVersion,
                            value.DisplayVersion,
                            value.GovernanceStatus,
                            value.GovernanceReason,
                            versionInstallationCounts.TryGetValue(
                                value.Id,
                                out var installationCount)
                                    ? installationCount
                                    : 0,
                            value.FirstObservedAtUtc,
                            value.LastObservedAtUtc,
                            value.Version,
                            value.ConcurrencyToken))
                .ToArray();

        var deviceMap =
            new Dictionary<Guid, ComplianceDevice>();

        if (canViewDevices)
        {
            var deviceIds =
                installations
                    .Select(
                        value =>
                            value.ComplianceDeviceId)
                    .Distinct()
                    .ToArray();

            if (deviceIds.Length > 0)
            {
                deviceMap =
                    (
                        await db
                            .Set<ComplianceDevice>()
                            .AsNoTracking()
                            .Where(
                                value =>
                                    value.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    deviceIds.Contains(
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

        var installationDetails =
            installations
                .Select(
                    installation =>
                    {
                        ComplianceDevice? device =
                            null;

                        if (canViewDevices)
                        {
                            deviceMap.TryGetValue(
                                installation.ComplianceDeviceId,
                                out device);
                        }

                        ComplianceSoftwareVersion? version =
                            null;

                        if (
                            installation.ComplianceSoftwareVersionId
                                .HasValue)
                        {
                            versionMap.TryGetValue(
                                installation.ComplianceSoftwareVersionId.Value,
                                out version);
                        }

                        return new
                            ComplianceOperationsSoftwareInstallationDetail(
                                installation.Id,
                                canViewDevices,
                                canViewDevices
                                    ? installation.ComplianceDeviceId
                                    : null,
                                device?.DisplayName,
                                installation.ComplianceSoftwareVersionId,
                                version?.DisplayVersion,
                                canViewSourceDetails
                                    ? installation.SourceKey
                                    : null,
                                canViewSourceDetails
                                    ? installation.SourceAuthorityKey
                                    : null,
                                canViewSourceDetails
                                    ? installation.SourceInstallationKey
                                    : null,
                                installation.FirstObservedAtUtc,
                                installation.LastObservedAtUtc);
                    })
                .ToArray();

        var related =
            await ComplianceOperationsSoftwareReadLineage
                .ResolveRelatedSubjectsAsync(
                    db,
                    targetOrganizationId,
                    [productId],
                    cancellationToken);

        var relatedKeys =
            related[productId];

        var relatedIds =
            relatedKeys
                .Select(
                    value =>
                        value.Id)
                .Distinct()
                .ToArray();

        ComplianceChangeReview[] changeRows =
            [];

        IReadOnlyList<ComplianceOperationsSoftwareChangeDetail>?
            changes =
                null;

        if (canViewChanges)
        {
            var candidates =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories.Software &&
                            relatedIds.Contains(
                                value.SubjectObjectId))
                    .ToArrayAsync(
                        cancellationToken);

            changeRows =
                candidates
                    .Where(
                        value =>
                            relatedKeys.Contains(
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
                            new ComplianceOperationsSoftwareChangeDetail(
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
            ComplianceOperationsSoftwareScheduledReviewDetail>?
            reviews =
                null;

        if (canViewReviews)
        {
            var versionIds =
                relatedKeys
                    .Where(
                        value =>
                            value.Kind ==
                                ComplianceOperationsSourceObjectKinds
                                    .SoftwareVersion)
                    .Select(
                        value =>
                            value.Id)
                    .ToArray();

            reviewItems =
                await db
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ScopeKey ==
                                ComplianceScheduledReviewScopeKeys.Software &&
                            (
                                (
                                    value.SubjectKind ==
                                        ComplianceScheduledReviewSubjectKinds
                                            .SoftwareProduct &&
                                    value.SubjectObjectId ==
                                        productId
                                ) ||
                                (
                                    value.SubjectKind ==
                                        ComplianceScheduledReviewSubjectKinds
                                            .SoftwareVersion &&
                                    versionIds.Contains(
                                        value.SubjectObjectId)
                                )
                            ))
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
                                ComplianceOperationsSoftwareScheduledReviewDetail(
                                    item.Id,
                                    item.ScheduledReviewId,
                                    review?.FriendlyNumber,
                                    review?.Title,
                                    review?.Status,
                                    review?.ScheduledForUtc,
                                    review?.DueAtUtc,
                                    item.SubjectKind,
                                    item.SubjectObjectId,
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
                        new ComplianceOperationsSoftwareLinkedWorkReference(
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
                                    ComplianceOperationsSoftwareLinkedWorkReference(
                                        value.LinkedWorkKind!,
                                        value.LinkedWorkId!.Value,
                                        "ScheduledReview",
                                        value.Id)))
                .ToList();

        if (
            permissions.Contains(
                ArtyPermissions.Finding.View))
        {
            var versionIds =
                relatedKeys
                    .Where(
                        value =>
                            value.Kind ==
                                ComplianceOperationsSourceObjectKinds
                                    .SoftwareVersion)
                    .Select(
                        value =>
                            value.Id)
                    .ToArray();

            var installationIds =
                relatedKeys
                    .Where(
                        value =>
                            value.Kind ==
                                ComplianceOperationsSourceObjectKinds
                                    .SoftwareInstallation)
                    .Select(
                        value =>
                            value.Id)
                    .ToArray();

            var findingLinks =
                await db
                    .Set<AssessmentFindingLink>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            (
                                value.LinkType ==
                                    ComplianceOperationsAutomationFindingContracts
                                        .SoftwareProductLinkType &&
                                value.TargetId ==
                                    productId
                            ) ||
                            (
                                value.LinkType ==
                                    ComplianceOperationsAutomationFindingContracts
                                        .SoftwareVersionLinkType &&
                                versionIds.Contains(
                                    value.TargetId)
                            ) ||
                            (
                                value.LinkType ==
                                    ComplianceOperationsAutomationFindingContracts
                                        .SoftwareInstallationLinkType &&
                                installationIds.Contains(
                                    value.TargetId)
                            ))
                    .Select(
                        value =>
                            new
                            {
                                value.Id,
                                value.FindingId
                            })
                    .ToArrayAsync(
                        cancellationToken);

            linkedWork.AddRange(
                findingLinks
                    .Select(
                        value =>
                            new ComplianceOperationsSoftwareLinkedWorkReference(
                                ComplianceOperationsLinkedWorkKinds.Finding,
                                value.FindingId,
                                "FindingLink",
                                value.Id)));
        }

        var linkedWorkResult =
            linkedWork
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

        var governanceHistory =
            (
                await db
                    .Set<ComplianceSoftwareGovernanceHistory>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceSoftwareProductId ==
                                productId)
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
                    new ComplianceOperationsSoftwareGovernanceHistoryDetail(
                        value.Id,
                        value.ComplianceSoftwareProductId,
                        value.ComplianceSoftwareVersionId,
                        value.GovernanceLevel,
                        value.PreviousGovernanceStatus,
                        value.GovernanceStatus,
                        value.PreviousGovernanceReason,
                        value.GovernanceReason,
                        value.OccurredAtUtc))
            .ToArray();

        IReadOnlyList<ComplianceOperationsSoftwareSourceDetail>?
            sourceDetails =
                null;

        if (canViewSourceDetails)
        {
            sourceDetails =
                await ProjectSourceDetailsAsync(
                    db,
                    targetOrganizationId,
                    relatedKeys,
                    cancellationToken);
        }

        // STEP240OBR32EB_SOFTWARE_SOURCE_PRESENTATION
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
                                            product.DisplayName,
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
                product.Id,
                product.NormalizedKey,
                product.DisplayName,
                product.Publisher,
                product.GovernanceStatus,
                product.GovernanceReason,
                product.FirstObservedAtUtc,
                product.LastObservedAtUtc,
                product.Version,
                product.ConcurrencyToken),
            versionDetails,
            installationDetails,
            changes,
            reviews,
            linkedWorkResult,
            governanceHistory,
            sourceDetails);
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsSoftwareSourceDetail>>
        ProjectSourceDetailsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlySet<ComplianceOperationsSoftwareSubjectKey>
                relatedKeys,
            CancellationToken cancellationToken)
    {
        var ids =
            relatedKeys
                .Select(
                    value =>
                        value.Id)
                .Distinct()
                .ToArray();

        var bindings =
            await db
                .Set<ComplianceSourceBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.CanonicalObjectId.HasValue &&
                        ids.Contains(
                            value.CanonicalObjectId.Value) &&
                        (
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .SoftwareProduct ||
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .SoftwareVersion ||
                            value.ObjectKind ==
                                ComplianceOperationsSourceObjectKinds
                                    .SoftwareInstallation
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

        bindings =
            bindings
                .Where(
                    binding =>
                        binding.CanonicalObjectId.HasValue &&
                        relatedKeys.Contains(
                            new(
                                binding.ObjectKind,
                                binding.CanonicalObjectId.Value)))
                .ToArray();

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

                    return new ComplianceOperationsSoftwareSourceDetail(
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