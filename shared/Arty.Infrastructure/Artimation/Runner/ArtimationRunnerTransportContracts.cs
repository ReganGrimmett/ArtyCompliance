using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using System.Text.Json.Serialization;

namespace Arty.Infrastructure.Artimation.Runner;

public sealed record ArtimationRunnerAccessToken(string Value, DateTime ExpiresAtUtc);

/// <summary>Production composition supplies a reviewed app-only Entra provider. No human/static-token fallback exists.</summary>
public interface IArtimationRunnerAccessTokenProvider
{
    Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class ArtimationRunnerAccessTokenProviderUnavailable : IArtimationRunnerAccessTokenProvider
{
    public static ArtimationRunnerAccessTokenProviderUnavailable Instance { get; } = new();
    private ArtimationRunnerAccessTokenProviderUnavailable() { }
    public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new ArtimationRunnerHostException("artimation.runner.host.app_only_provider_unavailable");
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerClaimRequest(Guid RequestId, int ProtocolVersion,
    string ApplicationVersion, string BuildSha256);

// Exact existing/pending wire response. It carries no native execution authority by itself.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerClaimControl(Guid RequestId, Guid TargetOrganizationId, Guid JobId,
    Guid AttemptId, Guid ExecutionId, Guid RunnerInstanceId, int AttemptNumber, string JobState, string AttemptState,
    Guid LeaseToken, DateTime LeaseExpiresAtUtc, int ProtocolVersion, string ApplicationVersion,
    string BuildSha256, int TimeoutSeconds, bool WasReplay);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerLeaseRequest(Guid LeaseToken, int ProtocolVersion,
    string ApplicationVersion, string BuildSha256);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerInvocationOutcomeRequest(Guid LeaseToken, int ProtocolVersion,
    string ApplicationVersion, string BuildSha256, Guid ExpectedConcurrencyToken, bool Succeeded,
    string OutputsJson, string? FailureCode = null, string? FailureMessage = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerRegistryHeartbeatRequest(Guid ExpectedConcurrencyToken,
    int ProtocolVersion, string ApplicationVersion, string BuildSha256);

public sealed record ArtimationRunnerAdmittedAction(ArtimationInvocationReceipt Receipt,
    ArtimationNativeActionRequest Request);
public sealed record ArtimationRunnerAdmission(ArtimationScheduleDecision Decision,
    IReadOnlyList<ArtimationRunnerAdmittedAction> Actions);
public sealed record ArtimationRunnerObservationReceipt(ArtimationInvocationReceipt Receipt,
    ArtimationScheduleDecision Decision);

// The API's current complete response has more operational fields. Only these exact identity/state fields are consumed.
// Unknown fields here are server projections, not an input authority or a new executable instruction.
public sealed record ArtimationRunnerJobCompletion(Guid Id, Guid ExecutionId,
    Guid TargetOrganizationId, string State, bool CancellationRequested, DateTime? CompletedAtUtc);

public interface IArtimationRunnerTransport
{
    Task<ArtimationRunnerDescriptor> SelfAsync(CancellationToken cancellationToken = default);
    Task<ArtimationRunnerDescriptor> RegistryHeartbeatAsync(ArtimationRunnerDescriptor current,
        CancellationToken cancellationToken = default);
    Task<ArtimationRunnerClaimControl?> ClaimAsync(Guid target, Guid requestId,
        CancellationToken cancellationToken = default);
    Task<ArtimationDispatchControl> StartAsync(ArtimationRunnerClaimControl lease,
        CancellationToken cancellationToken = default);
    Task<ArtimationDispatchControl> HeartbeatAsync(ArtimationRunnerClaimControl lease,
        CancellationToken cancellationToken = default);
    Task<ArtimationRunnerAdmission> AdmitNextAsync(ArtimationRunnerClaimControl lease,
        CancellationToken cancellationToken = default);
    Task<ArtimationRunnerObservationReceipt> ObserveAsync(ArtimationRunnerClaimControl lease,
        ArtimationNativeActionResult result, CancellationToken cancellationToken = default);
    Task<ArtimationRunnerJobCompletion> CompleteAsync(ArtimationRunnerClaimControl lease,
        CancellationToken cancellationToken = default);
}

public interface IArtimationNativeAttemptExecutor : IAsyncDisposable
{
    Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request,
        CancellationToken cancellationToken = default);
}

public interface IArtimationNativeAttemptSettlement
{
    Task SettleAsync(bool succeeded, CancellationToken cancellationToken = default);
}
public interface IArtimationNativeAttemptExecutorFactory
{
    Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease,
        CancellationToken cancellationToken = default);
}

public sealed class ArtimationRunnerHostException : Exception
{
    public ArtimationRunnerHostException(string code, int? statusCode = null)
        : base("The runner operation could not be completed safely.")
    { Code = code; StatusCode = statusCode; }
    public string Code { get; }
    public int? StatusCode { get; }
    public bool IsTransient => StatusCode is 408 or 429 or 502 or 503 or 504 || Code == "artimation.runner.host.transport_unavailable";
}

public sealed record ArtimationRunnerAttemptExit(string ReasonCode, bool TerminalAcknowledged);