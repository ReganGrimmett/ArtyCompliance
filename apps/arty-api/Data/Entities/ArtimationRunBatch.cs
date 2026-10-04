namespace Arty.Api.Data.Entities;

/// <summary>Immutable identifier-only Provider intent. It contains no tenant variables, credentials or evidence.</summary>
public sealed class ArtimationRunBatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerOrganizationId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string Key { get; set; } = "";
    public string RequestFingerprint { get; set; } = "";
    public string Fingerprint { get; set; } = "";
    public int ItemCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class ArtimationRunBatchItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BatchId { get; set; }
    public Guid OwnerOrganizationId { get; set; }
    public int Ordinal { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid ArtifactDefinitionId { get; set; }
    public Guid ArtifactDefinitionVersionId { get; set; }
    public Guid ConnectionId { get; set; }
    public Guid ConnectionVersionId { get; set; }
    public Guid? AssessmentId { get; set; }
    public int? MaxAttempts { get; set; }
    public int? RetryBaseDelaySeconds { get; set; }
    public int? TimeoutSeconds { get; set; }
    public string AccessPath { get; set; } = "";
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public Guid? AuthorizerAssessmentId { get; set; }
    public string Fingerprint { get; set; } = "";
    // Observations only. Queued requires exact independently verified target-local committed history.
    public string Outcome { get; set; } = "Pending";
    public string DiagnosticCode { get; set; } = "None";
    public DateTime? LastAttemptAtUtc { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public Guid? AdmissionId { get; set; }
    public Guid? JobId { get; set; }
    public Guid? ExecutionBindingId { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}
