using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Called only at an exhausted method-group leaf during scheduler replay.
/// This seals the cause; it does not grant or persist a human-review decision.
/// </summary>
internal static class ArtimationScheduledReviewFactory
{
    internal static ArtimationScheduledReview Create(
        string executionContractFingerprint,
        string nodeId,
        string framePath,
        IEnumerable<ArtimationScheduleObservation> observations)
    {
        const string reason = "acceptance.review_required";
        // Use a complete path segment, not a bare prefix: n1 must not match n10.
        var prefix = framePath + "/";
        var causes = observations
            .Where(value => value.FramePath.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(value => value.FramePath, StringComparer.Ordinal)
            .ToArray();

        foreach (var observation in causes)
        {
            if (observation.State is not
                    (ArtimationInvocationStates.Succeeded or ArtimationInvocationStates.Failed) ||
                !observation.CompletedAtUtc.HasValue ||
                observation.OutcomeFingerprint is null)
                throw ArtimationSchedulingErrors.Invalid(
                    "review.history.invalid",
                    "An exhausted review cause must contain only settled invocation outcomes.");
        }

        var causeJson = ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(new
        {
            contract = "arty.schedule.review-trigger.v1",
            executionContractFingerprint,
            nodeId,
            framePath,
            reason,
            observations = causes.Select(value => new
            {
                value.FramePath,
                value.NodeId,
                value.ActionType,
                value.ActionVersion,
                value.InputFingerprint,
                value.State,
                value.OutcomeFingerprint,
                // Match the existing review-record UTC precision. Raw output
                // and failure text stay in their governed journal, not here.
                startedAtUtc = ArtimationHumanReviewRules.NormalizeTimestamp(value.StartedAtUtc),
                completedAtUtc = ArtimationHumanReviewRules.NormalizeTimestamp(value.CompletedAtUtc!.Value)
            }).ToArray()
        }));

        return new(nodeId, framePath, reason, ArtimationInvocationRules.Hash(causeJson));
    }
}
