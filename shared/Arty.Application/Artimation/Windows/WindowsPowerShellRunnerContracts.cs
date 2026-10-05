using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation.Scripts;

namespace Arty.Application.Artimation.Windows;

public sealed record WindowsPowerShellParameterBinding(
    string Name,
    string ValueType,
    bool Required,
    string? ValueJson,
    bool Sensitive = false);

public sealed record WindowsPowerShellEnvironmentVariable(
    string Name,
    string Value,
    bool Sensitive = true);

public sealed record WindowsPowerShellExecutionBinding(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid ScriptOwnerOrganizationId,
    Guid ScriptDefinitionId,
    Guid ScriptVersionId,
    string ScriptPublicationFingerprint,
    string ScriptContentBase64,
    string ScriptContentSha256,
    string RuntimeEngine,
    IReadOnlyList<WindowsPowerShellParameterBinding>
        Parameters,
    IReadOnlyList<ArtimationScriptOutputDefinition>
        Outputs,
    IReadOnlyList<ArtimationScriptModuleRequirement>
        RequiredModules,
    IReadOnlyList<string>
        RequiredRunnerCapabilities,
    IReadOnlyList<WindowsPowerShellEnvironmentVariable>
        EnvironmentVariables);

/// <summary>
/// Common process-isolation inputs. Published and sealed-draft identities remain
/// on their separate request contracts and are validated before sandbox entry.
/// </summary>
public interface IWindowsPowerShellRuntimeRequest
{
    Guid ExecutionId { get; }
    Guid ActorOrganizationId { get; }
    Guid TargetOrganizationId { get; }
    Guid RunnerInstanceId { get; }
    Guid TargetMachineId { get; }
    Guid ConnectionId { get; }
    Guid ConnectionVersionId { get; }
    string ConnectionFingerprint { get; }
    Guid ScriptDefinitionId { get; }
    string ScriptContentBase64 { get; }
    string ScriptContentSha256 { get; }
    string RuntimeEngine { get; }
    IReadOnlyList<WindowsPowerShellParameterBinding> Parameters { get; }
    IReadOnlyList<ArtimationScriptOutputDefinition> Outputs { get; }
    IReadOnlyList<ArtimationScriptModuleRequirement> RequiredModules { get; }
    IReadOnlyList<string> RequiredRunnerCapabilities { get; }
    IReadOnlyList<WindowsPowerShellEnvironmentVariable> EnvironmentVariables { get; }
    IReadOnlyList<string> AllowedHosts { get; }
    int TimeoutSeconds { get; }
}

public sealed record WindowsPowerShellTestExecutionRequest(
    Guid TestRunId,
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid RunnerInstanceId,
    Guid TargetMachineId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid ScriptDefinitionId,
    Guid ValidationSnapshotId,
    string DraftFingerprint,
    string ScriptContentBase64,
    string ScriptContentSha256,
    string ContractFingerprint,
    string RuntimeEngine,
    IReadOnlyList<WindowsPowerShellParameterBinding>
        Parameters,
    IReadOnlyList<ArtimationScriptOutputDefinition>
        Outputs,
    IReadOnlyList<ArtimationScriptModuleRequirement>
        RequiredModules,
    IReadOnlyList<string>
        RequiredRunnerCapabilities,
    IReadOnlyList<WindowsPowerShellEnvironmentVariable>
        EnvironmentVariables,
    IReadOnlyList<string>
        AllowedHosts,
    int TimeoutSeconds = 120) : IWindowsPowerShellRuntimeRequest;

public sealed record WindowsPowerShellTestExecutionResult(
    Guid TestRunId,
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid RunnerInstanceId,
    Guid TargetMachineId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid ScriptDefinitionId,
    Guid ValidationSnapshotId,
    string DraftFingerprint,
    string ScriptContentSha256,
    string ContractFingerprint,
    string RuntimeEngine,
    bool Succeeded,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    string OutputManifestJson,
    IReadOnlyList<WindowsPowerShellCapturedOutput>
        Outputs,
    string StandardOutput,
    string StandardError,
    bool StandardOutputTruncated,
    bool StandardErrorTruncated,
    string? ErrorCode,
    string? ErrorMessage,
    string? RunnerIdentitySid = null,
    string? RunnerIdentityName = null,
    IReadOnlyList<string>? ResolvedDestinations = null);
