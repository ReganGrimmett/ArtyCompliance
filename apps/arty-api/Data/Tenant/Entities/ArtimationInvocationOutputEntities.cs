namespace Arty.Api.Data.Tenant.Entities;

// No content bytes, caller credentials, access URLs or storage policy are persisted here.
public sealed class ArtimationInvocationOutputStage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UploadOperationId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid ExecutionBindingId { get; set; }
    public Guid ExecutionId { get; set; }
    public Guid JobId { get; set; }
    public Guid AttemptId { get; set; }
    public Guid InvocationId { get; set; }
    public Guid RunnerInstanceId { get; set; }
    public Guid WorkloadBindingId { get; set; }
    public string WorkloadIdentityFingerprint { get; set; } = string.Empty;
    public Guid StorageBindingId { get; set; }
    public string StorageBindingFingerprint { get; set; } = string.Empty;
    public string OutputKey { get; set; } = string.Empty;
    public long ExpectedBytes { get; set; }
    public int PartSizeBytes { get; set; }
    public int PartCount { get; set; }
    public string AdmissionJson { get; set; } = string.Empty;
    public string AdmissionFingerprint { get; set; } = string.Empty;
    public DateTime AdmittedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string State { get; set; } = "Created";
    public string? ProviderSessionId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class ArtimationInvocationOutputPart
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid StageId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public int PartNumber { get; set; }
    public long FileSizeBytes { get; set; }
    public string Sha256Hex { get; set; } = string.Empty;
    public string ProviderETag { get; set; } = string.Empty;
    public DateTime RecordedAtUtc { get; set; }
}

public sealed class ArtimationInvocationOutputStageReceipt
{
    // One verified object receipt per stage; its identity is the stage ID.
    public Guid StageId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public int SchemaVersion { get; set; } = 1;
    public string AdmissionFingerprint { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public string? ObjectVersionId { get; set; }
    public long FileSizeBytes { get; set; }
    public string Sha256Hex { get; set; } = string.Empty;
    public string PartsFingerprint { get; set; } = string.Empty;
    public DateTime VerifiedAtUtc { get; set; }
    public string ReceiptFingerprint { get; set; } = string.Empty;
}