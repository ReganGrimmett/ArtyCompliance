using System.Text.Json;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsDeviceReadCoverageStatuses
{
    public const string Found = "Found";
    public const string Missing = "Missing";
    public const string NotExpected = "NotExpected";
}

public sealed record ComplianceOperationsDevicesListQuery(
    string? Search = null,
    string? ClassificationKeys = null,
    string? OperatingSystems = null,
    string? MissingSourceKeys = null,
    bool InactiveOnly = false,
    bool PendingReviewOnly = false,
    int Page = 1,
    int PageSize = 25,
    string? Sort = null,
    string? Direction = null,
    bool ManagedOnly = false);

public sealed record ComplianceOperationsDevicesSummary(
    int TotalDevices,
    int ManagedDevices,
    int CuiDevices,
    int MissingDefenderDevices,
    int MissingIntuneDevices,
    int? InactiveDevices,
    int? PendingReviewDevices);

public sealed record ComplianceOperationsDeviceListItem(
    Guid Id,
    string DisplayName,
    string? DeviceType,
    bool DeviceTypeAvailable,
    string? DeviceTypeUnavailableReason,
    string ClassificationKey,
    string? OperatingSystem,
    string? OperatingSystemVersion,
    string? FirmwareVersion,
    Guid? PrimaryUserId,
    string? PrimaryUserDisplayName,
    bool PrimaryUserAssociationAvailable,
    string? PrimaryUserUnavailableReason,
    string EntraCoverage,
    string IntuneCoverage,
    string DefenderCoverage,
    string AzureCoverage,
    string? ComplianceState,
    string? EncryptionState,
    DateTime? IntuneLastCheckInAtUtc,
    DateTime LastObservedAtUtc,
    int? InactiveDays,
    DateTime? LastReviewedAtUtc,
    string? ReviewStatus);