public sealed record WindowsPowerShellExecutionRequest(
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    Guid RunnerInstanceId,
    Guid TargetMachineId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid ScriptDefinitionId,
    Guid ScriptVersionId,
    string ScriptPublicationFingerprint,
    string ScriptContentBase64,
    string ScriptContentSha256,
    string RuntimeEngine,
    IReadOnlyList<WindowsPowerShellParameterBinding>
        Parameters,
    IReadOnlyList<ArtimationScriptOutputDefinition>
        Outputs,
    IReadOnlyList<ArtimationScriptModuleRequirement>
        RequiredModules,
    IReadOnlyList<string>
        RequiredRunnerCapabilities,
    IReadOnlyList<WindowsPowerShellEnvironmentVariable>
        EnvironmentVariables,
    IReadOnlyList<string>
        AllowedHosts,
    int TimeoutSeconds = 120,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] Arty.Application.Artimation.Workflow.ArtimationRecipeAuthoringTestBinding? AuthoringTest = null) : IWindowsPowerShellRuntimeRequest;

public sealed record WindowsPowerShellCapturedOutput(
    string Key,
    string Kind,
    string FileName,
    string ContentType,
    byte[] Content,
    string Sha256Hex);

public sealed record WindowsPowerShellExecutionResult(
    Guid ExecutionId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    Guid RunnerInstanceId,
    Guid TargetMachineId,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    string ConnectionFingerprint,
    Guid ScriptDefinitionId,
    Guid ScriptVersionId,
    string ScriptPublicationFingerprint,
    string ScriptContentSha256,
    string RuntimeEngine,
    bool Succeeded,
    DateTime StartedAtUtc,
    DateTime CompletedAtUtc,
    string OutputManifestJson,
    IReadOnlyList<WindowsPowerShellCapturedOutput>
        Outputs,
    string StandardOutput,
    string StandardError,
    bool StandardOutputTruncated,
    bool StandardErrorTruncated,
    string? ErrorCode,
    string? ErrorMessage,
    string? RunnerIdentitySid = null,
    string? RunnerIdentityName = null,
    IReadOnlyList<string>? ResolvedDestinations = null);

public static class WindowsPowerShellFailureCodes
{
    public const string UnsupportedPlatform =
        "artimation.windows_runner.powershell.unsupported_platform";

    public const string IsolationUnavailable =
        "artimation.windows_runner.powershell.isolation_unavailable";

    public const string RuntimeUnavailable =
        "artimation.windows_runner.powershell.runtime_unavailable";

    public const string ModuleUnavailable =
        "artimation.windows_runner.powershell.module_unavailable";

    public const string PolicyDenied =
        "artimation.windows_runner.powershell.policy_denied";

    public const string ProcessFailed =
        "artimation.windows_runner.powershell.process_failed";

    public const string OutputInvalid =
        "artimation.windows_runner.powershell.output_invalid";

    public const string CleanupFailed =
        "artimation.windows_runner.powershell.cleanup_failed";

    public const string Timeout =
        "artimation.windows_runner.powershell.timeout";
}

public static class WindowsPowerShellRunnerRules
{
    public const int MaximumAllowedHosts = 100;
    public const int MaximumEnvironmentVariables = 64;
    public const int MaximumStandardOutputChars = 131_072;
    public const int MaximumStandardErrorChars = 131_072;
    public const long MaximumCapturedOutputBytes = 104_857_600;
    public const long MaximumSingleOutputBytes = 52_428_800;

