using System.Security.Cryptography;
using System.Text;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceOperationsChangeCategories
{
    public const string Users = "Users";
    public const string Devices = "Devices";
    public const string Groups = "Groups";
    public const string PrivilegedAccess = "PrivilegedAccess";
    public const string ServiceAccounts = "ServiceAccounts";
    public const string Software = "Software";
}

public static class ComplianceOperationsNormalizedChangeStates
{
    public const string Pending = "Pending";
    public const string Materialized = "Materialized";
    public const string Suppressed = "Suppressed";
    public const string Failed = "Failed";
}

public static class ComplianceOperationsChangeReviewStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Declined = "Declined";
    public const string Resolved = "Resolved";
}

public static class ComplianceOperationsChangeReviewRecipientSources
{
    public const string AlertRule = "AlertRule";
    public const string Responsibility = "Responsibility";
}

public static class ComplianceOperationsChangeReviewEventTypes
{
    public const string Generated = "Generated";
    public const string Viewed = "Viewed";
    public const string Approved = "Approved";
    public const string Declined = "Declined";
    public const string Resolved = "Resolved";
    public const string SupportCaseAssociated = "SupportCaseAssociated";
    public const string LinkedWorkAssociated = "LinkedWorkAssociated";
}

public static class ComplianceOperationsLinkedWorkKinds
{
    public const string Task = "Task";
    public const string Finding = "Finding";
    public const string Poam = "POAM";
}

public static class ComplianceOperationsAutomationChangeContracts
{
    public const string SourceKey =
        "ComplianceOperationsAutomation";

    public const string SourceAuthorityKey =
        "System";

    public static string BuildIdempotencyKey(
        Guid automationConditionId,
        int activationVersion,
        string changeType)
    {
        if (automationConditionId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(automationConditionId));
        }

        if (activationVersion < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(activationVersion));
        }

        if (string.IsNullOrWhiteSpace(changeType))
        {
            throw new ArgumentException(
                "Automation change type is required.",
                nameof(changeType));
        }

        return
            $"automation-change:{automationConditionId:N}:" +
            $"{activationVersion}:{changeType.Trim()}";
    }

    public static string ComputeTransitionFingerprint(
        Guid automationConditionId,
        int activationVersion,
        Guid subjectObjectId,
        string changeType,
        string afterSnapshotJson)
    {
        if (automationConditionId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(automationConditionId));
        }

        if (activationVersion < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(activationVersion));
        }

        if (subjectObjectId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(subjectObjectId));
        }

        if (string.IsNullOrWhiteSpace(changeType))
        {
            throw new ArgumentException(
                "Automation change type is required.",
                nameof(changeType));
        }

        ArgumentNullException.ThrowIfNull(
            afterSnapshotJson);

        var material =
            string.Join(
                "\u001f",
                automationConditionId.ToString("D"),
                activationVersion.ToString(
                    System.Globalization.CultureInfo
                        .InvariantCulture),
                subjectObjectId.ToString("D"),
                changeType.Trim(),
                afterSnapshotJson);

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        material)))
            .ToLowerInvariant();
    }

    public static bool IsAutomationLineage(
        ComplianceNormalizedChange change)
    {
        ArgumentNullException.ThrowIfNull(
            change);

        // STEP240OBR32FC1_IsAutomationLineage
        if (ComplianceOperationsClassificationChangeContracts.HasClassificationReference(change))
        {
            return false;
        }


        return
            change.AutomationConditionId.HasValue &&
            !change.SourceBindingId.HasValue &&
            !change.BeforeObservationId.HasValue &&
            !change.TriggerObservationId.HasValue &&
            string.Equals(
                change.SourceKey,
                SourceKey,
                StringComparison.Ordinal) &&
            string.Equals(
                change.SourceAuthorityKey,
                SourceAuthorityKey,
                StringComparison.Ordinal);
    }
}
public static class ComplianceOperationsGovernanceChangeContracts
{
    public const string SourceKey =
        "ComplianceOperationsGovernance";

    public const string SourceAuthorityKey =
        "System";

    public static string BuildIdempotencyKey(
        Guid softwareGovernanceHistoryId,
        string changeType)
    {
        if (softwareGovernanceHistoryId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(softwareGovernanceHistoryId));
        }

        if (string.IsNullOrWhiteSpace(changeType))
        {
            throw new ArgumentException(
                "Governance change type is required.",
                nameof(changeType));
        }

