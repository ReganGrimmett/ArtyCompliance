using System.Text.Json.Serialization;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Windows;

namespace Arty.Application.Artimation.Workflow;

/// <summary>
/// Secret-free runner work item created only after a durable invocation Execute
/// receipt exists. Authenticated transport is responsible for delivering this
/// envelope to the runner instance that owns the attempt lease.
/// </summary>
public sealed record ArtimationNativeActionRequest(
    Guid InvocationId,
    Guid InvocationConcurrencyToken,
    Guid ExecutionId,
    Guid AttemptId,
    Guid RunnerInstanceId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    string ActionType,
    int ActionVersion,
    string InputsJson,
    int TimeoutSeconds,
    DateTime NotAfterUtc,
    IReadOnlyList<string> AllowedHosts,
    IReadOnlyList<string> AllowedFileRoots,
    IReadOnlyList<string> AllowedRegistryRoots,
    WindowsPowerShellExecutionBinding? PowerShell = null,
    WebRunnerDownloadExecutionBinding? WebDownload = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ArtimationRecipeAuthoringTestBinding? AuthoringTest = null, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WebMicrosoftAuthenticationBinding? MicrosoftAuthentication = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WebBrowserCollectionSessionBinding? CollectionSession = null);

public sealed record ArtimationNativeActionResult(
    Guid InvocationId,
    Guid ExpectedConcurrencyToken,
    bool Succeeded,
    string OutputsJson,
    string? FailureCode,
    string? FailureMessage,
    [property: JsonIgnore] WebRunnerDownloadCapture? DownloadCapture = null,
    [property: JsonIgnore] IReadOnlyList<ArtimationNativeOutputCapture>? CapturedOutputs = null);

public static class ArtimationNativeActionFailureCodes
{
    public const string UnsupportedAction =
        "artimation.native_action.unsupported";

    public const string DeadlineExceeded =
        "artimation.native_action.deadline_exceeded";

    public const string SessionMismatch =
        "artimation.native_action.session_mismatch";

    public const string ManifestRequired =
        "artimation.native_action.manifest_required";

    public const string ExecutionFailed =
        "artimation.native_action.execution_failed";
}

public sealed record ArtimationNativeOutputCapture(string OutputKey, [property: JsonIgnore] byte[] Content,
    string Sha256Hex, DateTime ObservedAtUtc);
