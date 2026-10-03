using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Explicit entity/snapshot mapping and seals. This does not load a tenant,
/// authorize an actor, SaveChanges, or release runner capacity.
/// </summary>
public static class ArtimationHumanReviewRecords
{
    // STEP241D5EC_REVIEW_RECORDS
    public static ArtimationHumanReviewRequest Create(ArtimationHumanReviewRequestSnapshot value)
    {
        ArtimationHumanReviewRules.ValidateRequest(value);
        return new()
        {
            Id = value.Id, TargetOrganizationId = value.TargetOrganizationId,
            JobId = value.JobId, AttemptId = value.AttemptId, ExecutionId = value.ExecutionId,
            AssessmentId = value.AssessmentId, NodeId = value.NodeId, FramePath = value.FramePath,
            FrameFingerprint = ArtimationHumanReviewRules.FrameFingerprint(value.FramePath),
            ExecutablePlanFingerprint = value.ExecutablePlanFingerprint,
            RuntimeContextFingerprint = value.RuntimeContextFingerprint,
            CauseFingerprint = value.CauseFingerprint, RequestedAtUtc = value.RequestedAtUtc,
            ConcurrencyToken = value.ConcurrencyToken,
            RequestFingerprint = ArtimationHumanReviewRules.RequestFingerprint(value)
        };
    }

    public static ArtimationHumanReviewRequestSnapshot Snapshot(ArtimationHumanReviewRequest value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(value.Id, value.TargetOrganizationId, value.JobId, value.AttemptId,
            value.ExecutionId, value.AssessmentId, value.NodeId, value.FramePath,
            value.ExecutablePlanFingerprint, value.RuntimeContextFingerprint,
            value.CauseFingerprint, value.RequestedAtUtc, value.ConcurrencyToken);
    }

    public static ArtimationHumanReviewDecision Create(ArtimationHumanReviewDecisionSnapshot value)
    {
        ArtimationHumanReviewRules.ValidateDecision(value);
        return new()
        {
            Id = value.Id, RequestId = value.RequestId,
            TargetOrganizationId = value.TargetOrganizationId, JobId = value.JobId,
            RequestFingerprint = value.RequestFingerprint,
            ExpectedReviewConcurrencyToken = value.ExpectedReviewConcurrencyToken,
            ExpectedJobConcurrencyToken = value.ExpectedJobConcurrencyToken,
            IdempotencyKey = value.IdempotencyKey, Decision = value.Decision, Reason = value.Reason,
            UserId = value.Actor.UserId
                ?? throw new InvalidOperationException(
                    "A validated human-review decision requires a User ID."),
            ActorOrganizationId = value.Actor.ActorOrganizationId,
            AccessPath = value.Actor.AccessPath, Designation = value.Actor.Designation,
            AccessGrantId = value.Actor.AccessGrantId, DecidedAtUtc = value.DecidedAtUtc,
            DecisionFingerprint = ArtimationHumanReviewRules.DecisionFingerprint(value)
        };
    }

    public static ArtimationHumanReviewDecisionSnapshot Snapshot(ArtimationHumanReviewDecision value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(value.Id, value.RequestId, value.TargetOrganizationId, value.JobId,
            value.RequestFingerprint, value.ExpectedReviewConcurrencyToken,
            value.ExpectedJobConcurrencyToken, value.IdempotencyKey, value.Decision, value.Reason,
            new ArtimationActorContext(value.UserId, value.ActorOrganizationId,
                value.TargetOrganizationId, value.AccessPath, value.Designation, value.AccessGrantId),
            value.DecidedAtUtc);
    }

    public static void Validate(ArtimationHumanReviewRequest value)
    {
        var snapshot = Snapshot(value);
        if (value.FrameFingerprint != ArtimationHumanReviewRules.FrameFingerprint(value.FramePath) ||
            value.RequestFingerprint != ArtimationHumanReviewRules.RequestFingerprint(snapshot))
            throw new InvalidOperationException("Human-review request integrity validation failed.");
    }

    public static void Validate(ArtimationHumanReviewDecision value)
    {
        if (value.DecisionFingerprint != ArtimationHumanReviewRules.DecisionFingerprint(Snapshot(value)))
            throw new InvalidOperationException("Human-review decision integrity validation failed.");
    }
}
