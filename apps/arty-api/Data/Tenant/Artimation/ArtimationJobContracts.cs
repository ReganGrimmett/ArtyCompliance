using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record CreateArtimationJobCommand(
    Guid ExecutionBindingId,
    string IdempotencyKey,
    int? MaxAttempts,
    int? RetryBaseDelaySeconds,
    int? TimeoutSeconds,
    ArtimationActorContext Actor)
{
    internal Guid? AssessmentScopeId { get; init; }

    public string InitialVariablesJson { get; init; } =
        "{}";

    public ArtimationSchedulingLimits? SchedulingLimits
    {
        get;
        init;
    }
}

public sealed record CancelArtimationJobCommand(
    Guid JobId,
    Guid ExpectedConcurrencyToken,
    ArtimationActorContext Actor)
{
    internal Guid? AssessmentScopeId { get; init; }
}

public sealed record ArtimationJobState(
    Guid Id,
    Guid ExecutionBindingId,
    Guid ExecutionId,
    Guid CorrelationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    string IdempotencyKey,
    string RunnerType,
    string CloudEnvironment,
    string State,
    int MaxAttempts,
    int AttemptCount,
    int RetryBaseDelaySeconds,
    int TimeoutSeconds,
    DateTime? NextAttemptAtUtc,
    bool CancellationRequested,
    DateTime CreatedAtUtc,
    DateTime QueuedAtUtc,
    DateTime? StartedAtUtc,
    DateTime? CompletedAtUtc,
    Guid ConcurrencyToken)
{
    public Guid? OriginArtifactId { get; init; }
    public ArtimationRunSourceSummary? OperationalSummary { get; init; }
}

public sealed class ArtimationJobTenantException
    : Exception
{
    public ArtimationJobTenantException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed class ArtimationDispatchException
    : Exception
{
    public ArtimationDispatchException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public ArtimationDispatchException(
        string code,
        string message,
        Exception innerException)
        : base(
            message,
            innerException)
    {
        Code = code;
    }

    public ArtimationDispatchException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; } = 409;
    public string Code { get; }
}

public sealed class ArtimationRunnerRegistryException
    : Exception
{
    public ArtimationRunnerRegistryException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}