namespace Arty.Application.Artimation.Windows;

public enum WindowsRunnerStepKind
{
    SystemInfo = 1,
    FileMetadata = 2,
    FileSha256 = 3,
    ReadTextFile = 4,
    DirectoryListing = 5,
    RegistryValue = 6,
    ProcessSnapshot = 7
}

public sealed record WindowsRunnerStep(
    string Key,
    WindowsRunnerStepKind Kind,
    string? Path = null,
    string? RegistryPath = null,
    string? RegistryValueName = null,
    string? SearchPattern = null,
    string? ProcessName = null,
    int? MaxBytes = null,
    int? MaxItems = null);

public sealed record WindowsRunnerExecutionRequest(
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    Guid RunnerInstanceId,
    Guid TargetMachineId,
    IReadOnlyList<string> AllowedFileRoots,
    IReadOnlyList<string> AllowedRegistryRoots,
    IReadOnlyList<WindowsRunnerStep> Steps,
    int TimeoutSeconds = 120,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Arty.Application.Artimation.Workflow.ArtimationRecipeAuthoringTestBinding? AuthoringTest = null);

public sealed record WindowsRunnerStepResult(
    string StepKey,
    WindowsRunnerStepKind Kind,
    string ContentType,
    string Content,
    string Sha256Hex);

public sealed record WindowsRunnerExecutionResult(
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    Guid RunnerInstanceId,
    Guid TargetMachineId,
    bool Succeeded,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    IReadOnlyList<WindowsRunnerStepResult> Results,
    string? ErrorCode,
    string? ErrorMessage);

public interface IWindowsRunner
{
    Task<WindowsPowerShellTestExecutionResult> ExecutePowerShellTestAsync(
        WindowsPowerShellTestExecutionRequest request,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            "This Windows Runner implementation does not support governed PowerShell draft testing.");

    Task<WindowsRunnerExecutionResult> ExecuteAsync(
        WindowsRunnerExecutionRequest request,
        CancellationToken cancellationToken = default);

    Task<WindowsPowerShellExecutionResult>
        ExecutePowerShellAsync(
            WindowsPowerShellExecutionRequest request,
            CancellationToken cancellationToken = default) =>
        throw new NotSupportedException(
            "This Windows Runner implementation does not support governed PowerShell execution.");
}

public static class WindowsRunnerFailureCodes
{
    public const string UnsupportedPlatform =
        "artimation.windows_runner.unsupported_platform";

    public const string Timeout =
        "artimation.windows_runner.timeout";

    public const string PolicyDenied =
        "artimation.windows_runner.policy_denied";

    public const string StepFailed =
        "artimation.windows_runner.step_failed";
}