namespace Arty.Api.Data.Tenant.Entities;

// STEP241D5EC_REVIEW_ENTITIES
// Status is derived from the optional immutable decision. There is no mutable
// approval flag and no action-output/evidence payload on either record.
public sealed class ArtimationHumanReviewRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid JobId { get; set; }
    public Guid AttemptId { get; set; }
    public Guid ExecutionId { get; set; }
    public Guid? AssessmentId { get; set; }
    public string NodeId { get; set; } = string.Empty;
    public string FramePath { get; set; } = string.Empty;
    public string FrameFingerprint { get; set; } = string.Empty;
    public string ExecutablePlanFingerprint { get; set; } = string.Empty;
    public string RuntimeContextFingerprint { get; set; } = string.Empty;
    public string CauseFingerprint { get; set; } = string.Empty;
    public string RequestFingerprint { get; set; } = string.Empty;
    public DateTime RequestedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

public sealed class ArtimationHumanReviewDecision
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public Guid JobId { get; set; }
    public string RequestFingerprint { get; set; } = string.Empty;
    public Guid ExpectedReviewConcurrencyToken { get; set; }
    public Guid ExpectedJobConcurrencyToken { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
    public string AccessPath { get; set; } = string.Empty;
    public string? Designation { get; set; }
    public Guid? AccessGrantId { get; set; }
    public DateTime DecidedAtUtc { get; set; }
    public string DecisionFingerprint { get; set; } = string.Empty;
}
