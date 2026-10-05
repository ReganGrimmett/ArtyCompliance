namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationActionInvocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public Guid AttemptId { get; set; }
    public string InvocationKey { get; set; } = string.Empty;
    public string FramePath { get; set; } = string.Empty;
    public string NodeId { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public int ActionVersion { get; set; }
    public string PlanFingerprint { get; set; } = string.Empty;
    public string InputFingerprint { get; set; } = string.Empty;
    public string? InputsJson { get; set; }
    public string State { get; set; } = "Running";

    // Runner observations only. No evidence acceptance/release is implied.
    public string? OutputsJson { get; set; }
    public string? OutcomeFingerprint { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureMessage { get; set; }

    public DateTime StartedAtUtc { get; set; }
    public DateTime? AdmittedNotAfterUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
    public ArtimationJob Job { get; set; } = null!;
    public ArtimationJobAttempt Attempt { get; set; } = null!;
}

public sealed class ArtimationInvocationEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid InvocationId { get; set; }
    public Guid AttemptId { get; set; }
    public int SequenceNumber { get; set; }
    public string State { get; set; } = string.Empty;
    public string? OutcomeFingerprint { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public ArtimationActionInvocation Invocation { get; set; } = null!;
    public ArtimationJobAttempt Attempt { get; set; } = null!;
}
