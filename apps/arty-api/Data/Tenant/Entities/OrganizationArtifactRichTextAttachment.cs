namespace Arty.Api.Data.Tenant.Entities;

public sealed class
    OrganizationArtifactRichTextAttachment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Defense in depth in addition to the dedicated tenant
     * database boundary.
     */
    public Guid OrganizationId { get; set; }

    public Guid ArtifactId { get; set; }

    /*
     * Stable client-generated idempotency identity for one
     * logical attachment upload.
     */
    public Guid OperationId { get; set; }

    public string Status { get; set; } =
        "Created";

    public string SecurityState { get; set; } =
        "Quarantined";

    public string OriginalFileName { get; set; } =
        string.Empty;

    public string NormalizedExtension { get; set; } =
        string.Empty;

    public string ContentType { get; set; } =
        string.Empty;

    public long ExpectedBytes { get; set; }

    public string ExpectedSha256 { get; set; } =
        string.Empty;

    public int PartSizeBytes { get; set; }

    public int PartCount { get; set; }

    /*
     * Opaque authoritative storage identity. This value must never
     * be persisted in governed rich-text content.
     */
    public string StorageObjectKey { get; set; } =
        string.Empty;

    public string? ObjectVersion { get; set; }

    public string? ProviderSessionId { get; set; }

    /*
     * Generic attachments require type/signature verification
     * before release. Exact supported formats are implemented by
     * the lifecycle rules in the next backend batch.
     */
    public bool SignatureVerified { get; set; }

    public DateTime? SignatureVerifiedAtUtc { get; set; }

    public Guid? MalwareScanId { get; set; }

    public int ScanAttemptNumber { get; set; }

    public string? ScanStatus { get; set; }

    public string? ProviderScanId { get; set; }

    public string? EngineName { get; set; }

    public string? EngineVersion { get; set; }

    public string? SignatureVersion { get; set; }

    public string? DetectionName { get; set; }

    public string? ScanErrorCode { get; set; }

    public string? ScanErrorMessage { get; set; }

    public string? VerifiedStorageObjectKey { get; set; }

    public long? VerifiedBytes { get; set; }

    public string? VerifiedSha256 { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public DateTime? ReleasedAtUtc { get; set; }

    public DateTime? RejectedAtUtc { get; set; }

    public DateTime? AbortedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Artifact Artifact { get; set; } =
        null!;

    public ICollection<
        OrganizationArtifactRichTextAttachmentPart>
        Parts { get; set; } =
            new List<
                OrganizationArtifactRichTextAttachmentPart>();
}

public sealed class
    OrganizationArtifactRichTextAttachmentPart
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid
        OrganizationArtifactRichTextAttachmentId
        { get; set; }

    public int PartNumber { get; set; }

    public long ExpectedBytes { get; set; }

    public long ReportedBytes { get; set; }

    public string Sha256 { get; set; } =
        string.Empty;

    public string ProviderETag { get; set; } =
        string.Empty;

    public DateTime CompletedAtUtc { get; set; } =
        DateTime.UtcNow;

    public OrganizationArtifactRichTextAttachment
        Attachment { get; set; } =
            null!;
}
