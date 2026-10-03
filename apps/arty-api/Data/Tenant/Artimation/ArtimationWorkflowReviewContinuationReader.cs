using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Rehydrates only validated Continue decisions into scheduler replay inputs.
/// Reject/Cancel are terminal job dispositions and can never become scheduler
/// continuation authority.
/// </summary>
internal static class ArtimationWorkflowReviewContinuationReader
{
    internal static async Task<IReadOnlyList<ArtimationScheduleReviewContinuation>>
        LoadContinuedAsync(
            TenantDbContext db,
            ArtimationJob job,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(job);

        var requests = await db.ArtimationHumanReviewRequests
            .AsNoTracking()
            .Where(value =>
                value.TargetOrganizationId == job.TargetOrganizationId &&
                value.JobId == job.Id)
            .OrderBy(value => value.RequestedAtUtc)
            .ThenBy(value => value.FramePath)
            .ToArrayAsync(cancellationToken);

        if (requests.Length == 0)
            return Array.Empty<ArtimationScheduleReviewContinuation>();

        var decisions = await db.ArtimationHumanReviewDecisions
            .AsNoTracking()
            .Where(value =>
                value.TargetOrganizationId == job.TargetOrganizationId &&
                value.JobId == job.Id)
            .ToArrayAsync(cancellationToken);

        var decisionsByRequest = decisions
            .GroupBy(value => value.RequestId)
            .ToDictionary(value => value.Key, value => value.ToArray());

        var result = new List<ArtimationScheduleReviewContinuation>(requests.Length);
        foreach (var request in requests)
        {
            try
            {
                ArtimationHumanReviewRecords.Validate(request);
            }
            catch (InvalidOperationException)
            {
                throw Conflict(
                    "review.history.invalid",
                    "Persisted human-review request integrity validation failed.");
            }

            if (request.TargetOrganizationId != job.TargetOrganizationId ||
                request.JobId != job.Id ||
                request.ExecutionId != job.ExecutionId ||
                request.AssessmentId != job.AssessmentId ||
                request.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint ||
                request.RuntimeContextFingerprint != job.RuntimeContextFingerprint)
            {
                throw Conflict(
                    "review.history.binding_mismatch",
                    "Human-review history no longer matches the immutable execution pins.");
            }

            if (!decisionsByRequest.TryGetValue(request.Id, out var requestDecisions) ||
                requestDecisions.Length != 1)
            {
                throw Conflict(
                    "review.pending",
                    "A running workflow cannot contain an unresolved human-review request.");
            }

            var decision = requestDecisions[0];
            try
            {
                ArtimationHumanReviewRecords.Validate(decision);
            }
            catch (InvalidOperationException)
            {
                throw Conflict(
                    "review.history.invalid",
                    "Persisted human-review decision integrity validation failed.");
            }

            var requestSnapshot = ArtimationHumanReviewRecords.Snapshot(request);
            var decisionSnapshot = ArtimationHumanReviewRecords.Snapshot(decision);
            var replayCommand = new ArtimationHumanReviewDecisionCommand(
                decision.ExpectedReviewConcurrencyToken,
                decision.ExpectedJobConcurrencyToken,
                decision.IdempotencyKey,
                decision.Decision,
                decision.Reason);

            if (!ArtimationHumanReviewRules.IsExactReplay(
                    requestSnapshot,
                    decisionSnapshot,
                    replayCommand,
                    decisionSnapshot.Actor))
            {
                throw Conflict(
                    "review.history.relationship_invalid",
                    "Human-review request and decision seals do not identify the same immutable disposition.");
            }

            if (decision.Decision != ArtimationHumanReviewDecisionKinds.Continue)
            {
                throw Conflict(
                    "review.history.terminal_decision",
                    "A workflow cannot be running after a Reject or Cancel human-review disposition.");
            }

            result.Add(new ArtimationScheduleReviewContinuation(
                request.Id,
                request.NodeId,
                request.FramePath,
                request.CauseFingerprint,
                request.RequestedAtUtc,
                decision.DecidedAtUtc));
        }

        if (decisions.Length != result.Count)
        {
            throw Conflict(
                "review.history.orphan_decision",
                "Human-review decision history contains an unexpected job-level disposition.");
        }

        return result.AsReadOnly();
    }

    private static ArtimationJobTenantException Conflict(
        string suffix,
        string message) =>
        new(
            StatusCodes.Status409Conflict,
            "artimation.workflow.execution." + suffix,
            message);
}