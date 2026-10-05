using Arty.Application.Artimation.Evidence;
using System.Text.Json;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;

namespace Arty.Artimation.WindowsRunner;

/// <summary>
/// Maps one durable scheduled action to the existing hardened Windows Runner.
/// The runner remains stateless between actions; all allowed roots come from the
/// target-owned connection envelope.
/// </summary>
public sealed class WindowsWorkflowActionAdapter
{
    private readonly IWindowsRunner _runner;

    public WindowsWorkflowActionAdapter(
        IWindowsRunner? runner = null)
    {
        _runner =
            runner ??
            new SafeWindowsRunner();
    }

    public async Task<ArtimationNativeActionResult>
        ExecuteAsync(
            ArtimationNativeActionRequest request,
            Guid targetMachineId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        if (
            request.InvocationId ==
                Guid.Empty ||
            request.InvocationConcurrencyToken ==
                Guid.Empty ||
            request.ExecutionId ==
                Guid.Empty ||
            request.AttemptId ==
                Guid.Empty ||
            request.RunnerInstanceId ==
                Guid.Empty ||
            request.TargetOrganizationId ==
                Guid.Empty ||
            targetMachineId ==
                Guid.Empty ||
            !ArtimationNativePurposeRules.IsValid(request) ||
            request.ActionVersion !=
                1)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .SessionMismatch,
                "Windows action identity is invalid.");
        }

        if (
            request.NotAfterUtc.Kind !=
                DateTimeKind.Utc ||
            request.NotAfterUtc <=
                DateTime.UtcNow)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .DeadlineExceeded,
                "Windows action deadline has elapsed.");
        }

        if (
            string.Equals(
                request.ActionType,
                "script.powershell",
                StringComparison.Ordinal))
        {
            return await ExecutePowerShellAsync(
                request,
                targetMachineId,
                cancellationToken);
        }

        WindowsRunnerStep step;

        try
        {
            using var document =
                JsonDocument.Parse(
                    request.InputsJson);

            step =
                Map(
                    request,
                    document.RootElement);
        }
        catch (
            Exception exception)
            when (
                exception is JsonException ||
                exception is InvalidOperationException ||
                exception is KeyNotFoundException)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .ExecutionFailed,
                exception.Message);
        }

        var remaining =
            request.NotAfterUtc -
            DateTime.UtcNow;

        var timeout =
            Math.Max(
                1,
                Math.Min(
                    request.TimeoutSeconds,
                    (int)Math.Ceiling(
                        remaining.TotalSeconds)));

        var result =
            await _runner.ExecuteAsync(
                new WindowsRunnerExecutionRequest(
                    request.ExecutionId,
                    request.ActorOrganizationId,
                    request.TargetOrganizationId,
                    request.AssessmentId,
                    request.ArtimationDefinitionId,
                    request.ArtimationVersionId,
                    request.RunnerInstanceId,
                    targetMachineId,
                    request.AllowedFileRoots,
                    request.AllowedRegistryRoots,
                    new[]
                    {
                        step
                    },
                    timeout, request.AuthoringTest),
                cancellationToken);

        if (!result.Succeeded)
        {
            return Failure(
                request,
                result.ErrorCode ??
                    ArtimationNativeActionFailureCodes
                        .ExecutionFailed,
                result.ErrorMessage ??
                    "Windows action execution failed.");
        }

        if (result.Results.Count != 1)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .ExecutionFailed,
                "Windows action returned an unexpected result cardinality.");
        }

        try
        {
            return Success(
                request,
                Outputs(
                    request.ActionType,
                    result.Results[0]));
        }
        catch (
            Exception exception)
            when (
                exception is JsonException ||
                exception is InvalidOperationException ||
                exception is KeyNotFoundException)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .ExecutionFailed,
                exception.Message);
        }
    }

    private async Task<ArtimationNativeActionResult>
        ExecutePowerShellAsync(
            ArtimationNativeActionRequest request,
            Guid targetMachineId,
            CancellationToken cancellationToken)
    {
        var binding =
            request.PowerShell;

        if (binding is null)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .ExecutionFailed,
                "Governed PowerShell action is missing its server-owned runtime binding.");
        }

        var remaining =
            request.NotAfterUtc -
            DateTime.UtcNow;

        var timeout =
            Math.Max(
                1,
                Math.Min(
                    request.TimeoutSeconds,
                    (int)Math.Ceiling(
                        remaining.TotalSeconds)));

        var powerShellRequest =
                new WindowsPowerShellExecutionRequest(
                    request.ExecutionId,
                    request.ActorOrganizationId,
                    request.TargetOrganizationId,
                    request.AssessmentId,
                    request.ArtimationDefinitionId,
                    request.ArtimationVersionId,
                    request.RunnerInstanceId,
                    targetMachineId,
                    binding.ConnectionId,
                    binding.ConnectionVersionId,
                    binding.ConnectionFingerprint,
                    binding.ScriptDefinitionId,
                    binding.ScriptVersionId,
                    binding.ScriptPublicationFingerprint,
                    binding.ScriptContentBase64,
                    binding.ScriptContentSha256,
                    binding.RuntimeEngine,
                    binding.Parameters,
                    binding.Outputs,
                    binding.RequiredModules,
                    binding.RequiredRunnerCapabilities,
                    binding.EnvironmentVariables,
                    request.AllowedHosts,
                    timeout, request.AuthoringTest);
        var result = await _runner.ExecutePowerShellAsync(powerShellRequest, cancellationToken);

        if (!result.Succeeded)
        {
            return Failure(
                request,
                result.ErrorCode ??
                    ArtimationNativeActionFailureCodes
                        .ExecutionFailed,
                result.ErrorMessage ??
                    "Governed PowerShell execution failed.");
        }

        if (
            result.ExecutionId !=
                request.ExecutionId ||
            result.ActorOrganizationId !=
                request.ActorOrganizationId ||
            result.TargetOrganizationId !=
                request.TargetOrganizationId ||
            result.AssessmentId !=
                request.AssessmentId ||
            result.ArtimationDefinitionId !=
                request.ArtimationDefinitionId ||
            result.ArtimationVersionId !=
                request.ArtimationVersionId ||
            result.RunnerInstanceId !=
                request.RunnerInstanceId ||
            result.TargetMachineId !=
                targetMachineId ||
            result.ConnectionId !=
                binding.ConnectionId ||
            result.ConnectionVersionId !=
                binding.ConnectionVersionId ||
            !string.Equals(
                result.ConnectionFingerprint,
                binding.ConnectionFingerprint,
                StringComparison.Ordinal) ||
            result.ScriptDefinitionId !=
                binding.ScriptDefinitionId ||
            result.ScriptVersionId !=
                binding.ScriptVersionId ||
            !string.Equals(
                result.ScriptPublicationFingerprint,
                binding.ScriptPublicationFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                result.ScriptContentSha256,
                binding.ScriptContentSha256,
                StringComparison.Ordinal) ||
            !string.Equals(
                result.RuntimeEngine,
                binding.RuntimeEngine,
                StringComparison.Ordinal))
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .SessionMismatch,
                "Governed PowerShell runner result identity does not match the admitted action.");
        }

        try
        {
            var captured = request.AuthoringTest is null ? ArtimationEvidenceRules.FromPowerShellRunner(result, powerShellRequest) :
                ArtimationEvidenceRules.FromAuthoringTestPowerShellRunner(result,powerShellRequest);
            using var manifest =
                JsonDocument.Parse(
                    result.OutputManifestJson);

            var outputs =
                result.Outputs
                    .OrderBy(
                        value =>
                            value.Key,
                        StringComparer.Ordinal)
                    .Select(
                        value =>
                            new
                            {
                                key =
                                    value.Key,
                                kind =
                                    value.Kind,
                                fileName =
                                    value.FileName,
                                contentType =
                                    value.ContentType,
                                bytes =
                                    value.Content.LongLength,
                                sha256 =
                                    value.Sha256Hex
                            })
                    .ToArray();

            return Success(
                request,
                Canonical(
                    new
                    {
                        manifest =
                            manifest.RootElement
                                .Clone(),
                        script =
                            new
                            {
                                ownerOrganizationId =
                                    binding
                                        .ScriptOwnerOrganizationId,
                                definitionId =
                                    binding
                                        .ScriptDefinitionId,
                                versionId =
                                    binding
                                        .ScriptVersionId,
                                publicationFingerprint =
                                    binding
                                        .ScriptPublicationFingerprint,
                                contentSha256 =
                                    binding
                                        .ScriptContentSha256
                            },
                        connection =
                            new
                            {
                                id =
                                    binding.ConnectionId,
                                versionId =
                                    binding
                                        .ConnectionVersionId,
                                fingerprint =
                                    binding
                                        .ConnectionFingerprint
                            },
                        runner =
                            new
                            {
                                instanceId =
                                    result.RunnerInstanceId,
                                identitySid =
                                    result.RunnerIdentitySid,
                                identityName =
                                    result.RunnerIdentityName,
                                resolvedDestinations =
                                    result.ResolvedDestinations ??
                                    Array.Empty<string>()
                            },
                        outputs
                    })) with { CapturedOutputs = captured.Select(value => new ArtimationNativeOutputCapture(
                        value.Descriptor.OutputKey, value.Content, value.Descriptor.Sha256Hex, value.Descriptor.ObservedAtUtc)).ToArray() };
        }
        catch (Exception exception) when (exception is JsonException or ArtimationEvidenceValidationException)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .ExecutionFailed,
                "Governed PowerShell runner output manifest is invalid.");
        }
    }
    internal static WindowsRunnerStep Map(
        ArtimationNativeActionRequest request,
        JsonElement inputs)
    {
        return request.ActionType switch
        {
            "windows.system-info" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .SystemInfo),

            "windows.file-metadata" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .FileMetadata,
                    Path:
                        Text(
                            inputs,
                            "path")),

            "windows.file-sha256" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .FileSha256,
                    Path:
                        Text(
                            inputs,
                            "path")),

            "windows.read-text-file" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .ReadTextFile,
                    Path:
                        Text(
                            inputs,
                            "path"),
                    MaxBytes:
                        OptionalInt(
                            inputs,
                            "maxBytes")),

            "windows.directory-listing" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .DirectoryListing,
                    Path:
                        Text(
                            inputs,
                            "path"),
                    SearchPattern:
                        OptionalText(
                            inputs,
                            "searchPattern"),
                    MaxItems:
                        OptionalInt(
                            inputs,
                            "maxItems")),

            "windows.registry-value" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .RegistryValue,
                    RegistryPath:
                        Text(
                            inputs,
                            "registryPath"),
                    RegistryValueName:
                        Text(
                            inputs,
                            "registryValueName")),

            "windows.process-snapshot" =>
                new WindowsRunnerStep(
                    request.InvocationId
                        .ToString("N"),
                    WindowsRunnerStepKind
                        .ProcessSnapshot,
                    ProcessName:
                        OptionalText(
                            inputs,
                            "processName"),
                    MaxItems:
                        OptionalInt(
                            inputs,
                            "maxItems")),

            _ =>
                throw new InvalidOperationException(
                    ArtimationNativeActionFailureCodes
                        .UnsupportedAction)
        };
    }

    internal static string Outputs(
        string actionType,
        WindowsRunnerStepResult result)
    {
        if (
            actionType ==
                "windows.read-text-file")
        {
            return Canonical(
                new
                {
                    value =
                        result.Content
                });
        }

        using var document =
            JsonDocument.Parse(
                result.Content);

        if (
            actionType ==
                "windows.file-sha256")
        {
            if (
                !document.RootElement
                    .TryGetProperty(
                        "Sha256",
                        out var hash) ||
                hash.ValueKind !=
                    JsonValueKind.String)
            {
                throw new InvalidOperationException(
                    "Windows SHA-256 result did not contain a hash.");
            }

            return Canonical(
                new
                {
                    value =
                        hash.GetString()
                });
        }

        return Canonical(
            new
            {
                result =
                    document.RootElement.Clone()
            });
    }

    private static string Text(
        JsonElement root,
        string name)
    {
        if (
            !root.TryGetProperty(
                name,
                out var value) ||
            value.ValueKind !=
                JsonValueKind.String ||
            string.IsNullOrWhiteSpace(
                value.GetString()))
        {
            throw new InvalidOperationException(
                $"Windows action input '{name}' is required.");
        }

        return value.GetString()!;
    }

    private static string? OptionalText(
        JsonElement root,
        string name)
    {
        if (!root.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (
            value.ValueKind !=
                JsonValueKind.String)
        {
            throw new InvalidOperationException(
                $"Windows action input '{name}' must be text.");
        }

        return value.GetString();
    }

    private static int? OptionalInt(
        JsonElement root,
        string name)
    {
        if (!root.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (
            value.ValueKind !=
                JsonValueKind.Number ||
            !value.TryGetInt32(
                out var result))
        {
            throw new InvalidOperationException(
                $"Windows action input '{name}' must be an integer.");
        }

        return result;
    }

    private static string Canonical(
        object value) =>
        ArtimationInvocationRules
            .CanonicalObject(
                JsonSerializer.Serialize(
                    value),
                65536);

    private static ArtimationNativeActionResult
        Success(
            ArtimationNativeActionRequest request,
            string outputs) =>
        new(
            request.InvocationId,
            request.InvocationConcurrencyToken,
            true,
            outputs,
            null,
            null);

    private static ArtimationNativeActionResult
        Failure(
            ArtimationNativeActionRequest request,
            string code,
            string message) =>
        new(
            request.InvocationId,
            request.InvocationConcurrencyToken,
            false,
            "{}",
            code,
            message.Length <=
                2000
                ? message
                : message[..2000]);
}
