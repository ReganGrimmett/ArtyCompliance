namespace Arty.Api.Data.Tenant.Entities;
public sealed class ArtimationLiveRecordingClaim
{
    public Guid SessionId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid RequestId { get; set; }
    public Guid RunnerInstanceId { get; set; }
    public Guid TargetMachineId { get; set; }
    public Guid AttemptId { get; set; }
    public Guid LeaseToken { get; set; }
    public Guid WorkloadBindingId { get; set; }
    public string WorkloadIdentityFingerprint { get; set; } = "";
    public int ProtocolVersion { get; set; }
    public string ApplicationVersion { get; set; } = "";
    public string BuildSha256 { get; set; } = "";
    public string RequestFingerprint { get; set; } = "";
    public string ContextFingerprint { get; set; } = "";
    public string Fingerprint { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}
public sealed class ArtimationLiveRecordingCommand
{
    public Guid Id { get; set; }
    public Guid SessionId { get; set; }
    public Guid ExpectedRecordingConcurrencyToken { get; set; }
    public int Sequence { get; set; }
    public string ActionJson { get; set; } = "{}";
    public string Fingerprint { get; set; } = "";
    public string State { get; set; } = "Queued";
    public string? ProtectedVariablesJson { get; set; }
    public string? ProtectedFrameJson { get; set; }
    public string? ObservationFingerprint { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? AdmittedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}