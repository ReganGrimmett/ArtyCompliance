namespace Arty.Api.Data.Tenant.Entities;

public sealed class ArtimationJob
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ExecutionBindingId { get; set; }

    public Guid ExecutionId { get; set; }

    public Guid CorrelationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string IdempotencyKey { get; set; } =
        string.Empty;

    public string BindingFingerprint { get; set; } =
        string.Empty;

    public string RunnerType { get; set; } =
        string.Empty;

    public string CloudEnvironment { get; set; } =
        string.Empty;

    public string State { get; set; } =
        "Queued";

    public int MaxAttempts { get; set; } = 3;

    public int AttemptCount { get; set; }

    public int RetryBaseDelaySeconds
    {
        get;
        set;
    } = 30;

    public int TimeoutSeconds { get; set; } =
        120;

    public DateTime? NextAttemptAtUtc
    {
        get;
        set;
    }

    public DateTime? CancellationRequestedAtUtc
    {
        get;
        set;
    }

    public Guid? CancellationRequestedByUserId
    {
        get;
        set;
    }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime QueuedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ArtimationExecutionBinding
        ExecutionBinding { get; set; } =
            null!;

    public ICollection<ArtimationJobAttempt>
        Attempts { get; set; } =
            new List<ArtimationJobAttempt>();

    public ICollection<ArtimationJobTransition>
        Transitions { get; set; } =
            new List<ArtimationJobTransition>();
}

public sealed class ArtimationJobAttempt
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid JobId { get; set; }

    public int AttemptNumber { get; set; }

    public Guid RunnerInstanceId { get; set; }

    public string RunnerApplicationVersion
    {
        get;
        set;
    } = string.Empty;

    public string RunnerBuildSha256 { get; set; } =
        string.Empty;

    public string State { get; set; } =
        "Dispatching";

    public Guid LeaseToken { get; set; } =
        Guid.NewGuid();

    public DateTime LeaseAcquiredAtUtc
    {
        get;
        set;
    }

    public DateTime LeaseExpiresAtUtc
    {
        get;
        set;
    }

    public DateTime? LastHeartbeatAtUtc
    {
        get;
        set;
    }

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public string? FailureCode { get; set; }

    public string? FailureMessage { get; set; }

    public bool Retryable { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ArtimationJob Job { get; set; } =
        null!;
}

public sealed class ArtimationJobTransition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid JobId { get; set; }

    public Guid? AttemptId { get; set; }

    public int SequenceNumber { get; set; }

    public string? FromState { get; set; }

    public string ToState { get; set; } =
        string.Empty;

    public string ReasonCode { get; set; } =
        string.Empty;

    public Guid? UserId { get; set; }

    public Guid? RunnerInstanceId { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;

    public ArtimationJob Job { get; set; } =
        null!;
}