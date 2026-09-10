namespace Arty.Api.Data.Tenant.Entities;

public class Artifact
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /*
     * Legacy assessment anchor.
     *
     * Existing Artifact upload, lifecycle, quarantine,
     * evidence-governance and readiness paths still use
     * this value during the Step 234D.1T compatibility
     * transition.
     *
     * Canonical Artifact identity is organization-owned
     * and assessment relationships are represented by
     * AssessmentArtifactAssociation. Step 234D.1T.B
     * removes the remaining required assessment coupling
     * after all operational paths have been reconciled.
     */
    public Guid? AssessmentId { get; set; }

    /*
     * Stable canonical owner. Null is permitted only for
     * legacy rows created before the canonical ownership
     * migration. New write paths must always attribute
     * ownership explicitly.
     */
    public Guid? OwnerOrganizationId { get; set; }

    public string OwnershipKind { get; set; } =
        "Organization";

    /*
     * Standard, Restricted, or ProviderProprietary.
     * Authorization is enforced server-side; this value
     * is not itself an authorization grant.
     */
    public string AccessClassification { get; set; } =
        "Standard";

    /*
     * Artifact Definitions may live across a Provider /
     * Organization authority boundary. These stable IDs
     * are intentionally not tenant-database foreign keys.
     */
    public Guid? ArtifactDefinitionId { get; set; }

    public Guid? ArtifactDefinitionVersionId { get; set; }

    public string ArtifactType { get; set; } =
        "Evidence";

    public string SourceType { get; set; } =
        "Legacy";

    public string CollectionMethod { get; set; } =
        "Manual";

    public string? SourceSystem { get; set; }

    /*
     * Stable authority/replication provenance supports
     * Provider continuity, BYOS and future self-hosted
     * synchronization without creating a second logical
     * Artifact identity.
     */
    public Guid? SourceDataInstanceId { get; set; }

    public long AuthorityEpoch { get; set; } =
        1;

    public long? ReplicationSequence { get; set; }

    /*
     * Stable operation identity may be supplied by
     * automated or integration ingestion paths to make
     * retries idempotent.
     */
    public Guid? OriginOperationId { get; set; }

    public string MetadataJson { get; set; } =
        "{}";

    public string ProvenanceJson { get; set; } =
        "{}";

    public Guid? CurrentVersionId { get; set; }

    public string Name { get; set; } = string.Empty;

    /*
     * Description remains a derived plaintext compatibility/search
     * projection when structured rich text is present.
     */
    public string? Description { get; set; }

    public int? DescriptionSchemaVersion { get; set; }

    public string? DescriptionJson { get; set; }

    public string Status { get; set; } = "Pending";

    /*
     * Independent Organization Artifact publication lifecycle.
     *
     * Artifact.Status remains the existing Artifact/evidence lifecycle.
     * PublicationState governs editable draft -> publish -> approval
     * without overloading evidence freshness/finalization semantics.
     */
    public string PublicationState { get; set; } =
        "Draft";

    /*
     * Archive is a reversible operational lifecycle state.
     * It must remain distinct from recoverable soft deletion.
     */
    public bool IsArchived { get; set; }

    /*
     * IsDeleted is the recoverable tombstone state.
     * Deleted rows and their immutable evidence history remain
     * persisted until a separately governed retention/purge flow
     * explicitly permits physical deletion.
     */
    public bool IsDeleted { get; set; }

    public DateTime? DeletedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Assessment? Assessment { get; set; }

    public ICollection<ArtifactVersion> Versions { get; set; } =
        new List<ArtifactVersion>();


    /*
     * Exact immutable evidence version currently accepted
     * for assessment use.
     */
    public Guid? CurrentFinalizedVersionId { get; set; }

    public string? ArchivedFromStatus { get; set; }

    public string? ArchiveReason { get; set; }

    public DateTime? RestoredAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}