        return
            $"governance-change:{softwareGovernanceHistoryId:N}:" +
            changeType.Trim();
    }

    public static string ComputeTransitionFingerprint(
        Guid softwareGovernanceHistoryId,
        Guid subjectObjectId,
        string changeType,
        string beforeSnapshotJson,
        string afterSnapshotJson)
    {
        if (softwareGovernanceHistoryId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(softwareGovernanceHistoryId));
        }

        if (subjectObjectId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(subjectObjectId));
        }

        if (string.IsNullOrWhiteSpace(changeType))
        {
            throw new ArgumentException(
                "Governance change type is required.",
                nameof(changeType));
        }

        ArgumentNullException.ThrowIfNull(
            beforeSnapshotJson);

        ArgumentNullException.ThrowIfNull(
            afterSnapshotJson);

        var material =
            string.Join(
                "\u001f",
                softwareGovernanceHistoryId.ToString("D"),
                subjectObjectId.ToString("D"),
                changeType.Trim(),
                beforeSnapshotJson,
                afterSnapshotJson);

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        material)))
            .ToLowerInvariant();
    }

    public static bool IsSoftwareGovernanceLineage(
        ComplianceNormalizedChange change)
    {
        ArgumentNullException.ThrowIfNull(
            change);

        // STEP240OBR32FC1_IsSoftwareGovernanceLineage
        if (ComplianceOperationsClassificationChangeContracts.HasClassificationReference(change))
        {
            return false;
        }


        return
            change.SoftwareGovernanceHistoryId.HasValue &&
            !change.AutomationConditionId.HasValue &&
            !change.SourceBindingId.HasValue &&
            !change.BeforeObservationId.HasValue &&
            !change.TriggerObservationId.HasValue &&
            string.Equals(
                change.SourceKey,
                SourceKey,
                StringComparison.Ordinal) &&
            string.Equals(
                change.SourceAuthorityKey,
                SourceAuthorityKey,
                StringComparison.Ordinal);
    }
}
public static class
    ComplianceOperationsChangeReviewNotificationContracts
{
    public const string SourceType =
        "ComplianceChangeReview";
}
public static class ComplianceOperationsChangeDetectionRules
{
    private static readonly IReadOnlySet<string>
        SourceDrivenTypes =
            new HashSet<string>(
                new[]
                {
                    "users.new",
                    "users.disabled",
                    "users.deleted",
                    "users.re-enabled",
                    "users.license-changed",
                    "users.user-type-changed",
                    "users.guest-changed",
                    "users.profile-changed",

                    "groups.member-added",
                    "groups.member-removed",
                    "groups.owner-changed",
                    "groups.privileged-assignment-changed",
                    "groups.sharepoint-access-changed",

                    "privileged.directory-role-changed",
                    "privileged.azure-rbac-changed",
                    "privileged.pim-assignment-state-changed",
                    "privileged.assignment-path-changed",

                    "devices.new",
                    "devices.deleted",

                    "software.new-product",
                    "software.version-detected"
                },
                StringComparer.Ordinal);

    public static IReadOnlySet<string>
        SourceDrivenChangeTypes =>
            SourceDrivenTypes;

    public static bool IsSourceDrivenChangeType(
        string changeType) =>
        !string.IsNullOrWhiteSpace(changeType) &&
        SourceDrivenTypes.Contains(
            changeType.Trim());

    public static string CategoryFor(
        string changeType)
    {
        if (string.IsNullOrWhiteSpace(changeType))
        {
            throw new ArgumentException(
                "Change type is required.",
                nameof(changeType));
        }

        var normalized =
            changeType.Trim();

        if (!SourceDrivenTypes.Contains(normalized))
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeType),
                changeType,
                "Change type is not a source-driven Compliance Operations change type.");
        }

        if (normalized.StartsWith(
                "users.",
                StringComparison.Ordinal))
        {
            return ComplianceOperationsChangeCategories.Users;
        }

        if (normalized.StartsWith(
                "devices.",
                StringComparison.Ordinal))
        {
            return ComplianceOperationsChangeCategories.Devices;
        }

        if (normalized.StartsWith(
                "groups.",
                StringComparison.Ordinal))
        {
            return ComplianceOperationsChangeCategories.Groups;
        }

        if (normalized.StartsWith(
                "privileged.",
                StringComparison.Ordinal))
        {
            return ComplianceOperationsChangeCategories
                .PrivilegedAccess;
        }

        if (normalized.StartsWith(
                "service-accounts.",
                StringComparison.Ordinal))
        {
            return ComplianceOperationsChangeCategories
                .ServiceAccounts;
        }

        if (normalized.StartsWith(
                "software.",
                StringComparison.Ordinal))
        {
            return ComplianceOperationsChangeCategories.Software;
        }

        throw new ArgumentOutOfRangeException(
            nameof(changeType),
            changeType,
            "Change type does not map to a canonical Compliance Operations category.");
    }

    public static string BuildIdempotencyKey(
        Guid triggerObservationId,
        string changeType)
    {
        if (triggerObservationId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(triggerObservationId),
                triggerObservationId,
                "Trigger observation identifier is required.");
        }

        if (!IsSourceDrivenChangeType(changeType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeType),
                changeType,
                "Change type is not supported for source-driven detection.");
        }

        return
            $"change:{triggerObservationId:N}:{changeType.Trim()}";
    }

    public static string ComputeTransitionFingerprint(
        string changeType,
        Guid subjectObjectId,
        string? beforeSnapshotJson,
        string? afterSnapshotJson)
    {
        if (subjectObjectId == Guid.Empty)
        {
            throw new ArgumentOutOfRangeException(
                nameof(subjectObjectId),
                subjectObjectId,
                "Subject object identifier is required.");
        }

        if (!IsSourceDrivenChangeType(changeType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(changeType),
                changeType,
                "Change type is not supported for source-driven detection.");
        }

        var material =
            string.Join(
                "\u001f",
                changeType.Trim(),
                subjectObjectId.ToString("D"),
                beforeSnapshotJson ?? string.Empty,
                afterSnapshotJson ?? string.Empty);

        return
            Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            material)))
                .ToLowerInvariant();
    }
}

