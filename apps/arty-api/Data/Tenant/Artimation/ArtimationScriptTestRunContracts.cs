using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;

namespace Arty.Api.Data.Tenant.Artimation;

public static class ArtimationScriptTestRunStates
{
    public const string Queued = "Queued";
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
    public const string TimedOut = "TimedOut";

    public static IReadOnlySet<string> Terminal
    {
        get;
    } =
        new HashSet<string>(
            new[]
            {
                Succeeded,
                Failed,
                Cancelled,
                TimedOut
            },
            StringComparer.Ordinal);
}

public sealed record ArtimationScriptValidatedDraftRuntimeState(
    Guid ScriptDefinitionId,
    string SourceType,
    Guid OwnerOrganizationId,
    Guid ConcurrencyToken,
    Guid ValidationSnapshotId,
    NormalizedArtimationScriptDraft Draft,
    string ContentSha256,
    string ContractFingerprint,
    string DraftFingerprint);

public sealed record QueueArtimationScriptTestRunCommand(
    Guid ScriptDefinitionId,
    Guid TargetOrganizationId,
    Guid ExpectedScriptConcurrencyToken,
    Guid ValidationSnapshotId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ParametersJson,
    int? TimeoutSeconds,
    ArtimationActorContext Actor);

public sealed record ClaimArtimationScriptTestRunCommand(
    Guid TargetOrganizationId,
    Guid RunnerInstanceId,
    Guid TargetMachineId);

public sealed record HeartbeatArtimationScriptTestRunCommand(
    Guid TargetOrganizationId,
    Guid TestRunId,
    Guid RunnerInstanceId,
    Guid AttemptId,
    Guid LeaseToken,
    Guid ExpectedConcurrencyToken);

public sealed record CompleteArtimationScriptTestRunCommand(
    Guid TargetOrganizationId,
    Guid TestRunId,
    Guid RunnerInstanceId,
    Guid AttemptId,
    Guid LeaseToken,
    Guid ExpectedConcurrencyToken,
    bool Succeeded,
    string? OutputManifestJson,
    string? FailureCode);

public sealed record CancelArtimationScriptTestRunCommand(
    Guid ScriptDefinitionId,
    Guid TargetOrganizationId,
    Guid TestRunId,
    Guid ExpectedConcurrencyToken,
    ArtimationActorContext Actor);

public sealed record ArtimationScriptTestRunState(
    Guid Id,
    Guid ScriptDefinitionId,
    Guid ValidationSnapshotId,
    Guid ExecutionId,
    Guid TargetOrganizationId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    string CloudEnvironment,
    string DraftFingerprint,
    string ContentSha256,
    string ContractFingerprint,
    string RuntimeEngine,
    int TimeoutSeconds,
    string State,
    Guid RequestedByUserId,
    DateTime CreatedAtUtc,
    Guid? RunnerInstanceId,
    Guid? TargetMachineId,
    Guid? AttemptId,
    string? RunnerApplicationVersion,
    string? RunnerBuildSha256,
    DateTime? StartedAtUtc,
    bool CancellationRequested,
    DateTime? CompletedAtUtc,
    Guid? TestSnapshotId,
    string? FailureCode,
    Guid ConcurrencyToken);

public sealed record ArtimationScriptTestRunLease(
    ArtimationScriptTestRunState Run,
    Guid LeaseToken,
    DateTime LeaseExpiresAtUtc,
    WindowsPowerShellTestExecutionRequest Request);

public sealed class ArtimationScriptTestRunException
    : Exception
{
    public ArtimationScriptTestRunException(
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