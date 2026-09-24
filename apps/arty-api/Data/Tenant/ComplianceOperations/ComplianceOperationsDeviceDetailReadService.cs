using System.Text.Json;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record ComplianceOperationsDeviceDetailOverview(
    Guid Id,
    string DisplayName,
    string? DeviceType,
    bool DeviceTypeAvailable,
    string? DeviceTypeUnavailableReason,
    string ClassificationKey,
    int Version,
    Guid ConcurrencyToken,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsDeviceIdentityHardware(
    string? HostName,
    string? OperatingSystem,
    string? OperatingSystemVersion,
    string? Manufacturer,
    string? Model,
    string? SerialNumber,
    string? HardwareUuid,
    string? FirmwareVersion,
    string? ComplianceState,
    string? EncryptionState,
    DateTime? IntuneLastCheckInAtUtc);

public sealed record ComplianceOperationsDevicePrimaryUserSection(
    bool AssociationAvailable,
    string? UnavailableReason,
    Guid? UserId,
    string? DisplayName);

public sealed record ComplianceOperationsDeviceCoverageDetail(
    string SourceKey,
    bool Expected,
    bool Observed,
    string Status);

public sealed record ComplianceOperationsDeviceSourceCoverageSection(
    IReadOnlyList<string> RequiredSourceKeys,
    IReadOnlyList<string> ObservedSourceKeys,
    IReadOnlyList<ComplianceOperationsDeviceCoverageDetail>
        Sources);

public sealed record ComplianceOperationsDeviceIdentifierDetail(
    Guid Id,
    string IdentifierKind,
    string NormalizedValue,
    string SourceKey,
    string SourceAuthorityKey,
    string SourceObjectId,
    int StrengthRank,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsDeviceSourceDetail(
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
    string? TechnicalMetadataJson,
    IReadOnlyList<ComplianceOperationsDeviceIdentifierDetail>
        Identifiers){
    public ComplianceOperationsSourceDetailPresentation?
        Presentation { get; init; }
}

public sealed record ComplianceOperationsDeviceSoftwareDetail(
    Guid InstallationId,
    Guid ProductId,
    Guid? VersionId,
    string DisplayName,
    string? Publisher,
    string ProductGovernanceStatus,
    string? DisplayVersion,
    string? VersionGovernanceStatus,
    DateTime FirstObservedAtUtc,
    DateTime LastObservedAtUtc);

public sealed record ComplianceOperationsDeviceChangeDetail(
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

public sealed record ComplianceOperationsDeviceScheduledReviewDetail(
    Guid ItemId,
    Guid ScheduledReviewId,
    string? FriendlyNumber,
    string? Title,
    string? ReviewStatus,
    DateTime? ScheduledForUtc,
    DateTime? DueAtUtc,
    string Disposition,
    string? DispositionReason,
    DateTime? DispositionAtUtc,
    string? LinkedWorkKind,
    Guid? LinkedWorkId,
    DateTime UpdatedAtUtc);

public sealed record ComplianceOperationsDeviceLinkedWorkReference(
    string Kind,
    Guid Id,
    string AssociationSource,
    Guid AssociationSourceId);

public sealed record ComplianceOperationsDeviceClassificationHistoryDetail(
    Guid Id,
    string? PreviousClassificationKey,
    string ClassificationKey,
    string? Reason,
    Guid? ChangeReviewId,
    DateTime OccurredAtUtc);

public sealed record ComplianceOperationsDeviceDetailResponse(
    ComplianceOperationsDeviceDetailOverview Overview,
    ComplianceOperationsDeviceIdentityHardware IdentityAndHardware,
    ComplianceOperationsDevicePrimaryUserSection PrimaryUser,
    ComplianceOperationsDeviceSourceCoverageSection SourceCoverage,
    IReadOnlyList<ComplianceOperationsDeviceSourceDetail>?
        SourceDetails,
    IReadOnlyList<ComplianceOperationsDeviceSoftwareDetail>?
        Software,
    IReadOnlyList<ComplianceOperationsDeviceChangeDetail>?
        Changes,
    IReadOnlyList<ComplianceOperationsDeviceScheduledReviewDetail>?
        Reviews,
    IReadOnlyList<ComplianceOperationsDeviceLinkedWorkReference>
        LinkedWork,
    IReadOnlyList<ComplianceOperationsDeviceClassificationHistoryDetail>
        History);

public sealed class ComplianceOperationsDeviceDetailReadService
{
    private static readonly string[] CoverageDisplaySources =
    [
        ComplianceOperationsSourceKeys.Entra,
        ComplianceOperationsSourceKeys.Intune,
        ComplianceOperationsSourceKeys.Defender,
        ComplianceOperationsSourceKeys.Azure
    ];

    public async Task<ComplianceOperationsDeviceDetailResponse>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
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

        if (deviceId == Guid.Empty)
        {
            throw Error(
                400,
                "compliance.devices.device_id_invalid",
                "A valid Device identifier is required.");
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

        var device =
            await db
                .Set<ComplianceDevice>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.Id ==
                            deviceId &&
                        !value.IsDeleted,
                    cancellationToken);

        if (device is null)
        {
            throw Error(
                404,
                "compliance.devices.not_found",
                "The requested Device was not found.");
        }

        var canViewSourceDetails =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Devices.ViewSourceDetails);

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
        var canViewSoftware =
            ComplianceOperationsPermissionCatalog
                .IsGranted(
                    permissions,
                    P.Software.View);

        var canViewChanges =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ChangeReviews.View,
                    ComplianceOperationsChangeCategories.Devices);

        var canViewReviews =
            ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    permissions,
                    P.ScheduledReviews.View,
                    ComplianceOperationsChangeCategories.Devices);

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
                        value.CanonicalObjectId ==
                            deviceId)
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

        var observedMap =
            await ComplianceOperationsDeviceCoverageAutomationService
                .ResolveObservedSourceKeysByDeviceAsync(
                    db,
                    targetOrganizationId,
                    bindings,
                    cancellationToken);

        var observed =
            observedMap.TryGetValue(
                deviceId,
                out var currentObserved)
                ? currentObserved
                : Array.Empty<string>();

        var coverageConfiguration =
            await LoadSettingAsync<
                ComplianceDeviceCoverageRulesConfiguration>(
                    db,
                    targetOrganizationId,
                    ComplianceOperationsSettingsSectionKeys
                        .DeviceCoverageRules,
                    "compliance.devices.coverage_settings_invalid",
                    cancellationToken);

        var requiredSet =
            coverageConfiguration
                .RequiredSourceKeys
                .ToHashSet(
                    StringComparer.Ordinal);

        var observedSet =
            observed
                .ToHashSet(
                    StringComparer.Ordinal);

        var coverageSources =
            CoverageDisplaySources
                .Select(
                    source =>
                    {
                        var expected =
                            requiredSet.Contains(
                                source);

                        var wasObserved =
                            observedSet.Contains(
                                source);

                        var status =
                            !expected
                                ? ComplianceOperationsDeviceReadCoverageStatuses
                                    .NotExpected
                                : wasObserved
                                    ? ComplianceOperationsDeviceReadCoverageStatuses
                                        .Found
                                    : ComplianceOperationsDeviceReadCoverageStatuses
                                        .Missing;

                        return new
                            ComplianceOperationsDeviceCoverageDetail(
                                source,
                                expected,
                                wasObserved,
                                status);
                    })
                .ToArray();

        IReadOnlyList<ComplianceOperationsDeviceSourceDetail>?
            sourceDetails =
                null;

        if (canViewSourceDetails)
        {
            sourceDetails =
                await ProjectSourceDetailsAsync(
                    db,
                    targetOrganizationId,
                    deviceId,
                    bindings,
                    cancellationToken);
        }

        // STEP240OBR32EB_DEVICE_SOURCE_PRESENTATION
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
                                            device.DisplayName,
                                            ComplianceOperationsSourceObjectKinds
                                                .Device,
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
        IReadOnlyList<ComplianceOperationsDeviceSoftwareDetail>?
            software =
                null;

        if (canViewSoftware)
        {
            software =
                await ProjectSoftwareAsync(
                    db,
                    targetOrganizationId,
                    deviceId,
                    cancellationToken);
        }

        ComplianceChangeReview[] changeRows =
            [];

        IReadOnlyList<ComplianceOperationsDeviceChangeDetail>?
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
                                    .Devices &&
                            value.SubjectObjectId ==
                                deviceId)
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
                            new ComplianceOperationsDeviceChangeDetail(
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
            ComplianceOperationsDeviceScheduledReviewDetail>?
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
                            value.SubjectKind ==
                                ComplianceScheduledReviewSubjectKinds
                                    .Device &&
                            value.SubjectObjectId ==
                                deviceId)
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
                    ? new Dictionary<
                        Guid,
                        ComplianceScheduledReview>()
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
                                ComplianceOperationsDeviceScheduledReviewDetail(
                                    item.Id,
                                    item.ScheduledReviewId,
                                    review?.FriendlyNumber,
                                    review?.Title,
                                    review?.Status,
                                    review?.ScheduledForUtc,
                                    review?.DueAtUtc,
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
                        new ComplianceOperationsDeviceLinkedWorkReference(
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
                                    ComplianceOperationsDeviceLinkedWorkReference(
                                        value.LinkedWorkKind!,
                                        value.LinkedWorkId!.Value,
                                        "ScheduledReview",
                                        value.Id)))
                .ToList();

        if (
            permissions.Contains(
                ArtyPermissions.Finding.View))
        {
            var findingLinks =
                await db
                    .Set<AssessmentFindingLink>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.LinkType ==
                                ComplianceOperationsAutomationFindingContracts
                                    .DeviceLinkType &&
                            value.TargetId ==
                                deviceId)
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
                            new ComplianceOperationsDeviceLinkedWorkReference(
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

        var history =
            (
                await db
                    .Set<ComplianceDeviceClassificationHistory>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.ComplianceDeviceId ==
                                deviceId)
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
                        ComplianceOperationsDeviceClassificationHistoryDetail(
                            value.Id,
                            value.PreviousClassificationKey,
                            value.ClassificationKey,
                            value.Reason,
                            value.ChangeReviewId,
                            value.OccurredAtUtc))
            .ToArray();

        return new(
            new(
                device.Id,
                device.DisplayName,
                null,
                false,
                "CanonicalDeviceTypeUnavailable",
                device.ClassificationKey,
                device.Version,
                device.ConcurrencyToken,
                device.FirstObservedAtUtc,
                device.LastObservedAtUtc,
                device.UpdatedAtUtc),
            new(
                device.HostName,
                device.OperatingSystem,
                device.OperatingSystemVersion,
                device.Manufacturer,
                device.Model,
                device.SerialNumber,
                device.HardwareUuid,
                device.FirmwareVersion,
                device.ComplianceState,
                device.EncryptionState,
                device.IntuneLastCheckInAtUtc),
            new(
                false,
                "CanonicalUserDeviceAssociationUnavailable",
                null,
                null),
            new(
                coverageConfiguration
                    .RequiredSourceKeys
                    .OrderBy(
                        value =>
                            value,
                        StringComparer.Ordinal)
                    .ToArray(),
                observed
                    .OrderBy(
                        value =>
                            value,
                        StringComparer.Ordinal)
                    .ToArray(),
                coverageSources),
            sourceDetails,
            software,
            changes,
            reviews,
            linkedWorkResult,
            history);
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsDeviceSourceDetail>>
        ProjectSourceDetailsAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
            IReadOnlyList<ComplianceSourceBinding> bindings,
            CancellationToken cancellationToken)
    {
        var identifiers =
            await db
                .Set<ComplianceDeviceIdentifier>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceDeviceId ==
                            deviceId &&
                        value.IsCurrent)
                .OrderBy(
                    value =>
                        value.SourceKey)
                .ThenBy(
                    value =>
                        value.IdentifierKind)
                .ThenBy(
                    value =>
                        value.NormalizedValue)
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
                                    .Device &&
                            bindingIds.Contains(
                                value.SourceBindingId))
                    .ToArrayAsync(
                        cancellationToken);

        var latestObservationByBinding =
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
                    latestObservationByBinding.TryGetValue(
                        binding.Id,
                        out var observation);

                    var relatedIdentifiers =
                        identifiers
                            .Where(
                                value =>
                                    value.SourceKey ==
                                        binding.SourceKey &&
                                    value.SourceAuthorityKey ==
                                        binding.SourceAuthorityKey &&
                                    value.SourceObjectId ==
                                        binding.SourceObjectId)
                            .Select(
                                value =>
                                    new
                                        ComplianceOperationsDeviceIdentifierDetail(
                                            value.Id,
                                            value.IdentifierKind,
                                            value.NormalizedValue,
                                            value.SourceKey,
                                            value.SourceAuthorityKey,
                                            value.SourceObjectId,
                                            value.StrengthRank,
                                            value.FirstObservedAtUtc,
                                            value.LastObservedAtUtc))
                            .ToArray();

                    return new ComplianceOperationsDeviceSourceDetail(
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
                        observation?.TechnicalMetadataJson,
                        relatedIdentifiers);
                })
            .ToArray();
    }

    private static async Task<
        IReadOnlyList<ComplianceOperationsDeviceSoftwareDetail>>
        ProjectSoftwareAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid deviceId,
            CancellationToken cancellationToken)
    {
        var installations =
            await db
                .Set<ComplianceSoftwareInstallation>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ComplianceDeviceId ==
                            deviceId &&
                        value.IsCurrent)
                .OrderByDescending(
                    value =>
                        value.LastObservedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (installations.Length == 0)
        {
            return [];
        }

        var productIds =
            installations
                .Select(
                    value =>
                        value.ComplianceSoftwareProductId)
                .Distinct()
                .ToArray();

        var versionIds =
            installations
                .Where(
                    value =>
                        value.ComplianceSoftwareVersionId.HasValue)
                .Select(
                    value =>
                        value.ComplianceSoftwareVersionId!.Value)
                .Distinct()
                .ToArray();

        var products =
            (
                await db
                    .Set<ComplianceSoftwareProduct>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            productIds.Contains(
                                value.Id) &&
                            !value.IsDeleted)
                    .ToArrayAsync(
                        cancellationToken)
            )
            .ToDictionary(
                value =>
                    value.Id);

        var versions =
            versionIds.Length == 0
                ? new Dictionary<
                    Guid,
                    ComplianceSoftwareVersion>()
                : (
                    await db
                        .Set<ComplianceSoftwareVersion>()
                        .AsNoTracking()
                        .Where(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                versionIds.Contains(
                                    value.Id) &&
                                !value.IsDeleted)
                        .ToArrayAsync(
                            cancellationToken)
                )
                .ToDictionary(
                    value =>
                        value.Id);

        var result =
            new List<ComplianceOperationsDeviceSoftwareDetail>();

        foreach (var installation in installations)
        {
            if (
                !products.TryGetValue(
                    installation.ComplianceSoftwareProductId,
                    out var product))
            {
                continue;
            }

            ComplianceSoftwareVersion? version =
                null;

            if (installation.ComplianceSoftwareVersionId.HasValue)
            {
                versions.TryGetValue(
                    installation.ComplianceSoftwareVersionId.Value,
                    out version);
            }

            result.Add(
                new(
                    installation.Id,
                    product.Id,
                    version?.Id,
                    product.DisplayName,
                    product.Publisher,
                    product.GovernanceStatus,
                    version?.DisplayVersion,
                    version?.GovernanceStatus,
                    installation.FirstObservedAtUtc,
                    installation.LastObservedAtUtc));
        }

        return result
            .OrderBy(
                value =>
                    value.DisplayName,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(
                value =>
                    value.DisplayVersion,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(
                value =>
                    value.InstallationId)
            .ToArray();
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
                "Device detail cannot evaluate the effective Compliance Operations settings.");
        }
    }

    private static bool CanViewLinkedWork(
        IReadOnlySet<string> permissions,
        string kind)
    {
        var requiredPermission =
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
            requiredPermission is not null &&
            permissions.Contains(
                requiredPermission);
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
}