    private static readonly Regex HashPattern =
        new(
            "^[a-f0-9]{64}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly Regex EnvironmentNamePattern =
        new(
            "^ARTY_SECRET_[A-Z0-9_]{1,100}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    private static readonly Regex FileNamePattern =
        new(
            "^[A-Za-z0-9][A-Za-z0-9._ -]{0,199}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static byte[] Validate(WindowsPowerShellExecutionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireGuid(request.ArtimationDefinitionId, nameof(request.ArtimationDefinitionId));
        if(!Arty.Application.Artimation.Workflow.ArtimationNativePurposeRules.IsValid(request.ArtimationVersionId,
            request.ActorOrganizationId,request.TargetOrganizationId,request.AssessmentId,request.ArtimationDefinitionId,
            request.ExecutionId,request.RunnerInstanceId,request.AuthoringTest)||request.AuthoringTest is { } test&&
            (test.ConnectionId!=request.ConnectionId||test.ConnectionVersionId!=request.ConnectionVersionId||test.ConnectionFingerprint!=request.ConnectionFingerprint))
            throw new WindowsRunnerValidationException("Published or immutable authoring-test purpose is required.");
        RequireGuid(request.ScriptVersionId, nameof(request.ScriptVersionId));
        RequireHash(request.ScriptPublicationFingerprint, nameof(request.ScriptPublicationFingerprint));
        return ValidateRuntime(request);
    }

    public static byte[] Validate(WindowsPowerShellTestExecutionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        RequireGuid(request.TestRunId, nameof(request.TestRunId));
        RequireGuid(request.ValidationSnapshotId, nameof(request.ValidationSnapshotId));
        RequireHash(request.DraftFingerprint, nameof(request.DraftFingerprint));
        RequireHash(request.ContractFingerprint, nameof(request.ContractFingerprint));
        if (request.ActorOrganizationId != request.TargetOrganizationId)
        {
            throw new WindowsRunnerValidationException(
                "Governed draft testing requires the direct owner target.");
        }
        return ValidateRuntime(request);
    }

    private static byte[] ValidateRuntime(IWindowsPowerShellRuntimeRequest request)
    {
        RequireGuid(request.ExecutionId, nameof(request.ExecutionId));
        RequireGuid(request.ActorOrganizationId, nameof(request.ActorOrganizationId));
        RequireGuid(request.TargetOrganizationId, nameof(request.TargetOrganizationId));
        RequireGuid(request.RunnerInstanceId, nameof(request.RunnerInstanceId));
        RequireGuid(request.TargetMachineId, nameof(request.TargetMachineId));
        RequireGuid(request.ConnectionId, nameof(request.ConnectionId));
        RequireGuid(request.ConnectionVersionId, nameof(request.ConnectionVersionId));
        RequireGuid(request.ScriptDefinitionId, nameof(request.ScriptDefinitionId));
        RequireHash(request.ConnectionFingerprint, nameof(request.ConnectionFingerprint));
        RequireHash(request.ScriptContentSha256, nameof(request.ScriptContentSha256));

        if (
            request.TimeoutSeconds <
                WindowsRunnerRules.MinimumTimeoutSeconds ||
            request.TimeoutSeconds >
                WindowsRunnerRules.MaximumTimeoutSeconds)
        {
            throw new WindowsRunnerValidationException(
                $"TimeoutSeconds must be between " +
                $"{WindowsRunnerRules.MinimumTimeoutSeconds} and " +
                $"{WindowsRunnerRules.MaximumTimeoutSeconds}.");
        }

        if (
            !ArtimationScriptRuntimeEngines.All.Contains(
                request.RuntimeEngine))
        {
            throw new WindowsRunnerValidationException(
                "RuntimeEngine is not a supported governed PowerShell engine.");
        }

        var scriptBytes =
            DecodeScript(
                request.ScriptContentBase64);

        if (
            scriptBytes.Length < 1 ||
            scriptBytes.Length >
                ArtimationScriptRules.MaximumScriptBytes)
        {
            throw new WindowsRunnerValidationException(
                $"Governed Script content must be 1-" +
                $"{ArtimationScriptRules.MaximumScriptBytes} bytes.");
        }

        var actualHash =
            Convert.ToHexString(
                    SHA256.HashData(scriptBytes))
                .ToLowerInvariant();

        if (
            !string.Equals(
                actualHash,
                request.ScriptContentSha256,
                StringComparison.Ordinal))
        {
            throw new WindowsRunnerValidationException(
                "Governed Script bytes do not match ScriptContentSha256.");
        }

        ValidateParameters(
            request.Parameters);

        ValidateOutputs(
            request.Outputs);

        ValidateModules(
            request.RequiredModules);

        ValidateCapabilities(
            request.RequiredRunnerCapabilities);

        ValidateEnvironment(
            request.EnvironmentVariables);

        ValidateHosts(
            request.AllowedHosts);

        return scriptBytes;
    }

    public static string OutputFileName(
        ArtimationScriptOutputDefinition output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (
            string.Equals(
                output.Kind,
                ArtimationScriptOutputKinds.File,
                StringComparison.Ordinal))
        {
            RequireOutputFileName(
                output.FileName,
                output.Key);

            return output.FileName!;
        }

        var safe =
            new string(
                output.Key
                    .Select(
                        value =>
                            char.IsLetterOrDigit(value) ||
                            value is '.' or '_' or '-'
                                ? value
                                : '_')
                    .ToArray());

        return string.Equals(
                output.Kind,
                ArtimationScriptOutputKinds.Json,
                StringComparison.Ordinal)
            ? safe + ".json"
            : safe + ".metadata.json";
    }

    public static bool IsSha256(
        string? value) =>
        value is not null &&
        HashPattern.IsMatch(
            value);

    private static byte[] DecodeScript(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new WindowsRunnerValidationException(
                "ScriptContentBase64 is required.");
        }

        try
        {
            return Convert.FromBase64String(
                value);
        }
        catch (FormatException)
        {
            throw new WindowsRunnerValidationException(
                "ScriptContentBase64 is invalid.");
        }
    }

    private static void ValidateParameters(
        IReadOnlyList<WindowsPowerShellParameterBinding>? values)
    {
        if (values is null)
        {
            throw new WindowsRunnerValidationException(
                "Parameters is required.");
        }

        if (
            values.Count >
                ArtimationScriptRules.MaximumParameters)
        {
            throw new WindowsRunnerValidationException(
                $"Parameters cannot exceed " +
                $"{ArtimationScriptRules.MaximumParameters} entries.");
        }

        var names =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var value in values)
        {
            if (
                string.IsNullOrWhiteSpace(
                    value.Name) ||
                value.Name.Length > 64)
            {
                throw new WindowsRunnerValidationException(
                    "PowerShell parameter name is invalid.");
            }

            if (!names.Add(value.Name))
            {
                throw new WindowsRunnerValidationException(
                    $"Duplicate PowerShell parameter '{value.Name}'.");
            }

            if (
                !ArtimationScriptParameterValueTypes.All
                    .Contains(
                        value.ValueType))
            {
                throw new WindowsRunnerValidationException(
                    $"PowerShell parameter '{value.Name}' has an unsupported value type.");
            }

            if (
                value.Required &&
                value.ValueJson is null)
            {
                throw new WindowsRunnerValidationException(
                    $"Required PowerShell parameter '{value.Name}' does not have a value.");
            }

            if (value.ValueJson is null)
            {
                continue;
            }

            JsonDocument document;

            try
            {
                document =
                    JsonDocument.Parse(
                        value.ValueJson);
            }
            catch (JsonException)
            {
                throw new WindowsRunnerValidationException(
                    $"PowerShell parameter '{value.Name}' does not contain valid JSON.");
            }

            using (document)
            {
                ValidateParameterValue(
                    value,
                    document.RootElement);
            }
        }
    }

