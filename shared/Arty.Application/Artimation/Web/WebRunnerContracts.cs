namespace Arty.Application.Artimation.Web;

public enum WebRunnerStepKind
{
    Navigate = 1,
    Click = 2,
    Fill = 3,
    WaitForSelector = 4,
    Screenshot = 5,
    ExtractText = 6,
    ExtractAttribute = 7,
    SelectOption = 8,
    ScrollIntoView = 9,
    Clear = 10,
    Keyboard = 11,
    Hover = 12,
    DoubleClick = 13,
    WaitForLoadState = 14,
    ExtractTable = 15
}

public sealed record WebRunnerStep(
    string Key,
    WebRunnerStepKind Kind,
    string? Url = null,
    string? Selector = null,
    string? Value = null,
    string? OutputKey = null,
    string? AttributeName = null,
    string? FileName = null,
    bool FullPage = true,
    int? TimeoutMilliseconds = null,
    string? WaitState = null,
    int? MaximumRows = null,
    int? MaximumColumns = null,
    int? MaximumOutputBytes = null);

public sealed record WebRunnerExecutionRequest(
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    string StartUrl,
    IReadOnlyList<string> AllowedHosts,
    IReadOnlyList<WebRunnerStep> Steps,
    int TimeoutSeconds = 120,
    int ViewportWidth = 1440,
    int ViewportHeight = 900);

public sealed record WebRunnerCapturedFile(
    string FileName,
    string ContentType,
    byte[] Content,
    string Sha256Hex);

public sealed record WebRunnerExecutionResult(
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    bool Succeeded,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    string? FinalUrl,
    string? PageTitle,
    IReadOnlyDictionary<string, string> Outputs,
    IReadOnlyList<WebRunnerCapturedFile> CapturedFiles,
    string? ErrorCode,
    string? ErrorMessage);

public interface IWebRunner
{
    Task<WebRunnerExecutionResult> ExecuteAsync(
        WebRunnerExecutionRequest request,
        CancellationToken cancellationToken = default);
}

public static class WebRunnerFailureCodes
{
    public const string OutputValidationFailed = "artimation.web_runner.output_validation_failed";

    public const string Timeout =
        "artimation.web_runner.timeout";

    public const string BrowserExecutionFailed =
        "artimation.web_runner.browser_execution_failed";

    public const string NetworkPolicyDenied =
        "artimation.web_runner.network_policy_denied";
}