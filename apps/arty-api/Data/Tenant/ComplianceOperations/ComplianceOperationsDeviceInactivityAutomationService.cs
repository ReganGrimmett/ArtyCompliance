using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Findings;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ComplianceOperationsDeviceInactivityAutomationResult(
        int Examined,
        int Activated,
        int EvidenceUpdated,
        int Resolved,
        int FindingsCreated,
        int DeviceLinksCreated,
        int AssignmentsUpdated);

public static class ComplianceOperationsDeviceInactivityRules
{
    public const string IntuneActivityBasis =
        "IntuneLastCheckIn";

    public const string ObservationActivityBasis =
        "LastObserved";

    public static string BuildConditionKey(
        Guid deviceId,
        int inactiveDays)
    {
        if (deviceId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deviceId));
        }

        if (
            inactiveDays < 1 ||
            inactiveDays > 3650)
        {
            throw new ArgumentOutOfRangeException(
                nameof(inactiveDays));
        }

        return
            $"{ComplianceOperationsAutomationRuleKeys.DeviceInactive}:" +
            $"{deviceId:N}:days:{inactiveDays}";
    }

    public static DateTime ResolveActivityAtUtc(
        ComplianceDevice device)
    {
        ArgumentNullException.ThrowIfNull(
            device);

        return NormalizeUtc(
            device.IntuneLastCheckInAtUtc ??
            device.LastObservedAtUtc);
    }

    public static string ResolveActivityBasis(
        ComplianceDevice device)
    {
        ArgumentNullException.ThrowIfNull(
            device);

        return device.IntuneLastCheckInAtUtc.HasValue
            ? IntuneActivityBasis
            : ObservationActivityBasis;
    }

    public static string ComputeEvidenceFingerprint(
        Guid deviceId,
        int inactiveDays,
        DateTime activityAtUtc,
        string activityBasis,
        bool isDeleted)
    {
        if (deviceId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(deviceId));
        }

        if (
            inactiveDays < 1 ||
            inactiveDays > 3650)
        {
            throw new ArgumentOutOfRangeException(
                nameof(inactiveDays));
        }

        if (string.IsNullOrWhiteSpace(
                activityBasis))
        {
            throw new ArgumentException(
                "Device inactivity activity basis is required.",
                nameof(activityBasis));
        }

        var identity =
            string.Join(
                "\n",
                deviceId.ToString("N"),
                inactiveDays.ToString(
                    CultureInfo.InvariantCulture),
                NormalizeUtc(
                        activityAtUtc)
                    .ToString(
                        "O",
                        CultureInfo.InvariantCulture),
                activityBasis.Trim(),
                isDeleted
                    ? "deleted"
                    : "live");

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
            .ToLowerInvariant();
    }

    private static DateTime NormalizeUtc(
        DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc =>
                value,

            DateTimeKind.Local =>
                value.ToUniversalTime(),

            _ =>
                DateTime.SpecifyKind(
                    value,
                    DateTimeKind.Utc)
        };
}

/*
 * STEP240GDB_DEVICE_INACTIVITY_AUTOMATION
 *
 * One durable condition exists for one canonical Device and one
 * configured inactivity threshold.
 */