public sealed class ComplianceNormalizedChange
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public string IdempotencyKey { get; set; } =
        string.Empty;

    public string ChangeType { get; set; } =
        string.Empty;

    public string CategoryKey { get; set; } =
        string.Empty;

    public string SubjectObjectKind { get; set; } =
        string.Empty;

    public Guid SubjectObjectId { get; set; }

    public Guid? AutomationConditionId { get; set; }

    public Guid? SoftwareGovernanceHistoryId { get; set; }

    public Guid? ServiceAccountGovernanceHistoryId { get; set; }

    public Guid? UserClassificationHistoryId { get; set; }

    public Guid? DeviceClassificationHistoryId { get; set; }

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public Guid? SourceBindingId { get; set; }

    public Guid? BeforeObservationId { get; set; }

    public Guid? TriggerObservationId { get; set; }

    public string? BeforeSnapshotJson { get; set; }

    public string? AfterSnapshotJson { get; set; }

    public string TransitionFingerprint { get; set; } =
        string.Empty;

    public DateTime DetectedAtUtc { get; set; } =
        DateTime.UtcNow;

    public string ProcessingState { get; set; } =
        ComplianceOperationsNormalizedChangeStates.Pending;

    public string? ProcessingFailureCode { get; set; }

    public DateTime? ProcessedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceChangeReview
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public string FriendlyNumber { get; set; } =
        string.Empty;

    public Guid NormalizedChangeId { get; set; }

    public string ChangeType { get; set; } =
        string.Empty;

    public string CategoryKey { get; set; } =
        string.Empty;

    public string SubjectObjectKind { get; set; } =
        string.Empty;

    public Guid SubjectObjectId { get; set; }

    public Guid? AutomationConditionId { get; set; }

    public Guid? SoftwareGovernanceHistoryId { get; set; }

    public Guid? ServiceAccountGovernanceHistoryId { get; set; }

    public Guid? UserClassificationHistoryId { get; set; }

    public Guid? DeviceClassificationHistoryId { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string SourceKey { get; set; } =
        string.Empty;

    public string SourceAuthorityKey { get; set; } =
        string.Empty;

    public Guid? SourceBindingId { get; set; }

    public Guid? BeforeObservationId { get; set; }

    public Guid? TriggerObservationId { get; set; }

    public DateTime DetectedAtUtc { get; set; } =
        DateTime.UtcNow;

    public string? BeforeSnapshotJson { get; set; }

    public string? AfterSnapshotJson { get; set; }

    public string Status { get; set; } =
        ComplianceOperationsChangeReviewStatuses.Pending;

    public Guid? AssignedReviewerUserId { get; set; }

    public DateTime? DueAtUtc { get; set; }

    public string? SupportCaseReference { get; set; }

    public string? SupportCaseUrl { get; set; }

    public string? LinkedWorkKind { get; set; }

    public Guid? LinkedWorkId { get; set; }

    public string? DecisionReason { get; set; }

    public Guid? DecidedByUserId { get; set; }

    public DateTime? DecidedAtUtc { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceChangeReviewRecipient
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ChangeReviewId { get; set; }

    public string PrincipalKind { get; set; } =
        string.Empty;

    public Guid PrincipalOrganizationId { get; set; }

    public Guid PrincipalId { get; set; }

    public string ResolutionSource { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ComplianceChangeReviewEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ChangeReviewId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public Guid? UserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Reason { get; set; }

    public string DetailsJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}
