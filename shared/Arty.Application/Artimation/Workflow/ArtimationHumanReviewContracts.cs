using Arty.Application.Artimation;

namespace Arty.Application.Artimation.Workflow;

// STEP241D5EC_REVIEW_CONTRACTS
// A human disposition is not an invocation result or Artifact approval.
public static class ArtimationHumanReviewDecisionKinds
{
    public const string Continue = "Continue";
    public const string Reject = "Reject";
    public const string Cancel = "Cancel";
}

public static class ArtimationHumanReviewStates
{
    public const string Pending = "Pending";
    public const string Continued = "Continued";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
}

/// <summary>
/// Immutable, target-owned review trigger. The future suspension service must
/// construct this from verified scheduler/journal state, never from a client.
/// Normalize RequestedAtUtc with ArtimationHumanReviewRules.NormalizeTimestamp.
/// CauseFingerprint identifies that verified trigger, not reviewer-supplied data.
/// </summary>
public sealed record ArtimationHumanReviewRequestSnapshot(
    Guid Id,
    Guid TargetOrganizationId,
    Guid JobId,
    Guid AttemptId,
    Guid ExecutionId,
    Guid? AssessmentId,
    string NodeId,
    string FramePath,
    string ExecutablePlanFingerprint,
    string RuntimeContextFingerprint,
    string CauseFingerprint,
    DateTime RequestedAtUtc,
    Guid ConcurrencyToken);

/// <summary>
/// Client intent only. Actor/target/plan identity and resulting state are not
/// accepted here. Both expected tokens are mandatory, including on replay.
/// </summary>
public sealed record ArtimationHumanReviewDecisionCommand(
    Guid ExpectedReviewConcurrencyToken,
    Guid ExpectedJobConcurrencyToken,
    string IdempotencyKey,
    string Decision,
    string Reason);

/// <summary>
/// Append-only decision record. A decision cannot carry action outputs,
/// replacement variables, evidence approval, credentials, or runner leases.
/// </summary>
public sealed record ArtimationHumanReviewDecisionSnapshot(
    Guid Id,
    Guid RequestId,
    Guid TargetOrganizationId,
    Guid JobId,
    string RequestFingerprint,
    Guid ExpectedReviewConcurrencyToken,
    Guid ExpectedJobConcurrencyToken,
    string IdempotencyKey,
    string Decision,
    string Reason,
    ArtimationActorContext Actor,
    DateTime DecidedAtUtc);
