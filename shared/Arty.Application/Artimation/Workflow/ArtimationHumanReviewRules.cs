using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Shape, integrity and exact-replay rules only. These methods do not authorize
/// a caller, change a job, select a resume path, or turn a failed output valid.
/// </summary>
public static class ArtimationHumanReviewRules
{
    // STEP241D5EC_REVIEW_RULES
    public const int MaximumNodeIdLength = 128;
    public const int MaximumFramePathLength = 2048;
    public const int MaximumReasonLength = 2000;
    private static readonly Regex FingerprintPattern = new(
        "^[0-9A-Fa-f]{64}$", RegexOptions.CultureInvariant);

    public static void ValidateRequest(ArtimationHumanReviewRequestSnapshot request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireId(request.Id, nameof(request.Id));
        RequireId(request.TargetOrganizationId, nameof(request.TargetOrganizationId));
        RequireId(request.JobId, nameof(request.JobId));
        RequireId(request.AttemptId, nameof(request.AttemptId));
        RequireId(request.ExecutionId, nameof(request.ExecutionId));
        RequireId(request.ConcurrencyToken, nameof(request.ConcurrencyToken));
        if (request.AssessmentId == Guid.Empty)
            throw Invalid("assessment.invalid", "An Assessment identity cannot be empty.");
        RequireCanonicalText(request.NodeId, MaximumNodeIdLength, "node.invalid");
        RequireCanonicalText(request.FramePath, MaximumFramePathLength, "frame.invalid");
        if (ArtimationInvocationRules.NormalizeFramePath(request.FramePath) != request.FramePath)
            throw Invalid("frame.invalid", "A review must bind an exact canonical scheduler frame.");
        RequireFingerprint(request.ExecutablePlanFingerprint, "plan.invalid");
        RequireFingerprint(request.RuntimeContextFingerprint, "runtime.invalid");
        RequireFingerprint(request.CauseFingerprint, "cause.invalid");
        RequireUtc(request.RequestedAtUtc);
    }

    public static ArtimationHumanReviewDecisionCommand NormalizeCommand(
        ArtimationHumanReviewDecisionCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        RequireId(command.ExpectedReviewConcurrencyToken, "ExpectedReviewConcurrencyToken");
        RequireId(command.ExpectedJobConcurrencyToken, "ExpectedJobConcurrencyToken");
        string key;
        try
        {
            key = ArtimationOrchestrationRules.NormalizeIdempotencyKey(command.IdempotencyKey);
        }
        catch (ArgumentException)
        {
            throw Invalid("idempotency.invalid", "A canonical 8-128 character idempotency key is required.");
        }
        return command with
        {
            IdempotencyKey = key,
            Decision = RequireDecision(command.Decision),
            Reason = NormalizeReason(command.Reason)
        };
    }

    public static string RequireDecision(string? decision) => decision switch
    {
        ArtimationHumanReviewDecisionKinds.Continue => decision,
        ArtimationHumanReviewDecisionKinds.Reject => decision,
        ArtimationHumanReviewDecisionKinds.Cancel => decision,
        _ => throw Invalid("decision.invalid", "The review decision must be exactly Continue, Reject, or Cancel.")
    };

