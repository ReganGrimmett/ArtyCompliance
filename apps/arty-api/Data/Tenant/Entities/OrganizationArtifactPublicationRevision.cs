namespace Arty.Api.Data.Tenant.Entities;

/*
 * Immutable content snapshot created when an Organization Artifact
 * working draft is published for review.
 *
 * ReviewState may advance after publication, but SnapshotJson and
 * ContentFingerprint are immutable once the row is created.
 *
 * This is deliberately separate from ArtifactVersion. ArtifactVersion
 * remains the evidence/file, storage, hash, freshness, quarantine, and
 * Assessment-binding version authority.
 */
public sealed class OrganizationArtifactPublicationRevision
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid ArtifactId { get; set; }

    public int VersionNumber { get; set; }

    public string ReviewState { get; set; } =
        "Pending Approval";

    /*
     * Most recent approved publication revision at the instant this
     * revision was published. Null for the first published version.
     */
    public Guid? BaseApprovedRevisionId { get; set; }

    /*
     * Canonical immutable snapshot of user-governed Artifact content:
     * metadata, rich text, configuration, applicability, and mappings.
     */
    public string SnapshotJson { get; set; } =
        "{}";

    public string ContentFingerprint { get; set; } =
        string.Empty;

    /*
     * Immutable human-readable delta from the immediately preceding
     * published revision. This is presentation-safe governance
     * context; SnapshotJson remains the authoritative historical body.
     */
    public string ChangeSummary { get; set; } =
        string.Empty;

    public Guid PublishedByUserId { get; set; }

    public Guid ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime PublishedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAtUtc { get; set; }

    public string? ReviewComment { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Artifact Artifact { get; set; } =
        null!;
}
