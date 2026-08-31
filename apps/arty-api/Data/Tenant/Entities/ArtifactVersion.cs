namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactVersion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ArtifactId { get; set; }

    public int VersionNumber { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StorageObjectKey { get; set; } = string.Empty;

    /*
     * Provider-specific immutable object version where the
     * configured object store exposes one.
     */
    public string? ObjectVersion { get; set; }

    public Guid? SourceDataInstanceId { get; set; }

    public long AuthorityEpoch { get; set; } =
        1;

    public long? ReplicationSequence { get; set; }

    public string ProvenanceJson { get; set; } =
        "{}";

    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public string Sha256Hash { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Artifact Artifact { get; set; } = null!;

    /*
     * Canonical multi-file representation for one immutable
     * Artifact Version. Legacy FileName/StorageObjectKey/etc.
     * remain the primary-file compatibility fields.
     */
    public ICollection<ArtifactFile> Files { get; set; } =
        new List<ArtifactFile>();


    public string LifecycleState { get; set; } =
        "Draft";

    /*
     * Evidence freshness is evaluated dynamically.
     */
    public DateTime? EvidenceObservedAtUtc { get; set; }

    public DateTime? FreshUntilUtc { get; set; }

    public DateTime? ExpiresAtUtc { get; set; }

    public DateTime? FinalizedAtUtc { get; set; }

    public Guid? FinalizedByUserId { get; set; }

    /*
     * Forward replacement provenance. The superseded
     * historical version itself remains unchanged.
     */
    public Guid? ReplacesVersionId { get; set; }

    public string? ReplacementReason { get; set; }

    /*
     * Legacy evidence migrates as Released. All uploads
     * created through Step 162 begin as Quarantined.
     */
    public string StorageState { get; set; } =
        "Released";
}
