using Arty.Application.Findings;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

/*
 * STEP240GB_AUTOMATION_CONDITION_FOUNDATION
 *
 * A condition represents one currently or historically evaluated
 * Compliance Operations rule against one canonical subject.
 *
 * ConditionKey is deterministic and target-unique. It is the durable
 * deduplication authority for repeated reconciliation/event cycles.
 */
public static class ComplianceOperationsAutomationRuleKeys
{
    public const string DeviceMissingRequiredCoverage =
        "device.missing-required-coverage";

    public const string DeviceInactive =
        "device.inactive";

    public const string SoftwareUnauthorizedInstallation =
        "software.unauthorized-installation";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                DeviceMissingRequiredCoverage,
                DeviceInactive,
                SoftwareUnauthorizedInstallation
            },
            StringComparer.Ordinal);
}

public static class ComplianceOperationsAutomationConditionStates
{
    public const string Active =
        "Active";

    public const string Resolved =
        "Resolved";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Active,
                Resolved
            },
            StringComparer.Ordinal);
}

public static class ComplianceOperationsAutomationConditionEventTypes
{
    public const string Detected =
        "Detected";

    public const string EvidenceUpdated =
        "EvidenceUpdated";

    public const string FindingLinked =
        "FindingLinked";

    public const string Resolved =
        "Resolved";
}

public static class ComplianceOperationsAutomationSubjectKinds
{
    public const string Device =
        "Device";

    public const string SoftwareInstallation =
        "SoftwareInstallation";
}

public static class ComplianceOperationsAutomationFindingContracts
{
    public const string SourceType =
        "ComplianceOperationsAutomation";

    public const string DeviceLinkType =
        "ComplianceDevice";

    public const string DeviceResponsibilityArea =
        "Devices";

    public const string SoftwareInstallationLinkType =
        "ComplianceSoftwareInstallation";

    public const string SoftwareProductLinkType =
        "ComplianceSoftwareProduct";

    public const string SoftwareVersionLinkType =
        "ComplianceSoftwareVersion";

    public const string SoftwareResponsibilityArea =
        "Software";
}

public sealed class ComplianceAutomationCondition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public string ConditionKey { get; set; } =
        string.Empty;

    public string RuleKey { get; set; } =
        string.Empty;

    public string SubjectKind { get; set; } =
        string.Empty;

    public Guid SubjectObjectId { get; set; }

    public string? RelatedObjectKind { get; set; }

    public Guid? RelatedObjectId { get; set; }

    public string State { get; set; } =
        ComplianceOperationsAutomationConditionStates.Active;

    public Guid? FindingId { get; set; }

    /*
     * SHA-256 of the exact canonical evidence used during the latest
     * rule evaluation. Unchanged evidence does not manufacture a new
     * condition or Finding.
     */
    public string LastEvidenceFingerprint { get; set; } =
        string.Empty;

    public string LastDetailsJson { get; set; } =
        "{}";

    public DateTime FirstDetectedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastDetectedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ResolvedAtUtc { get; set; }

    public int Version { get; set; } =
        1;

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Append-only system audit stream for condition evaluation.
 */
public sealed class ComplianceAutomationConditionEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid AutomationConditionId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public string RuleKey { get; set; } =
        string.Empty;

    public string SubjectKind { get; set; } =
        string.Empty;

    public Guid SubjectObjectId { get; set; }

    public string? RelatedObjectKind { get; set; }

    public Guid? RelatedObjectId { get; set; }

    public Guid? FindingId { get; set; }

    public string DetailsJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}