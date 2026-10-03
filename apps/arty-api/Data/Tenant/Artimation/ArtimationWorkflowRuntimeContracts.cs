namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationJobNodeStateView(
    Guid Id,
    Guid JobId,
    string NodeId,
    string NodeType,
    string State,
    int ExecutionCount,
    int RetryCount,
    int IterationCount,
    Guid? LastAttemptId,
    string? SelectedSuccessorId,
    string CheckpointJson,
    string? FailureCode,
    string? FailureMessage,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken);

public sealed record TransitionArtimationJobNodeCommand(
    Guid JobId,
    string NodeId,
    Guid ExpectedConcurrencyToken,
    string ToState,
    Guid? AttemptId,
    string? SelectedSuccessorId,
    int RetryIncrement,
    int IterationIncrement,
    string? CheckpointJson,
    string? FailureCode,
    string? FailureMessage)
{
    // Supplied only after canonical runner transport authentication.
    public Guid RunnerInstanceId { get; init; }
    public Guid LeaseToken { get; init; }
}