    private static void ValidateParameterValue(
        WindowsPowerShellParameterBinding parameter,
        JsonElement value)
    {
        if (
            string.Equals(
                parameter.ValueType,
                ArtimationScriptParameterValueTypes.String,
                StringComparison.Ordinal) &&
            value.ValueKind !=
                JsonValueKind.String)
        {
            throw ParameterType(parameter);
        }

        if (
            string.Equals(
                parameter.ValueType,
                ArtimationScriptParameterValueTypes.Integer,
                StringComparison.Ordinal) &&
            (
                value.ValueKind !=
                    JsonValueKind.Number ||
                !value.TryGetInt64(out _)
            ))
        {
            throw ParameterType(parameter);
        }

        if (
            string.Equals(
                parameter.ValueType,
                ArtimationScriptParameterValueTypes.Boolean,
                StringComparison.Ordinal) &&
            value.ValueKind is not
                JsonValueKind.True and not
                JsonValueKind.False)
        {
            throw ParameterType(parameter);
        }

        if (
            string.Equals(
                parameter.ValueType,
                ArtimationScriptParameterValueTypes.Guid,
                StringComparison.Ordinal) &&
            (
                value.ValueKind !=
                    JsonValueKind.String ||
                !Guid.TryParse(
                    value.GetString(),
                    out var guid) ||
                guid == Guid.Empty
            ))
        {
            throw ParameterType(parameter);
        }
    }

    private static WindowsRunnerValidationException
        ParameterType(
            WindowsPowerShellParameterBinding parameter) =>
        new(
            $"PowerShell parameter '{parameter.Name}' " +
            $"does not match declared type '{parameter.ValueType}'.");