public sealed class
    ComplianceOperationsDeviceInactivityAutomationService
{
    private const string InactivityDisplayName =
        "Inactivity Rules";

    private const string ResponsibilitiesDisplayName =
        "Responsibilities";

    private readonly
        ComplianceOperationsAutomationFindingService
        _findingService;

    public ComplianceOperationsDeviceInactivityAutomationService(
        ComplianceOperationsAutomationFindingService?
            findingService = null)
    {
        _findingService =
            findingService ??
            new ComplianceOperationsAutomationFindingService();
    }

    public async Task<
        ComplianceOperationsDeviceInactivityAutomationResult>
        EvaluateTargetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        RequireTarget(
            targetOrganizationId);

        RequireUtc(
            evaluatedAtUtc);

        var settings =
            new ComplianceOperationsSettingsTenantService(
                db);

        var inactivitySection =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .InactivityRules,
                InactivityDisplayName,
                cancellationToken);

        var configuration =
            inactivitySection.Configuration
                .Deserialize<
                    ComplianceInactivityRulesConfiguration>(
                        ComplianceOperationsSettingsDefaults
                            .JsonOptions)
            ??
            throw new InvalidOperationException(
                "Compliance Operations inactivity settings could not be deserialized.");

        return await EvaluateTargetWithConfigurationAsync(
            db,
            targetOrganizationId,
            configuration,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsDeviceInactivityAutomationResult>
        EvaluateTargetWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceInactivityRulesConfiguration
                configuration,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            configuration);

        var responsibilities =
            await LoadResponsibilitiesAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        return await EvaluateTargetWithConfigurationAsync(
            db,
            targetOrganizationId,
            configuration,
            responsibilities,
            evaluatedAtUtc,
            cancellationToken);
    }

    internal async Task<
        ComplianceOperationsDeviceInactivityAutomationResult>
        EvaluateTargetWithConfigurationAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            ComplianceInactivityRulesConfiguration
                configuration,
            ComplianceResponsibilitiesConfiguration
                responsibilities,
            DateTime evaluatedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            configuration);

        ArgumentNullException.ThrowIfNull(
            responsibilities);

        RequireTarget(
            targetOrganizationId);

        RequireUtc(
            evaluatedAtUtc);

        if (
            configuration.DeviceInactiveDays.HasValue &&
            (
                configuration.DeviceInactiveDays.Value < 1 ||
                configuration.DeviceInactiveDays.Value > 3650
            ))
        {
            throw new ArgumentOutOfRangeException(
                nameof(
                    configuration.DeviceInactiveDays));
        }

        configuration.ExcludedCanonicalDeviceIds ??=
            [];

        var excluded =
            configuration
                .ExcludedCanonicalDeviceIds
                .ToHashSet();

        if (excluded.Contains(Guid.Empty))
        {
            throw new InvalidOperationException(
                "Device inactivity exclusions contain an invalid canonical Device identifier.");
        }

        var devices =
            await db
                .Set<ComplianceDevice>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId)
                .ToListAsync(
                    cancellationToken);

        var conditions =
            await db
                .Set<ComplianceAutomationCondition>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.RuleKey ==
                            ComplianceOperationsAutomationRuleKeys
                                .DeviceInactive &&
                        value.SubjectKind ==
                            ComplianceOperationsAutomationSubjectKinds
                                .Device)
                .ToListAsync(
                    cancellationToken);

        var examined =
            devices.Count;

        var activated =
            0;

        var evidenceUpdated =
            0;

        var resolved =
            0;

        var findingsCreated =
            0;

        var linksCreated =
            0;

        var assignmentsUpdated =
            0;

        if (
            !configuration.RequireReview ||
            !configuration.DeviceInactiveDays.HasValue)
        {
            foreach (
                var condition
                in conditions.Where(
                    IsActive))
            {
                ResolveCondition(
                    db,
                    condition,
                    configuration.RequireReview
                        ? "DeviceInactiveDaysNotConfigured"
                        : "ReviewNotRequired",
                    evaluatedAtUtc);

                resolved++;
            }

            return new(
                examined,
                activated,
                evidenceUpdated,
                resolved,
                findingsCreated,
                linksCreated,
                assignmentsUpdated);
        }

        var inactiveDays =
            configuration.DeviceInactiveDays.Value;

        var thresholdAtUtc =
            evaluatedAtUtc.AddDays(
                -inactiveDays);

        var assignedPrincipal =
            ResolveConfiguredResponsibility(
                responsibilities);

        var deviceIds =
            devices
                .Select(
                    value =>
                        value.Id)
                .ToHashSet();

        foreach (
            var orphaned
            in conditions.Where(
                value =>
                    IsActive(value) &&
                    !deviceIds.Contains(
                        value.SubjectObjectId)))
        {
            ResolveCondition(
                db,
                orphaned,
                "CanonicalDeviceNoLongerExists",
                evaluatedAtUtc);

            resolved++;
        }

        foreach (var device in devices)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var conditionKey =
                ComplianceOperationsDeviceInactivityRules
                    .BuildConditionKey(
                        device.Id,
                        inactiveDays);

            foreach (
                var superseded
                in conditions.Where(
                    value =>
                        value.SubjectObjectId ==
                            device.Id &&
                        IsActive(value) &&
                        !string.Equals(
                            value.ConditionKey,
                            conditionKey,
                            StringComparison.Ordinal)))
            {
                ResolveCondition(
                    db,
                    superseded,
                    "ConfiguredThresholdChanged",
                    evaluatedAtUtc);

                resolved++;
            }

            var condition =
                conditions.SingleOrDefault(
                    value =>
                        string.Equals(
                            value.ConditionKey,
                            conditionKey,
                            StringComparison.Ordinal));

            if (excluded.Contains(device.Id))
            {
                if (
                    condition is not null &&
                    IsActive(condition))
                {
                    ResolveCondition(
                        db,
                        condition,
                        "DeviceExcluded",
                        evaluatedAtUtc);

                    resolved++;
                }

                continue;
            }

            var activityAtUtc =
                ComplianceOperationsDeviceInactivityRules
                    .ResolveActivityAtUtc(
                        device);

            var activityBasis =
                ComplianceOperationsDeviceInactivityRules
                    .ResolveActivityBasis(
                        device);

            if (activityAtUtc > thresholdAtUtc)
            {
                if (
                    condition is not null &&
                    IsActive(condition))
                {
                    ResolveCondition(
                        db,
                        condition,
                        "DeviceActivityRecovered",
                        evaluatedAtUtc);

                    resolved++;
                }

                continue;
            }

            var fingerprint =
                ComplianceOperationsDeviceInactivityRules
                    .ComputeEvidenceFingerprint(
                        device.Id,
                        inactiveDays,
                        activityAtUtc,
                        activityBasis,
                        device.IsDeleted);

            var detailsJson =
                JsonSerializer.Serialize(
                    new
                    {
                        deviceId =
                            device.Id,

                        deviceDisplayName =
                            device.DisplayName,

                        device.IsDeleted,

                        inactiveDays,

                        thresholdAtUtc,

                        activityAtUtc,

                        activityBasis,

                        intuneLastCheckInAtUtc =
                            device.IntuneLastCheckInAtUtc,

                        lastObservedAtUtc =
                            device.LastObservedAtUtc,

                        requireReview =
                            configuration.RequireReview
                    });

            if (condition is null)
            {
                condition =
                    new ComplianceAutomationCondition
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        ConditionKey =
                            conditionKey,

                        RuleKey =
                            ComplianceOperationsAutomationRuleKeys
                                .DeviceInactive,

                        SubjectKind =
                            ComplianceOperationsAutomationSubjectKinds
                                .Device,

                        SubjectObjectId =
                            device.Id,

                        RelatedObjectKind =
                            null,

                        RelatedObjectId =
                            null,

                        State =
                            ComplianceOperationsAutomationConditionStates
                                .Active,

                        LastEvidenceFingerprint =
                            fingerprint,

                        LastDetailsJson =
                            detailsJson,

                        FirstDetectedAtUtc =
                            evaluatedAtUtc,

                        LastDetectedAtUtc =
                            evaluatedAtUtc,

                        ResolvedAtUtc =
                            null,

                        Version =
                            1,

                        ConcurrencyToken =
                            Guid.NewGuid(),

                        CreatedAtUtc =
                            evaluatedAtUtc,

                        UpdatedAtUtc =
                            evaluatedAtUtc
                    };

                db.Set<ComplianceAutomationCondition>()
                    .Add(condition);

                conditions.Add(condition);

                AddConditionEvent(
                    db,
                    condition,
                    ComplianceOperationsAutomationConditionEventTypes
                        .Detected,
                    detailsJson,
                    evaluatedAtUtc);

                activated++;
            }
            else if (!IsActive(condition))
            {
                condition.State =
                    ComplianceOperationsAutomationConditionStates
                        .Active;

                condition.LastEvidenceFingerprint =
                    fingerprint;

                condition.LastDetailsJson =
                    detailsJson;

                condition.LastDetectedAtUtc =
                    evaluatedAtUtc;

                condition.ResolvedAtUtc =
                    null;

                condition.Version++;

                condition.ConcurrencyToken =
                    Guid.NewGuid();

                condition.UpdatedAtUtc =
                    evaluatedAtUtc;

                AddConditionEvent(
                    db,
                    condition,
                    ComplianceOperationsAutomationConditionEventTypes
                        .Detected,
                    detailsJson,
                    evaluatedAtUtc);

                activated++;
            }
            else if (
                !string.Equals(
                    condition.LastEvidenceFingerprint,
                    fingerprint,
                    StringComparison.Ordinal))
            {
                condition.LastEvidenceFingerprint =
                    fingerprint;

                condition.LastDetailsJson =
                    detailsJson;

                condition.LastDetectedAtUtc =
                    evaluatedAtUtc;

                condition.Version++;

                condition.ConcurrencyToken =
                    Guid.NewGuid();

                condition.UpdatedAtUtc =
                    evaluatedAtUtc;

                AddConditionEvent(
                    db,
                    condition,
                    ComplianceOperationsAutomationConditionEventTypes
                        .EvidenceUpdated,
                    detailsJson,
                    evaluatedAtUtc);

                evidenceUpdated++;
            }

            var hadFinding =
                condition.FindingId.HasValue;

            var finding =
                await _findingService
                    .PrepareFindingAsync(
                        db,
                        targetOrganizationId,
                        condition,
                        $"Inactive or no longer detected device requires review: {device.DisplayName}",
                        $"Device '{device.DisplayName}' exceeded the configured {inactiveDays}-day inactivity/no-longer-detected threshold. Effective activity was {activityAtUtc:O} using {activityBasis}.",
                        "Inactive or no-longer-detected devices can represent unmanaged, stale, lost, retired, or otherwise unaccounted-for assets.",
                        "Validate the device disposition, confirm whether it remains authorized and managed, and document the resulting remediation or retirement decision.",
                        null,
                        evaluatedAtUtc,
                        cancellationToken);

            if (!hadFinding)
            {
                findingsCreated++;
            }

            if (
                ApplyConfiguredAssignment(
                    db,
                    finding,
                    assignedPrincipal,
                    targetOrganizationId,
                    evaluatedAtUtc))
            {
                assignmentsUpdated++;
            }

            if (
                await EnsureDeviceLinkAsync(
                    db,
                    finding,
                    device,
                    targetOrganizationId,
                    evaluatedAtUtc,
                    cancellationToken))
            {
                linksCreated++;
            }
        }

        return new(
            examined,
            activated,
            evidenceUpdated,
            resolved,
            findingsCreated,
            linksCreated,
            assignmentsUpdated);
    }

    private static bool ApplyConfiguredAssignment(
        TenantDbContext db,
        AssessmentFinding finding,
        ComplianceSettingsPrincipalReference?
            principal,
        Guid targetOrganizationId,
        DateTime nowUtc)
    {
        var nextKind =
            principal?.Kind;

        var nextOrganizationId =
            principal?.OrganizationId;

        var nextPrincipalId =
            principal?.Id;

        if (principal is not null)
        {
            if (
                principal.OrganizationId ==
                    Guid.Empty ||
                principal.Id ==
                    Guid.Empty ||
                (
                    !string.Equals(
                        principal.Kind,
                        ComplianceSettingsPrincipalKinds
                            .User,
                        StringComparison.Ordinal) &&
                    !string.Equals(
                        principal.Kind,
                        ComplianceSettingsPrincipalKinds
                            .Role,
                        StringComparison.Ordinal)
                ))
            {
                throw new InvalidOperationException(
                    "Configured Device responsibility principal is invalid.");
            }
        }

        if (
            string.Equals(
                finding.AssignedPrincipalKind,
                nextKind,
                StringComparison.Ordinal) &&
            finding.AssignedPrincipalOrganizationId ==
                nextOrganizationId &&
            finding.AssignedPrincipalId ==
                nextPrincipalId)
        {
            return false;
        }

        var before =
            new
            {
                finding.AssignedPrincipalKind,
                finding.AssignedPrincipalOrganizationId,
                finding.AssignedPrincipalId
            };

        finding.AssignedPrincipalKind =
            nextKind;

        finding.AssignedPrincipalOrganizationId =
            nextOrganizationId;

        finding.AssignedPrincipalId =
            nextPrincipalId;

        finding.UpdatedByUserId =
            null;

        finding.UpdatedAtUtc =
            nowUtc;

        finding.ConcurrencyToken =
            Guid.NewGuid();

        AddFindingHistory(
            db,
            finding,
            targetOrganizationId,
            "AutomationResponsibilityUpdated",
            new
            {
                before,
                after =
                    new
                    {
                        finding.AssignedPrincipalKind,
                        finding.AssignedPrincipalOrganizationId,
                        finding.AssignedPrincipalId
                    }
            },
            nowUtc);

        return true;
    }

    private static async Task<bool>
        EnsureDeviceLinkAsync(
            TenantDbContext db,
            AssessmentFinding finding,
            ComplianceDevice device,
            Guid targetOrganizationId,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        var localExists =
            db.Set<AssessmentFindingLink>()
                .Local
                .Any(
                    value =>
                        value.FindingId ==
                            finding.Id &&
                        value.LinkType ==
                            ComplianceOperationsAutomationFindingContracts
                                .DeviceLinkType &&
                        value.TargetId ==
                            device.Id);

        if (localExists)
        {
            return false;
        }

        var persistedExists =
            await db
                .Set<AssessmentFindingLink>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.FindingId ==
                            finding.Id &&
                        value.LinkType ==
                            ComplianceOperationsAutomationFindingContracts
                                .DeviceLinkType &&
                        value.TargetId ==
                            device.Id,
                    cancellationToken);

        if (persistedExists)
        {
            return false;
        }

        db.Set<AssessmentFindingLink>()
            .Add(
                new AssessmentFindingLink
                {
                    FindingId =
                        finding.Id,

                    LinkType =
                        ComplianceOperationsAutomationFindingContracts
                            .DeviceLinkType,

                    TargetId =
                        device.Id,

                    TargetVersionId =
                        null,

                    TargetStableKey =
                        device.Id.ToString("N"),

                    RelationshipType =
                        FindingRelationshipTypes
                            .RelatesTo,

                    Notes =
                        "Linked automatically by the Compliance Operations device inactivity rule.",

                    SortOrder =
                        0,

                    CreatedByUserId =
                        null,

                    CreatedAtUtc =
                        nowUtc
                });

        AddFindingHistory(
            db,
            finding,
            targetOrganizationId,
            "AutomationDeviceLinked",
            new
            {
                linkType =
                    ComplianceOperationsAutomationFindingContracts
                        .DeviceLinkType,

                targetDeviceId =
                    device.Id
            },
            nowUtc);

        return true;
    }

    private static ComplianceSettingsPrincipalReference?
        ResolveConfiguredResponsibility(
            ComplianceResponsibilitiesConfiguration
                responsibilities)
    {
        var area =
            responsibilities.Areas
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.OperationalArea,
                            ComplianceOperationsAutomationFindingContracts
                                .DeviceResponsibilityArea,
                            StringComparison.Ordinal));

        if (area is null)
        {
            return null;
        }

        if (area.PrimaryReviewer is not null)
        {
            return area.PrimaryReviewer;
        }

        if (area.BackupReviewer is not null)
        {
            return area.BackupReviewer;
        }

        return area.ReviewerRoles
            .OrderBy(
                value =>
                    value.OrganizationId)
            .ThenBy(
                value =>
                    value.Id)
            .FirstOrDefault();
    }

    private static async Task<
        ComplianceResponsibilitiesConfiguration>
        LoadResponsibilitiesAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var settings =
            new ComplianceOperationsSettingsTenantService(
                db);

        var section =
            await settings.GetSectionAsync(
                targetOrganizationId,
                ComplianceOperationsSettingsSectionKeys
                    .Responsibilities,
                ResponsibilitiesDisplayName,
                cancellationToken);

        return section.Configuration
                   .Deserialize<
                       ComplianceResponsibilitiesConfiguration>(
                           ComplianceOperationsSettingsDefaults
                               .JsonOptions)
               ??
               throw new InvalidOperationException(
                   "Compliance Operations responsibilities settings could not be deserialized.");
    }

    private static void ResolveCondition(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        string reason,
        DateTime nowUtc)
    {
        if (!IsActive(condition))
        {
            return;
        }

        condition.State =
            ComplianceOperationsAutomationConditionStates
                .Resolved;

        condition.ResolvedAtUtc =
            nowUtc;

        condition.Version++;

        condition.ConcurrencyToken =
            Guid.NewGuid();

        condition.UpdatedAtUtc =
            nowUtc;

        AddConditionEvent(
            db,
            condition,
            ComplianceOperationsAutomationConditionEventTypes
                .Resolved,
            JsonSerializer.Serialize(
                new
                {
                    reason,
                    condition.LastEvidenceFingerprint,
                    condition.FindingId
                }),
            nowUtc);
    }

    private static void AddConditionEvent(
        TenantDbContext db,
        ComplianceAutomationCondition condition,
        string eventType,
        string detailsJson,
        DateTime occurredAtUtc)
    {
        db.Set<ComplianceAutomationConditionEvent>()
            .Add(
                new ComplianceAutomationConditionEvent
                {
                    TargetOrganizationId =
                        condition.TargetOrganizationId,

                    AutomationConditionId =
                        condition.Id,

                    EventType =
                        eventType,

                    RuleKey =
                        condition.RuleKey,

                    SubjectKind =
                        condition.SubjectKind,

                    SubjectObjectId =
                        condition.SubjectObjectId,

                    RelatedObjectKind =
                        condition.RelatedObjectKind,

                    RelatedObjectId =
                        condition.RelatedObjectId,

                    FindingId =
                        condition.FindingId,

                    DetailsJson =
                        detailsJson,

                    OccurredAtUtc =
                        occurredAtUtc
                });
    }

    private static void AddFindingHistory(
        TenantDbContext db,
        AssessmentFinding finding,
        Guid targetOrganizationId,
        string action,
        object details,
        DateTime nowUtc)
    {
        db.Set<AssessmentFindingHistory>()
            .Add(
                new AssessmentFindingHistory
                {
                    FindingId =
                        finding.Id,

                    Action =
                        action,

                    FromState =
                        finding.LifecycleState,

                    ToState =
                        finding.LifecycleState,

                    SnapshotJson =
                        JsonSerializer.Serialize(
                            new
                            {
                                finding.Id,
                                finding.AssessmentId,
                                finding.ReferenceCode,
                                finding.LifecycleState,
                                finding.SourceType,
                                finding.SourceReference,
                                finding.AssignedPrincipalKind,
                                finding.AssignedPrincipalOrganizationId,
                                finding.AssignedPrincipalId,
                                finding.ConcurrencyToken
                            }),

                    DetailJson =
                        JsonSerializer.Serialize(
                            details),

                    ActorUserId =
                        null,

                    ActorOrganizationId =
                        null,

                    TargetOrganizationId =
                        targetOrganizationId,

                    AccessPath =
                        "System",

                    Designation =
                        null,

                    AccessGrantId =
                        null,

                    CreatedAtUtc =
                        nowUtc
                });
    }

    private static bool IsActive(
        ComplianceAutomationCondition condition) =>
        string.Equals(
            condition.State,
            ComplianceOperationsAutomationConditionStates
                .Active,
            StringComparison.Ordinal);

    private static void RequireTarget(
        Guid targetOrganizationId)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetOrganizationId));
        }
    }

    private static void RequireUtc(
        DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException(
                "Device inactivity evaluation time must be UTC.",
                nameof(value));
        }
    }
}