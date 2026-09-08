namespace Arty.Api.Data.Tenant.Entities;

public sealed class
    OrganizationArtifactRichTextAsset
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Defense in depth despite the dedicated tenant database.
     */
    public Guid OrganizationId { get; set; }

    public Guid ArtifactId { get; set; }

    /*
     * Stable client operation identity for idempotent upload start.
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
     * Opaque server-generated authoritative object identity.
     * Never persisted inside rich-text JSON.
     */
    public string StorageObjectKey { get; set; } =
        string.Empty;

    public string? ObjectVersion { get; set; }

    public string? ProviderSessionId { get; set; }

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

    /*
     * Optimized inline rendering derivative.
     *
     * The authoritative original remains StorageObjectKey.
     * Preview object identity never enters governed rich-text JSON.
     */
    public string? PreviewStatus { get; set; }

    public Guid? PreviewGenerationToken { get; set; }

    public DateTime? PreviewGenerationStartedAtUtc { get; set; }

    public string? PreviewStorageObjectKey { get; set; }

    public string? PreviewObjectVersion { get; set; }

    public string? PreviewContentType { get; set; }

    public long? PreviewBytes { get; set; }

    public string? PreviewSha256 { get; set; }

    public int? PreviewWidth { get; set; }

    public int? PreviewHeight { get; set; }

    public DateTime? PreviewGeneratedAtUtc { get; set; }

    public string? PreviewErrorCode { get; set; }

    public string? PreviewErrorMessage { get; set; }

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
        OrganizationArtifactRichTextAssetPart>
        Parts { get; set; } =
            new List<
                OrganizationArtifactRichTextAssetPart>();
}

public sealed class
    OrganizationArtifactRichTextAssetPart
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid
        OrganizationArtifactRichTextAssetId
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

    public OrganizationArtifactRichTextAsset
        Asset { get; set; } =
            null!;
}
