namespace Arty.Api.Data.Tenant.Entities;

/// <summary>Atomic target-local child result; immutable identifiers and hashes only, never execution authority.</summary>
public sealed class ArtimationRunBatchIntent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid BatchId { get; set; }
    public Guid BatchItemId { get; set; }
    public string BatchFingerprint { get; set; } = "";
    public string BatchItemFingerprint { get; set; } = "";
    public Guid AdmissionId { get; set; }
    public Guid ExecutionBindingId { get; set; }
    public Guid JobId { get; set; }
    public string RequestFingerprint { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public string Fingerprint { get; set; } = "";
}
public sealed partial class ArtimationRunAdmission
{
    public Guid? BatchId { get; set; }
    public Guid? BatchItemId { get; set; }
    public string? BatchFingerprint { get; set; }
    public string? BatchItemFingerprint { get; set; }
}
