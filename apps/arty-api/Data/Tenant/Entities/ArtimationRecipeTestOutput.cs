namespace Arty.Api.Data.Tenant.Entities;

// Test assets never create an ArtifactVersion or grant compliance evidence authority.
public sealed class ArtimationRecipeTestOutput
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid TestRunId { get; set; }
    public Guid InvocationId { get; set; }
    public Guid AttemptId { get; set; }
    public Guid SnapshotId { get; set; }
    public string ClaimFingerprint { get; set; } = "";
    public string InputFingerprint { get; set; } = "";
    public string OutputKey { get; set; } = "";
    public string OutputJson { get; set; } = "{}";
    public long ExpectedBytes { get; set; }
    public Guid StorageBindingId { get; set; }
    public string StorageBindingFingerprint { get; set; } = "";
    public string StorageObjectKey { get; set; } = "";
    public string AdmissionFingerprint { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UploadNotAfterUtc { get; set; }
    public DateTime RetainUntilUtc { get; set; }
    public string State { get; set; } = "Created";
    public string? ProviderSessionId { get; set; }
    public string PartsJson { get; set; } = "[]";
    public string? ObjectVersion { get; set; }
    public string? ReceiptFingerprint { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}