    private static void ValidateOutputs(
        IReadOnlyList<ArtimationScriptOutputDefinition>? outputs)
    {
        if (
            outputs is null ||
            outputs.Count == 0)
        {
            throw new WindowsRunnerValidationException(
                "At least one governed PowerShell output is required.");
        }

        if (
            outputs.Count >
                ArtimationScriptRules.MaximumOutputs)
        {
            throw new WindowsRunnerValidationException(
                $"Outputs cannot exceed " +
                $"{ArtimationScriptRules.MaximumOutputs} entries.");
        }

        var keys =
            new HashSet<string>(
                StringComparer.Ordinal);

        var fileNames =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var output in outputs)
        {
            if (
                string.IsNullOrWhiteSpace(
                    output.Key) ||
                output.Key.Length > 128 ||
                !keys.Add(output.Key) ||
                !ArtimationScriptOutputKinds.All
                    .Contains(
                        output.Kind))
            {
                throw new WindowsRunnerValidationException(
                    "Governed PowerShell output contract is invalid.");
            }

            var fileName =
                OutputFileName(
                    output);

            if (!fileNames.Add(fileName))
            {
                throw new WindowsRunnerValidationException(
                    $"Duplicate governed PowerShell output file '{fileName}'.");
            }

            if (
                fileName.Contains(
                    "..",
                    StringComparison.Ordinal) ||
                fileName.IndexOfAny(
                    new[]
                    {
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar,
                        Path.VolumeSeparatorChar
                    }) >= 0)
            {
                throw new WindowsRunnerValidationException(
                    $"Governed PowerShell output '{output.Key}' contains an unsafe file name.");
            }
        }
    }

    private static void RequireOutputFileName(
        string? fileName,
        string key)
    {
        if (
            string.IsNullOrWhiteSpace(fileName) ||
            !FileNamePattern.IsMatch(fileName) ||
            fileName.Contains(
                "..",
                StringComparison.Ordinal))
        {
            throw new WindowsRunnerValidationException(
                $"File output '{key}' requires a safe leaf file name.");
        }
    }

    private static void ValidateModules(
        IReadOnlyList<ArtimationScriptModuleRequirement>? values)
    {
        if (values is null)
        {
            throw new WindowsRunnerValidationException(
                "RequiredModules is required.");
        }

        if (
            values.Count >
                ArtimationScriptRules.MaximumModules)
        {
            throw new WindowsRunnerValidationException(
                $"RequiredModules cannot exceed " +
                $"{ArtimationScriptRules.MaximumModules} entries.");
        }

        var names =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var value in values)
        {
            if (
                string.IsNullOrWhiteSpace(value.Name) ||
                value.Name.Length > 128 ||
                !names.Add(value.Name) ||
                !Version.TryParse(
                    value.MinimumVersion,
                    out _))
            {
                throw new WindowsRunnerValidationException(
                    "Governed PowerShell module requirement is invalid.");
            }
        }
    }

    private static void ValidateCapabilities(
        IReadOnlyList<string>? values)
    {
        if (values is null)
        {
            throw new WindowsRunnerValidationException(
                "RequiredRunnerCapabilities is required.");
        }

        if (
            values.Count >
                ArtimationScriptRules.MaximumCapabilities ||
            values.Any(
                value =>
                    string.IsNullOrWhiteSpace(value) ||
                    value.Length > 128))
        {
            throw new WindowsRunnerValidationException(
                "RequiredRunnerCapabilities is invalid.");
        }
    }

    private static void ValidateEnvironment(
        IReadOnlyList<WindowsPowerShellEnvironmentVariable>? values)
    {
        if (values is null)
        {
            throw new WindowsRunnerValidationException(
                "EnvironmentVariables is required.");
        }

        if (values.Count > MaximumEnvironmentVariables)
        {
            throw new WindowsRunnerValidationException(
                $"EnvironmentVariables cannot exceed " +
                $"{MaximumEnvironmentVariables} entries.");
        }

        var names =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var value in values)
        {
            if (
                !EnvironmentNamePattern.IsMatch(
                    value.Name) ||
                !names.Add(value.Name) ||
                value.Value is null ||
                value.Value.Length > 32_768)
            {
                throw new WindowsRunnerValidationException(
                    "Governed PowerShell environment variable is invalid.");
            }
        }
    }

    private static void ValidateHosts(
        IReadOnlyList<string>? hosts)
    {
        if (hosts is null)
        {
            throw new WindowsRunnerValidationException(
                "AllowedHosts is required.");
        }

        if (hosts.Count > MaximumAllowedHosts)
        {
            throw new WindowsRunnerValidationException(
                $"AllowedHosts cannot exceed " +
                $"{MaximumAllowedHosts} entries.");
        }

        var distinct =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var host in hosts)
        {
            if (
                string.IsNullOrWhiteSpace(host) ||
                host.Length > 253 ||
                host.Contains(
                    "://",
                    StringComparison.Ordinal) ||
                host.Contains('/') ||
                host.Contains('\\') ||
                host.Contains(':') ||
                Uri.CheckHostName(host) ==
                    UriHostNameType.Unknown ||
                !distinct.Add(host))
            {
                throw new WindowsRunnerValidationException(
                    $"Allowed host '{host}' is invalid.");
            }
        }
    }

    private static void RequireGuid(
        Guid value,
        string field)
    {
        if (value == Guid.Empty)
        {
            throw new WindowsRunnerValidationException(
                $"{field} is required.");
        }
    }

    private static void RequireHash(
        string? value,
        string field)
    {
        if (
            value is null ||
            !HashPattern.IsMatch(value))
        {
            throw new WindowsRunnerValidationException(
                $"{field} must contain a lowercase SHA-256 value.");
        }
    }
}