    public static string NormalizeReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw Invalid("reason.required", "A human-review rationale is required.");
        // Preserve substantive user text. Do not log this text or render it as HTML.
        var normalized = reason.Trim().Replace("\r\n", "\n").Replace('\r', '\n');
        if (normalized.Length > MaximumReasonLength || normalized.Any(
            value => char.IsControl(value) && value is not ('\n' or '\t')))
            throw Invalid("reason.invalid", "The review rationale is too long or contains unsupported control characters.");
        return normalized;
    }

    public static string StateFor(string? decision) => decision is null
        ? ArtimationHumanReviewStates.Pending
        : RequireDecision(decision) switch
        {
            ArtimationHumanReviewDecisionKinds.Continue => ArtimationHumanReviewStates.Continued,
            ArtimationHumanReviewDecisionKinds.Reject => ArtimationHumanReviewStates.Rejected,
            _ => ArtimationHumanReviewStates.Cancelled
        };

    public static string FrameFingerprint(string framePath)
    {
        RequireCanonicalText(framePath, MaximumFramePathLength, "frame.invalid");
        if (ArtimationInvocationRules.NormalizeFramePath(framePath) != framePath)
            throw Invalid("frame.invalid", "A review must bind an exact canonical scheduler frame.");
        return Hash(framePath);
    }

    public static string RequestFingerprint(ArtimationHumanReviewRequestSnapshot request)
    {
        ValidateRequest(request);
        return Hash(JsonSerializer.Serialize(new
        {
            contract = "arty.human-review.request.v1",
            request.Id, request.TargetOrganizationId, request.JobId,
            request.AttemptId, request.ExecutionId, request.AssessmentId,
            request.NodeId, request.FramePath, request.ExecutablePlanFingerprint,
            request.RuntimeContextFingerprint, request.CauseFingerprint,
            request.RequestedAtUtc, request.ConcurrencyToken
        }));
    }

    /// <summary>
    /// Pure record preparation after server authorization and job-state checks.
    /// The caller must atomically persist this with its job transition and use
    /// the database uniqueness/concurrency fences before reporting success.
    /// </summary>
    public static ArtimationHumanReviewDecisionSnapshot PrepareDecision(
        ArtimationHumanReviewRequestSnapshot request,
        ArtimationHumanReviewDecisionCommand command,
        ArtimationActorContext actor,
        DateTime nowUtc,
        Guid decisionId)
    {
        ValidateRequest(request);
        var normalized = NormalizeCommand(command);
        ValidateActor(actor, request.TargetOrganizationId);
        RequireId(decisionId, nameof(decisionId));
        nowUtc = NormalizeTimestamp(nowUtc);
        if (nowUtc < request.RequestedAtUtc)
            throw Invalid("clock.invalid", "A review decision cannot precede its request.");
        if (normalized.ExpectedReviewConcurrencyToken != request.ConcurrencyToken)
            throw Invalid("concurrency.invalid", "The decision does not identify this immutable review request.");
        return new(decisionId, request.Id, request.TargetOrganizationId, request.JobId,
            RequestFingerprint(request), normalized.ExpectedReviewConcurrencyToken,
            normalized.ExpectedJobConcurrencyToken, normalized.IdempotencyKey,
            normalized.Decision, normalized.Reason, actor, nowUtc);
    }

    public static void ValidateDecision(ArtimationHumanReviewDecisionSnapshot decision)
    {
        ArgumentNullException.ThrowIfNull(decision);
        RequireId(decision.Id, nameof(decision.Id));
        RequireId(decision.RequestId, nameof(decision.RequestId));
        RequireId(decision.TargetOrganizationId, nameof(decision.TargetOrganizationId));
        RequireId(decision.JobId, nameof(decision.JobId));
        RequireFingerprint(decision.RequestFingerprint, "request_fingerprint.invalid");
        ValidateActor(decision.Actor, decision.TargetOrganizationId);
        RequireUtc(decision.DecidedAtUtc);
        var command = new ArtimationHumanReviewDecisionCommand(
            decision.ExpectedReviewConcurrencyToken, decision.ExpectedJobConcurrencyToken,
            decision.IdempotencyKey, decision.Decision, decision.Reason);
        if (NormalizeCommand(command) != command)
            throw Invalid("decision.noncanonical", "Stored decision intent must be canonical.");
    }

    public static string DecisionFingerprint(ArtimationHumanReviewDecisionSnapshot decision)
    {
        ValidateDecision(decision);
        return Hash(JsonSerializer.Serialize(new
        {
            contract = "arty.human-review.decision.v1",
            decision.Id, decision.RequestId, decision.TargetOrganizationId, decision.JobId,
            decision.RequestFingerprint, decision.ExpectedReviewConcurrencyToken,
            decision.ExpectedJobConcurrencyToken, decision.IdempotencyKey,
            decision.Decision, decision.Reason,
            decision.Actor.UserId, decision.Actor.ActorOrganizationId,
            actorTargetOrganizationId = decision.Actor.TargetOrganizationId,
            decision.Actor.AccessPath, decision.Actor.Designation, decision.Actor.AccessGrantId,
            decision.DecidedAtUtc
        }));
    }

    public static bool IsExactReplay(
        ArtimationHumanReviewRequestSnapshot request,
        ArtimationHumanReviewDecisionSnapshot existing,
        ArtimationHumanReviewDecisionCommand command,
        ArtimationActorContext actor)
    {
        ValidateRequest(request);
        ValidateDecision(existing);
        ValidateActor(actor, request.TargetOrganizationId);
        var normalized = NormalizeCommand(command);
        return existing.RequestId == request.Id &&
            existing.TargetOrganizationId == request.TargetOrganizationId &&
            existing.JobId == request.JobId &&
            existing.RequestFingerprint == RequestFingerprint(request) &&
            existing.ExpectedReviewConcurrencyToken == request.ConcurrencyToken &&
            existing.ExpectedReviewConcurrencyToken == normalized.ExpectedReviewConcurrencyToken &&
            existing.ExpectedJobConcurrencyToken == normalized.ExpectedJobConcurrencyToken &&
            existing.IdempotencyKey == normalized.IdempotencyKey &&
            existing.Decision == normalized.Decision && existing.Reason == normalized.Reason &&
            existing.Actor.UserId == actor.UserId &&
            existing.Actor.ActorOrganizationId == actor.ActorOrganizationId &&
            existing.Actor.TargetOrganizationId == actor.TargetOrganizationId &&
            existing.Actor.AccessPath == actor.AccessPath &&
            existing.Actor.Designation == actor.Designation &&
            existing.Actor.AccessGrantId == actor.AccessGrantId;
    }

    private static void ValidateActor(ArtimationActorContext actor, Guid targetOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        ArtimationGovernanceRules.ValidateExecutionActor(actor, targetOrganizationId);
        RequireId(actor.UserId, "Actor.UserId");
        RequireId(actor.ActorOrganizationId, "Actor.ActorOrganizationId");
        if (actor.TargetOrganizationId != targetOrganizationId)
            throw Invalid("actor.target_mismatch", "The review actor must match the immutable target.");
    }

    private static void RequireCanonicalText(string? value, int maximum, string code)
    {
        if (string.IsNullOrWhiteSpace(value) || value != value.Trim() ||
            value.Length > maximum || value.Any(char.IsControl))
            throw Invalid(code, "The review identity contains invalid text.");
    }

    private static void RequireFingerprint(string? value, string code)
    {
        if (value is null || !FingerprintPattern.IsMatch(value))
            throw Invalid(code, "A SHA-256 fingerprint is required.");
    }

    private static void RequireId(Guid? value, string name)
    {
        if (!value.HasValue || value.Value == Guid.Empty)
            throw Invalid("identity.invalid", name + " is required.");
    }

    /// <summary>Canonical UTC precision for stable PostgreSQL round-trip seals.</summary>
    public static DateTime NormalizeTimestamp(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc || value == DateTime.MinValue)
            throw Invalid("clock.invalid", "Review timestamps must be explicit nonempty UTC values.");
        return new DateTime(value.Ticks - value.Ticks % 10, DateTimeKind.Utc);
    }

    private static void RequireUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc || value == DateTime.MinValue || value.Ticks % 10 != 0)
            throw Invalid("clock.invalid", "Persisted review timestamps must use canonical UTC microsecond precision.");
    }

    private static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static ArtimationValidationException Invalid(string suffix, string message) =>
        new("artimation.human_review." + suffix, message);
}