public sealed record ComplianceOperationsDevicesListResponse(
    ComplianceOperationsDevicesSummary Summary,
    IReadOnlyList<ComplianceOperationsDeviceListItem> Items,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed class ComplianceOperationsDevicesReadException
    : Exception
{
    public ComplianceOperationsDevicesReadException(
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

public sealed class ComplianceOperationsDevicesReadService
{
    private static readonly string[] DeviceClassificationKeys =
    [
        "CUI",
        "SPA",
        "CRMA",
        "SA",
        "OT",
        "GFE",
        "OOS",
        "Unclassified"
    ];

    private static readonly string[] CoverageDisplaySources =
    [
        ComplianceOperationsSourceKeys.Entra,
        ComplianceOperationsSourceKeys.Intune,
        ComplianceOperationsSourceKeys.Defender,
        ComplianceOperationsSourceKeys.Azure
    ];

    private static readonly IReadOnlySet<string> SortFields =
        new HashSet<string>(
            new[]
            {
                "name",
                "classification",
                "os",
                "osversion",
                "firmware",
                "compliance",
                "encryption",
                "intunecheckin",
                "lastseen"
            },
            StringComparer.Ordinal);

    public async Task<ComplianceOperationsDevicesListResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IEnumerable<string> effectivePermissions,
            ComplianceOperationsDevicesListQuery query,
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
                "Devices read evaluation time must be UTC.",
                nameof(evaluatedAtUtc));
        }

        var permissions =
            effectivePermissions.ToHashSet(
                StringComparer.Ordinal);

        if (
            !ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Devices.View))
        {
            throw Error(
                403,
                "compliance.devices.permission_denied",
                "Devices inventory view permission is required.");
        }

        var normalized =
            NormalizeQuery(
                query);

        var canViewChangeReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories.Devices);

        var canViewScheduledReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories.Devices);

        if (
            normalized.PendingReviewOnly &&
            !canViewChangeReviews)
        {
            throw Error(
                403,
                "compliance.devices.pending_review_filter_denied",
                "Filtering Devices by pending Change Review requires authorized Device Change Review visibility.");
        }

        var inactivity =
            await LoadSettingAsync<
                ComplianceInactivityRulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .InactivityRules,
                    "compliance.devices.inactivity_settings_invalid",
                    cancellationToken);

        DateTime? inactivityCutoffUtc =
            inactivity.DeviceInactiveDays.HasValue
                ? evaluatedAtUtc.AddDays(
                    -inactivity.DeviceInactiveDays.Value)
                : null;

        if (
            normalized.InactiveOnly &&
            !inactivityCutoffUtc.HasValue)
        {
            throw Error(
                409,
                "compliance.devices.inactivity_not_configured",
                "Inactive Devices filtering requires DeviceInactiveDays to be configured.");
        }

        var baseQuery =
            db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        !value.IsDeleted);

        var summarySeeds =
            await baseQuery
                .Select(
                    value =>
                        new DeviceSummarySeed(
                            value.Id,
                            value.ClassificationKey,
                            value.IntuneLastCheckInAtUtc,
                            value.LastObservedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        var coverage =
            await LoadCoverageSnapshotAsync(
                db,
                targetOrganizationId,
                summarySeeds
                    .Select(
                        value =>
                            value.Id)
                    .ToArray(),
                cancellationToken);

        var summary =
            await ProjectSummaryAsync(
                db,
                targetOrganizationId,
                summarySeeds,
                coverage,
                inactivityCutoffUtc,
                canViewChangeReviews,
                cancellationToken);

        var filtered =
            ApplyFilters(
                db,
                baseQuery,
                targetOrganizationId,
                normalized,
                inactivityCutoffUtc,
                summarySeeds,
                coverage);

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
                "compliance.devices.page_invalid",
                "Devices page offset exceeds the supported range.");
        }

        var pageDevices =
            await ordered
                .Skip(skip)
                .Take(normalized.PageSize)
                .Select(
                    value =>
                        new DeviceSeed(
                            value.Id,
                            value.DisplayName,
                            value.ClassificationKey,
                            value.OperatingSystem,
                            value.OperatingSystemVersion,
                            value.FirmwareVersion,
                            value.ComplianceState,
                            value.EncryptionState,
                            value.IntuneLastCheckInAtUtc,
                            value.LastObservedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        if (pageDevices.Length == 0)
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

        Dictionary<Guid, ReviewSeed>? reviews =
            null;

        if (canViewScheduledReviews)
        {
            var deviceIds =
                pageDevices
                    .Select(
                        value =>
                            value.Id)
                    .ToArray();

            var reviewRows =
                await db
                    .Set<ComplianceScheduledReviewItem>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SubjectKind ==
                                ComplianceScheduledReviewSubjectKinds
                                    .Device &&
                            deviceIds.Contains(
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

                            var lastReviewedAtUtc =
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
                                lastReviewedAtUtc);
                        });
        }

        var items =
            pageDevices
                .Select(
                    device =>
                    {
                        ReviewSeed? review =
                            null;

                        if (reviews is not null)
                        {
                            reviews.TryGetValue(
                                device.Id,
                                out review);
                        }

                        var observed =
                            coverage
                                .ObservedByDevice
                                .TryGetValue(
                                    device.Id,
                                    out var current)
                                    ? current
                                    : EmptySourceSet;

                        int? inactiveDays =
                            null;

                        if (
                            inactivityCutoffUtc.HasValue ||
                            inactivity.DeviceInactiveDays.HasValue)
                        {
                            var activity =
                                device.IntuneLastCheckInAtUtc ??
                                device.LastObservedAtUtc;

                            inactiveDays =
                                Math.Max(
                                    0,
                                    (int)Math.Floor(
                                        (
                                            evaluatedAtUtc -
                                            activity
                                        ).TotalDays));
                        }

                        return new ComplianceOperationsDeviceListItem(
                            device.Id,
                            device.DisplayName,
                            null,
                            false,
                            "CanonicalDeviceTypeUnavailable",
                            device.ClassificationKey,
                            device.OperatingSystem,
                            device.OperatingSystemVersion,
                            device.FirmwareVersion,
                            null,
                            null,
                            false,
                            "CanonicalUserDeviceAssociationUnavailable",
                            CoverageStatus(
                                coverage.RequiredSourceKeys,
                                observed,
                                ComplianceOperationsSourceKeys.Entra),
                            CoverageStatus(
                                coverage.RequiredSourceKeys,
                                observed,
                                ComplianceOperationsSourceKeys.Intune),
                            CoverageStatus(
                                coverage.RequiredSourceKeys,
                                observed,
                                ComplianceOperationsSourceKeys.Defender),
                            CoverageStatus(
                                coverage.RequiredSourceKeys,
                                observed,
                                ComplianceOperationsSourceKeys.Azure),
                            device.ComplianceState,
                            device.EncryptionState,
                            device.IntuneLastCheckInAtUtc,
                            device.LastObservedAtUtc,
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

    private static async Task<ComplianceOperationsDevicesSummary>
        ProjectSummaryAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            IReadOnlyList<DeviceSummarySeed> devices,
            CoverageSnapshot coverage,
            DateTime? inactivityCutoffUtc,
            bool canViewChangeReviews,
            CancellationToken cancellationToken)
    {
        var total =
            devices.Count;

        var managed =
            devices.Count(
                value =>
                    coverage
                        .ObservedByDevice
                        .TryGetValue(
                            value.Id,
                            out var observed) &&
                    observed.Contains(
                        ComplianceOperationsSourceKeys
                            .Intune));

        var cui =
            devices.Count(
                value =>
                    string.Equals(
                        value.ClassificationKey,
                        "CUI",
                        StringComparison.Ordinal));

        var missingDefender =
            devices.Count(
                value =>
                    IsMissing(
                        value.Id,
                        ComplianceOperationsSourceKeys.Defender,
                        coverage));

        var missingIntune =
            devices.Count(
                value =>
                    IsMissing(
                        value.Id,
                        ComplianceOperationsSourceKeys.Intune,
                        coverage));

        int? inactive =
            null;

        if (inactivityCutoffUtc.HasValue)
        {
            var cutoff =
                inactivityCutoffUtc.Value;

            inactive =
                devices.Count(
                    value =>
                        (
                            value.IntuneLastCheckInAtUtc ??
                            value.LastObservedAtUtc
                        ) <= cutoff);
        }

        int? pendingReview =
            null;

        if (canViewChangeReviews)
        {
            pendingReview =
                await db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories
                                    .Devices &&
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
            managed,
            cui,
            missingDefender,
            missingIntune,
            inactive,
            pendingReview);
    }

    private static IQueryable<ComplianceDevice>
        ApplyFilters(
            TenantDbContext db,
            IQueryable<ComplianceDevice> query,
            Guid targetOrganizationId,
            NormalizedQuery filter,
            DateTime? inactivityCutoffUtc,
            IReadOnlyList<DeviceSummarySeed> allDevices,
            CoverageSnapshot coverage)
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
                            value.HostName != null &&
                            value.HostName
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.OperatingSystem != null &&
                            value.OperatingSystem
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.Manufacturer != null &&
                            value.Manufacturer
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.Model != null &&
                            value.Model
                                .ToLower()
                                .Contains(search)
                        ) ||
                        (
                            value.SerialNumber != null &&
                            value.SerialNumber
                                .ToLower()
                                .Contains(search)
                        ));
        }

        if (filter.ClassificationKeys.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        filter.ClassificationKeys.Contains(
                            value.ClassificationKey));
        }

        if (filter.OperatingSystems.Length > 0)
        {
            query =
                query.Where(
                    value =>
                        value.OperatingSystem != null &&
                        filter.OperatingSystems.Contains(
                            value.OperatingSystem.ToLower()));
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
                            value.IntuneLastCheckInAtUtc ??
                            value.LastObservedAtUtc
                        ) <= cutoff);
        }

        if (filter.PendingReviewOnly)
        {
            var pendingDeviceIds =
                db
                    .Set<ComplianceChangeReview>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.CategoryKey ==
                                ComplianceOperationsChangeCategories
                                    .Devices &&
                            value.Status ==
                                ComplianceOperationsChangeReviewStatuses
                                    .Pending)
                    .Select(
                        value =>
                            value.SubjectObjectId);

            query =
                query.Where(
                    value =>
                        pendingDeviceIds.Contains(
                            value.Id));
        }

        if (filter.ManagedOnly)
        {
            var managedDeviceIds =
                allDevices
                    .Where(
                        device =>
                            coverage
                                .ObservedByDevice
                                .TryGetValue(
                                    device.Id,
                                    out var observed) &&
                            observed.Contains(
                                ComplianceOperationsSourceKeys
                                    .Intune))
                    .Select(
                        device =>
                            device.Id)
                    .ToArray();

            query =
                query.Where(
                    value =>
                        managedDeviceIds.Contains(
                            value.Id));
        }
        if (filter.MissingSourceKeys.Length > 0)
        {
            var matchingDeviceIds =
                allDevices
                    .Where(
                        device =>
                            filter.MissingSourceKeys
                                .All(
                                    source =>
                                        IsMissing(
                                            device.Id,
                                            source,
                                            coverage)))
                    .Select(
                        device =>
                            device.Id)
                    .ToArray();

            query =
                query.Where(
                    value =>
                        matchingDeviceIds.Contains(
                            value.Id));
        }

        return query;
    }

    private static IOrderedQueryable<ComplianceDevice>
        ApplySort(
            IQueryable<ComplianceDevice> query,
            string sort,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        return sort switch
        {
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

            "os" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.OperatingSystem)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "os" =>
                query
                    .OrderBy(
                        value =>
                            value.OperatingSystem)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "osversion" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.OperatingSystemVersion)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "osversion" =>
                query
                    .OrderBy(
                        value =>
                            value.OperatingSystemVersion)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "firmware" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.FirmwareVersion)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "firmware" =>
                query
                    .OrderBy(
                        value =>
                            value.FirmwareVersion)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "compliance" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.ComplianceState)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "compliance" =>
                query
                    .OrderBy(
                        value =>
                            value.ComplianceState)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "encryption" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.EncryptionState)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "encryption" =>
                query
                    .OrderBy(
                        value =>
                            value.EncryptionState)
                    .ThenBy(
                        value =>
                            value.DisplayName)
                    .ThenBy(
                        value =>
                            value.Id),

            "intunecheckin" when descending =>
                query
                    .OrderByDescending(
                        value =>
                            value.IntuneLastCheckInAtUtc)
                    .ThenByDescending(
                        value =>
                            value.DisplayName)
                    .ThenByDescending(
                        value =>
                            value.Id),

            "intunecheckin" =>
                query
                    .OrderBy(
                        value =>
                            value.IntuneLastCheckInAtUtc)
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

    private static NormalizedQuery NormalizeQuery(
        ComplianceOperationsDevicesListQuery query)
    {
        if (query.Page < 1)
        {
            throw Error(
                400,
                "compliance.devices.page_invalid",
                "Devices page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize > 200)
        {
            throw Error(
                400,
                "compliance.devices.page_size_invalid",
                "Devices pageSize must be between 1 and 200.");
        }

        var search =
            NormalizeOptional(
                query.Search,
                200)?
                .ToLowerInvariant();

        var classifications =
            NormalizeClassificationKeys(
                query.ClassificationKeys);

        var operatingSystems =
            NormalizeCsv(
                query.OperatingSystems,
                "operatingSystems",
                value =>
                    value.ToLowerInvariant());

        var missingSourceKeys =
            NormalizeCsv(
                query.MissingSourceKeys,
                "missingSourceKeys",
                CanonicalSourceKey);

        var sort =
            NormalizeOptional(
                query.Sort,
                50)?
                .ToLowerInvariant() ??
            "name";

        if (!SortFields.Contains(sort))
        {
            throw Error(
                400,
                "compliance.devices.sort_invalid",
                "Devices sort field is invalid.");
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
            throw Error(
                400,
                "compliance.devices.direction_invalid",
                "Devices sort direction must be asc or desc.");
        }

        return new(
            search,
            classifications,
            operatingSystems,
            missingSourceKeys,
            query.InactiveOnly,
            query.PendingReviewOnly,
            query.Page,
            query.PageSize,
            sort,
            direction,
            query.ManagedOnly);
    }

    private static string[] NormalizeClassificationKeys(
        string? value)
    {
        var requested =
            NormalizeCsv(
                value,
                "classificationKeys",
                item =>
                    item);

        var result =
            new List<string>();

        foreach (var item in requested)
        {
            var canonical =
                DeviceClassificationKeys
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
                    "compliance.devices.classification_invalid",
                    $"Unsupported Device classification '{item}'.");
            }

            result.Add(
                canonical);
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string[] NormalizeCsv(
        string? value,
        string fieldName,
        Func<string, string> normalize)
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
                "compliance.devices.filter_too_large",
                $"Devices {fieldName} filter exceeds the supported value count.");
        }

        var result =
            new List<string>();

        foreach (var valueItem in values)
        {
            if (
                valueItem.Length == 0 ||
                valueItem.Length > 200)
            {
                throw Error(
                    400,
                    "compliance.devices.filter_invalid",
                    $"Devices {fieldName} filter contains an invalid value.");
            }

            result.Add(
                normalize(
                    valueItem));
        }

        return result
            .Distinct(
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string CanonicalSourceKey(
        string value)
    {
        var canonical =
            ComplianceOperationsSourceKeys
                .All
                .FirstOrDefault(
                    candidate =>
                        string.Equals(
                            candidate,
                            value,
                            StringComparison.OrdinalIgnoreCase));

        if (canonical is null)
        {
            throw Error(
                400,
                "compliance.devices.source_invalid",
                $"Unsupported Device source '{value}'.");
        }

        return canonical;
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
            throw Error(
                400,
                "compliance.devices.value_too_long",
                "A Devices query value exceeds the supported length.");
        }

        return normalized;
    }

    private static async Task<CoverageSnapshot>
        LoadCoverageSnapshotAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid[] deviceIds,
            CancellationToken cancellationToken)
    {
        var configuration =
            await LoadSettingAsync<
                ComplianceDeviceCoverageRulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DeviceCoverageRules,
                    "compliance.devices.coverage_settings_invalid",
                    cancellationToken);

        var required =
            configuration
                .RequiredSourceKeys
                .ToHashSet(
                    StringComparer.Ordinal);

        if (deviceIds.Length == 0)
        {
            return new(
                required,
                new Dictionary<
                    Guid,
                    IReadOnlySet<string>>());
        }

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
                                .Device &&
                        value.CanonicalObjectId.HasValue &&
                        deviceIds.Contains(
                            value.CanonicalObjectId.Value))
                .ToArrayAsync(
                    cancellationToken);

        var observed =
            await ComplianceOperationsDeviceCoverageAutomationService
                .ResolveObservedSourceKeysByDeviceAsync(
                    db,
                    targetOrganizationId,
                    bindings,
                    cancellationToken);

        return new(
            required,
            observed.ToDictionary(
                value =>
                    value.Key,
                value =>
                    (IReadOnlySet<string>)
                    value.Value.ToHashSet(
                        StringComparer.Ordinal)));
    }

    private static async Task<T>
        LoadSettingAsync<T>(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sectionKey,
            string failureCode,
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
                            sectionKey,
                    cancellationToken);

        var json =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    sectionKey);

        try
        {
            using var document =
                JsonDocument.Parse(
                    json);

            var normalized =
                ComplianceOperationsSettingsSchema
                    .Normalize(
                        sectionKey,
                        document.RootElement);

            return JsonSerializer.Deserialize<T>(
                       normalized.ConfigurationJson,
                       ComplianceOperationsSettingsDefaults
                           .JsonOptions)
                   ??
                   throw new JsonException(
                       "Compliance Operations setting is empty.");
        }
        catch (
            Exception exception)
            when (
                exception is JsonException or
                ComplianceOperationsSettingsValidationException)
        {
            throw Error(
                409,
                failureCode,
                "Devices inventory cannot evaluate the effective Compliance Operations settings.");
        }
    }

    private static bool IsMissing(
        Guid deviceId,
        string sourceKey,
        CoverageSnapshot coverage)
    {
        if (
            !coverage
                .RequiredSourceKeys
                .Contains(
                    sourceKey))
        {
            return false;
        }

        return
            !coverage
                .ObservedByDevice
                .TryGetValue(
                    deviceId,
                    out var observed) ||
            !observed.Contains(
                sourceKey);
    }

    private static string CoverageStatus(
        IReadOnlySet<string> required,
        IReadOnlySet<string> observed,
        string sourceKey)
    {
        if (!required.Contains(sourceKey))
        {
            return ComplianceOperationsDeviceReadCoverageStatuses
                .NotExpected;
        }

        return observed.Contains(sourceKey)
            ? ComplianceOperationsDeviceReadCoverageStatuses
                .Found
            : ComplianceOperationsDeviceReadCoverageStatuses
                .Missing;
    }

    private static ComplianceOperationsDevicesReadException
        Error(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);

    private static IReadOnlySet<string> EmptySourceSet { get; } =
        new HashSet<string>(
            StringComparer.Ordinal);

    private sealed record DeviceSummarySeed(
        Guid Id,
        string ClassificationKey,
        DateTime? IntuneLastCheckInAtUtc,
        DateTime LastObservedAtUtc);

    private sealed record DeviceSeed(
        Guid Id,
        string DisplayName,
        string ClassificationKey,
        string? OperatingSystem,
        string? OperatingSystemVersion,
        string? FirmwareVersion,
        string? ComplianceState,
        string? EncryptionState,
        DateTime? IntuneLastCheckInAtUtc,
        DateTime LastObservedAtUtc);

    private sealed record ReviewSeed(
        string Status,
        DateTime? LastReviewedAtUtc);

    private sealed record CoverageSnapshot(
        IReadOnlySet<string> RequiredSourceKeys,
        IReadOnlyDictionary<
            Guid,
            IReadOnlySet<string>> ObservedByDevice);

    private sealed record NormalizedQuery(
        string? Search,
        string[] ClassificationKeys,
        string[] OperatingSystems,
        string[] MissingSourceKeys,
        bool InactiveOnly,
        bool PendingReviewOnly,
        int Page,
        int PageSize,
        string Sort,
        string Direction,
        bool ManagedOnly);
}