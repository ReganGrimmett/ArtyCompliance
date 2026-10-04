namespace Arty.Api.Data.Tenant.Entities;

// Row-backed target serialization fence. No caller policy or cached usage counter grants budget.
public sealed class ArtifactStorageAdmissionBudget
{
    public Guid TargetOrganizationId { get; set; }
}

public sealed class ArtifactStorageAdmissionReservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int SchemaVersion { get; set; } = 1;
    public Guid TargetOrganizationId { get; set; }
    public string OwnerKind { get; set; } = string.Empty;
    public Guid OwnerResourceId { get; set; }
    public Guid OwnerId { get; set; }
    public Guid OperationId { get; set; }
    public Guid? ArtifactUploadSessionId { get; set; }
    public Guid? InvocationOutputStageId { get; set; }
    public Guid? BatchId { get; set; }
    public long ExpectedBytes { get; set; }
    public string ExpectedSha256 { get; set; } = string.Empty;
    public Guid StorageBindingId { get; set; }
    public string StorageBindingFingerprint { get; set; } = string.Empty;
    public string OwnerFingerprint { get; set; } = string.Empty;
    public string AdmissionFingerprint { get; set; } = string.Empty;
    public DateTime AdmittedAtUtc { get; set; }
    public string State { get; set; } = "Reserved";
    public DateTime? SettledAtUtc { get; set; }
    public Guid? ArtifactVersionId { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

// Append-only local settlement history. A public hash is not an I/O completion credential.
public sealed class ArtifactStorageAdmissionSettlement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReservationId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public int SequenceNumber { get; set; }
    public string FromState { get; set; } = string.Empty;
    public string ToState { get; set; } = string.Empty;
    public string AdmissionFingerprint { get; set; } = string.Empty;
    public string ObservationFingerprint { get; set; } = string.Empty;
    public string SettlementFingerprint { get; set; } = string.Empty;
    public Guid? ArtifactVersionId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public Guid ResultingConcurrencyToken { get; set; }
}
