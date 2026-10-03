namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Runner identity is supplied by the authenticated transport, never by an
/// authoring payload. Tenant resolution remains outside this contract.
/// </summary>
public sealed record ArtimationInvocationLease(
    Guid JobId,
    Guid AttemptId,
    Guid RunnerInstanceId,
    Guid LeaseToken);

/// <summary>
/// FramePath is allocated by the workflow scheduler, not by a recipe author.
/// Reusing a path for a different node is an idempotency conflict.
/// </summary>
public sealed record StartArtimationInvocation(
    string NodeId,
    string FramePath);

public sealed record CompleteArtimationInvocation(
    Guid InvocationId,
    Guid ExpectedConcurrencyToken,
    bool Succeeded,
    string OutputsJson,
    string? FailureCode = null,
    string? FailureMessage = null);

public static class ArtimationInvocationStates
{
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string InDoubt = "InDoubt";

    public static bool IsTerminal(string value) =>
        value is Succeeded or Failed or InDoubt;
}

public static class ArtimationInvocationDispositions
{
    public const string Execute = "Execute";
    public const string InProgress = "InProgress";
    public const string Replay = "Replay";
    public const string InDoubt = "InDoubt";
}

/// <summary>
/// Execute is a one-time journal reservation, not a standalone authorization
/// credential. The scheduler must also satisfy canonical execution authority.
/// InProgress and InDoubt never authorize repeating an external operation.
/// Outputs are untrusted runner observations, not accepted or released evidence.
/// </summary>
public sealed record ArtimationInvocationReceipt(
    Guid InvocationId,
    string Disposition,
    string State,
    string NodeId,
    string FramePath,
    string ActionType,
    int ActionVersion,
    string InputsJson,
    string InputFingerprint,
    string? OutputsJson,
    string? OutcomeFingerprint,
    string? FailureCode,
    string? FailureMessage,
    Guid ConcurrencyToken);

/// <summary>
/// Operational safety ceilings. These do not replace the scheduler's
/// graph-specific, versioned retry, loop, concurrency, and execution budgets.
/// </summary>
public sealed record ArtimationInvocationJournalLimits(
    int MaximumInvocationsPerJob = 10000,
    int MaximumPayloadBytes = 65536)
{
    public ArtimationInvocationJournalLimits Validate()
    {
        if (MaximumInvocationsPerJob is < 1 or > 100000)
            throw new ArgumentOutOfRangeException(nameof(MaximumInvocationsPerJob));

        if (MaximumPayloadBytes is < 256 or > 1048576)
            throw new ArgumentOutOfRangeException(nameof(MaximumPayloadBytes));

        return this;
    }
}
