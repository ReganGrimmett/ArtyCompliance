namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtifactFile
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactVersionId { get; set; }

    public int Ordinal { get; set; }

    public string FileName { get; set; } =
        string.Empty;

    public string StorageObjectKey { get; set; } =
        string.Empty;

    public string? ObjectVersion { get; set; }

    public string ContentType { get; set; } =
        "application/octet-stream";

    public long FileSizeBytes { get; set; }

    public string Sha256Hash { get; set; } =
        string.Empty;

    public string StorageState { get; set; } =
        "Released";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtifactVersion ArtifactVersion { get; set; } =
        null!;
}

public sealed class AssessmentArtifactAssociation
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    /*
     * Stable canonical Artifact identity. The Artifact may
     * exist in this tenant data instance or in an explicitly
     * authorized Provider authority boundary.
     */
    public Guid ArtifactId { get; set; }

    public Guid? ArtifactVersionId { get; set; }

    public Guid ArtifactOwnerOrganizationId { get; set; }

    public Guid? ArtifactSourceDataInstanceId { get; set; }

    public string OwnershipKindSnapshot { get; set; } =
        "Organization";

    public string ArtifactNameSnapshot { get; set; } =
        string.Empty;

    public string RelationshipType { get; set; } =
        "AssessmentEvidence";

    public bool IsActive { get; set; } =
        true;

    public string? LinkReason { get; set; }

    public Guid LinkedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime LinkedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentObjectiveArtifactAssociation
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentArtifactAssociationId { get; set; }

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public Guid? ParentRequirementNodeId { get; set; }

    public string? ObjectiveCodeSnapshot { get; set; }

    public string? RequirementCodeSnapshot { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtifactEvidenceRequest
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string RequestNumber { get; set; } =
        string.Empty;

    public Guid AssessmentId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    /*
     * Provider-owned Definition references are stable IDs,
     * not foreign keys into the Organization tenant.
     */
    public Guid? ArtifactDefinitionOwnerOrganizationId
    {
        get;
        set;
    }

    public Guid? ArtifactDefinitionId { get; set; }

    public Guid? ArtifactDefinitionVersionId { get; set; }

    public Guid? RequirementNodeId { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string EvidenceNeeded { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string? FrameworkSnapshot { get; set; }

    public string? RequirementSnapshot { get; set; }

    public string? ExpectedFormat { get; set; }

    public string CollectionMethod { get; set; } =
        "Manual";

    public Guid RequestedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid? RecipientOrganizationId { get; set; }

    public Guid? AssignedToUserId { get; set; }

    public string Priority { get; set; } =
        "Normal";

    public DateTime RequestedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? DueAtUtc { get; set; }

    public string Status { get; set; } =
        "Open";

    public string? Notes { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ArtifactEvidenceRequestObjective
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid EvidenceRequestId { get; set; }

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public string? ObjectiveCodeSnapshot { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtifactEvidenceRequestAssociation
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid EvidenceRequestId { get; set; }

    public Guid AssessmentId { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid? ArtifactVersionId { get; set; }

    public Guid ArtifactOwnerOrganizationId { get; set; }

    public Guid? ArtifactSourceDataInstanceId { get; set; }

    public string OwnershipKindSnapshot { get; set; } =
        "Organization";

    public Guid LinkedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime LinkedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtifactEvidenceReview
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid ArtifactVersionId { get; set; }

    public Guid ArtifactOwnerOrganizationId { get; set; }

    public string ReviewScope { get; set; } =
        "Preparation";

    public string ReviewState { get; set; } =
        "Not Reviewed";

    public Guid ReviewedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class ArtifactCollection
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Stable idempotency identity for collection retries.
     */
    public Guid OperationId { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid? EvidenceRequestId { get; set; }

    public Guid? ArtifactDefinitionOwnerOrganizationId
    {
        get;
        set;
    }

    public Guid? ArtifactDefinitionId { get; set; }

    public Guid? ArtifactDefinitionVersionId { get; set; }

    public Guid? OutputArtifactId { get; set; }

    public Guid? OutputArtifactOwnerOrganizationId
    {
        get;
        set;
    }

    public string Name { get; set; } =
        string.Empty;

    public string CollectionMethod { get; set; } =
        "Manual";

    public string SourceType { get; set; } =
        string.Empty;

    public string? SourceSystem { get; set; }

    public string? ScheduleExpression { get; set; }

    public string Status { get; set; } =
        "Queued";

    public Guid RequestedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public Guid? ArtimationJobId { get; set; }

    public Guid? IntegrationConnectionId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime? LastRunAtUtc { get; set; }

    public DateTime? NextRunAtUtc { get; set; }

    public string? FailureCode { get; set; }

    public string? FailureMessage { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ArtifactEvidencePackage
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string PackageType { get; set; } =
        "Preparation";

    public int VersionNumber { get; set; }

    public string Name { get; set; } =
        string.Empty;

    public string State { get; set; } =
        "Draft";

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? FinalizedByUserId { get; set; }

    public DateTime? FinalizedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ArtifactEvidencePackageBinding
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ArtifactEvidencePackageId { get; set; }

    public Guid AssessmentId { get; set; }

    /*
     * Exact canonical Artifact / ArtifactVersion identity at
     * the package boundary. These values are historical and
     * never follow the live Artifact to a newer version.
     */
    public Guid ArtifactId { get; set; }

    public Guid ArtifactVersionId { get; set; }

    public Guid ArtifactOwnerOrganizationId { get; set; }

    public string OwnershipKindSnapshot { get; set; } =
        "Organization";

    public Guid? ArtifactDefinitionId { get; set; }

    public Guid? ArtifactDefinitionVersionId { get; set; }

    public Guid? SourceDataInstanceId { get; set; }

    public long AuthorityEpoch { get; set; }

    public long? ReplicationSequence { get; set; }

    public string ArtifactNameSnapshot { get; set; } =
        string.Empty;

    public int ArtifactVersionNumberSnapshot { get; set; }

    public string Sha256HashSnapshot { get; set; } =
        string.Empty;

    public string StorageObjectKeySnapshot { get; set; } =
        string.Empty;

    public string? ObjectVersionSnapshot { get; set; }

    public string FileNameSnapshot { get; set; } =
        string.Empty;

    public string ContentTypeSnapshot { get; set; } =
        string.Empty;

    public long FileSizeBytesSnapshot { get; set; }

    /*
     * Exact multi-file state for package reconstruction.
     */
    public string FilesSnapshotJson { get; set; } =
        "[]";

    public string CollectionMethodSnapshot { get; set; } =
        string.Empty;

    public string SourceTypeSnapshot { get; set; } =
        string.Empty;

    public string RelationshipSnapshotJson { get; set; } =
        "{}";

    public string ReviewSnapshotJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}