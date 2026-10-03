using System.Text.Json;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Versioned scheduling semantics. This is a planning boundary, not an execution
/// credential. Activation must pin this version and its limits with the job.
/// </summary>
public static class ArtimationSchedulingContract
{
    public const int Version = 1;
}

public sealed record ArtimationSchedulingLimits(
    int MaximumInvocations = 10000,
    int MaximumNodeVisits = 100000,
    int MaximumConcurrency = 8,
    int MaximumExecutionSeconds = 600,
    int MaximumPayloadBytes = 65536)
{
    public ArtimationSchedulingLimits Validate()
    {
        if (MaximumInvocations is < 1 or > 100000 ||
            MaximumNodeVisits is < 1 or > 1000000 ||
            MaximumConcurrency is < 1 or > 8 ||
            MaximumExecutionSeconds is < 1 or > 86400 ||
            MaximumPayloadBytes is < 256 or > 1048576)
            throw new ArgumentOutOfRangeException(nameof(ArtimationSchedulingLimits));
        return this;
    }
}

public sealed record ArtimationScheduleBudget(
    long MaximumActionInvocations,
    long MaximumNodeVisits,
    string ExecutionContractFingerprint);

/// <summary>
/// Must be read from the target-owned journal, not accepted from a browser or
/// runner as an authoritative history. No secret/lease material is included.
/// </summary>
public sealed record ArtimationScheduleObservation(
    string FramePath,
    string NodeId,
    string ActionType,
    int ActionVersion,
    string InputFingerprint,
    string State,
    string? OutputsJson,
    string? OutcomeFingerprint,
    string? FailureCode,
    string? FailureMessage,
    DateTime StartedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record ArtimationScheduledAction(
    string NodeId,
    string FramePath,
    string ActionType,
    int ActionVersion,
    string InputsJson,
    string InputFingerprint,
    int TimeoutSeconds,
    DateTime NotAfterUtc);

public sealed record ArtimationScheduledNode(
    string NodeId, string FramePath, string State, string? Detail);

/// <summary>
/// A validated historical Continue decision that pauses scheduler wall-clock
/// accounting. The target-owned review request and decision seals must be
/// verified before constructing this replay input.
/// </summary>
public sealed record ArtimationScheduleReviewContinuation(
    Guid RequestId,
    string NodeId,
    string FramePath,
    string CauseFingerprint,
    DateTime RequestedAtUtc,
    DateTime DecidedAtUtc);

public static class ArtimationScheduleStates
{
    public const string Ready = "Ready";
    public const string Waiting = "Waiting";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string InDoubt = "InDoubt";
    public const string ReviewRequired = "ReviewRequired";
}

public sealed record ArtimationScheduleDecision(
    string State,
    IReadOnlyList<ArtimationScheduledAction> Actions,
    IReadOnlyList<ArtimationScheduledNode> Nodes,
    string OutputsJson,
    DateTime? NotBeforeUtc,
    string? ReasonCode,
    string ExecutionContractFingerprint)
{
    /// <summary>
    /// Diagnostic proposals from deterministic replay, not persisted review
    /// requests or execution authority. A host may suspend only after
    /// recomputing ReviewRequired with zero active invocations inside its
    /// journal/job concurrency boundary.
    /// </summary>
    public IReadOnlyList<ArtimationScheduledReview> Reviews { get; init; } =
        Array.Empty<ArtimationScheduledReview>();

    public int ActiveInvocationCount { get; init; }
}

/// <summary>
/// The leaf frame that exhausted its configured methods. No raw action output,
/// credentials, lease, reviewer identity or evidence-approval flag is carried.
/// </summary>
public sealed record ArtimationScheduledReview(
    string NodeId,
    string FramePath,
    string ReasonCode,
    string CauseFingerprint);

internal static class ArtimationSchedulingErrors
{
    internal static ArtimationValidationException Invalid(string suffix, string message) =>
        new("artimation.schedule." + suffix, message);
}