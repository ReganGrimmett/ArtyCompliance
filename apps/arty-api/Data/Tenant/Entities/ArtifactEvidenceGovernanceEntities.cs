namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtifactEvidenceGovernanceSettings
{
    public static readonly Guid SingletonId =
        Guid.Parse(
            "75175000-0000-0000-0000-000000000001");

    public Guid Id { get; set; } =
        SingletonId;

    /*
     * Tenant default.
     *
     * Assessment.RequireArtifactQaApproval,
     * when explicitly set, overrides this value.
     */
    public bool RequireArtifactQaApproval { get; set; } =
        true;

    /*
     * Applies only to new official Artimation collections.
     * true preserves the fail-closed quarantine boundary;
     * false releases collected evidence immediately while
     * malware scanning continues in the background.
     */
    public bool HoldArtimationEvidenceForSecurityClearance { get; set; } =
        true;

    /*
     * null means new evidence is retained
     * indefinitely unless a version-specific
     * retention deadline is established.
     *
     * The value is a default for new evidence.
     * Existing evidence does not retroactively
     * change when this setting changes.
     */
    public int? DefaultRetentionDays { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? UpdatedByUserId { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtifactEvidenceRetentionPolicy
{
    /*
     * Exactly one policy may exist for an immutable
     * ArtifactVersion.
     */
    public Guid ArtifactVersionId { get; set; }

    /*
     * Redundant exact-scope keys are intentional.
     * The service validates the complete
     * assessment -> artifact -> version chain
     * before writing.
     */
    public Guid? AssessmentId { get; set; }

    public Guid ArtifactId { get; set; }

    /*
     * null means indefinite retention.
     */
    public DateTime? RetainUntilUtc { get; set; }

    public bool LegalHold { get; set; }

    public string? LegalHoldReason { get; set; }

    public Guid? LegalHoldByUserId { get; set; }

    public DateTime? LegalHoldAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? UpdatedByUserId { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtifactEvidenceGovernanceAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string EventType { get; set; } =
        string.Empty;

    public Guid? AssessmentId { get; set; }

    public Guid? ArtifactId { get; set; }

    public Guid? ArtifactVersionId { get; set; }

    public Guid UserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string DetailsJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}
public sealed class ArtifactEvidenceReuseLineage
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Physical/customer tenant boundary in which both
     * source and target evidence reside.
     */
    public Guid TargetOrganizationId { get; set; }

    public Guid SourceAssessmentId { get; set; }

    public Guid SourceArtifactId { get; set; }

    public Guid SourceArtifactVersionId { get; set; }

    public Guid TargetAssessmentId { get; set; }

    public Guid TargetAssessmentArtifactRequirementId
    {
        get;
        set;
    }

    public Guid TargetArtifactId { get; set; }

    public Guid TargetArtifactVersionId { get; set; }

    /*
     * Immutable content identity snapshots. These allow
     * Arty to detect later corruption or accidental
     * mutation of either side of the logical reference.
     */
    public string SourceStorageObjectKeySnapshot
    {
        get;
        set;
    } = string.Empty;

    public string SourceSha256Snapshot { get; set; } =
        string.Empty;

    public long SourceFileSizeBytesSnapshot { get; set; }

    public string SourceFileNameSnapshot { get; set; } =
        string.Empty;

    public string SourceContentTypeSnapshot { get; set; } =
        string.Empty;

    public Guid CreatedByUserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
