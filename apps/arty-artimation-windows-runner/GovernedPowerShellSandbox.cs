using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;

namespace Arty.Artimation.WindowsRunner;

public sealed class GovernedPowerShellSandbox
{
    private static readonly UTF8Encoding Utf8NoBom =
        new(false);

    private readonly WindowsPowerShellSandboxOptions
        _options;

    private readonly IWindowsPowerShellIsolationGuard
        _isolationGuard;

    public GovernedPowerShellSandbox(
        WindowsPowerShellSandboxOptions? options = null,
        IWindowsPowerShellIsolationGuard? isolationGuard = null)
    {
        _options =
            options ??
            WindowsPowerShellSandboxOptions
                .CreateDefault();

        _isolationGuard =
            isolationGuard ??
            WindowsPowerShellProductionIsolationGuard
                .CreateDefault();
    }

    public async Task<WindowsPowerShellExecutionResult> ExecuteAsync(
        WindowsPowerShellExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var bytes = WindowsPowerShellRunnerRules.Validate(request);
        var result = await ExecuteCoreAsync(
            request, bytes, WorkspacePath(request, request.ScriptVersionId.ToString("N")),
            cancellationToken);
        return new(
            request.ExecutionId, request.ActorOrganizationId, request.TargetOrganizationId,
            request.AssessmentId, request.ArtimationDefinitionId, request.ArtimationVersionId,
            request.RunnerInstanceId, request.TargetMachineId, request.ConnectionId,
            request.ConnectionVersionId, request.ConnectionFingerprint, request.ScriptDefinitionId,
            request.ScriptVersionId, request.ScriptPublicationFingerprint,
            request.ScriptContentSha256, request.RuntimeEngine,
            result.Succeeded, result.StartedAtUtc, result.CompletedAtUtc,
            result.OutputManifestJson, result.Outputs, result.StandardOutput, result.StandardError,
            result.StandardOutputTruncated, result.StandardErrorTruncated,
            result.ErrorCode, result.ErrorMessage, result.RunnerIdentitySid,
            result.RunnerIdentityName, result.ResolvedDestinations);
    }

    public async Task<WindowsPowerShellTestExecutionResult> ExecuteTestAsync(
        WindowsPowerShellTestExecutionRequest request,
        CancellationToken cancellationToken = default)
    {
        var bytes = WindowsPowerShellRunnerRules.Validate(request);
        var result = await ExecuteCoreAsync(
            request, bytes,
            WorkspacePath(request, Path.Combine(
                "tests", request.TestRunId.ToString("N"), request.ValidationSnapshotId.ToString("N"))),
            cancellationToken);
        return new(
            request.TestRunId, request.ExecutionId, request.ActorOrganizationId, request.TargetOrganizationId,
            request.RunnerInstanceId, request.TargetMachineId, request.ConnectionId,
            request.ConnectionVersionId, request.ConnectionFingerprint, request.ScriptDefinitionId,
            request.ValidationSnapshotId, request.DraftFingerprint,
            request.ScriptContentSha256, request.ContractFingerprint, request.RuntimeEngine,
            result.Succeeded, result.StartedAtUtc, result.CompletedAtUtc,
            result.OutputManifestJson, result.Outputs, result.StandardOutput, result.StandardError,
            result.StandardOutputTruncated, result.StandardErrorTruncated,
            result.ErrorCode, result.ErrorMessage, result.RunnerIdentitySid,
            result.RunnerIdentityName, result.ResolvedDestinations);
    }

    private async Task<SandboxResult> ExecuteCoreAsync(
        IWindowsPowerShellRuntimeRequest request,
        byte[] scriptBytes,
        string workspace,
        CancellationToken cancellationToken)
    {
        var startedAtUtc =
            DateTime.UtcNow;

        if (!OperatingSystem.IsWindows())
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WindowsPowerShellFailureCodes
                    .UnsupportedPlatform,
                "Governed PowerShell execution requires Windows.");
        }

        var executable =
            ResolveExecutable(
                request.RuntimeEngine);

        if (
            executable is null ||
            !File.Exists(executable))
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WindowsPowerShellFailureCodes
                    .RuntimeUnavailable,
                "The exact governed PowerShell runtime is not available.");
        }

        try
        {
            EnsureWorkspaceRoot();
            EnsureModulesAvailable(
                request.RequiredModules);

            await using var isolation =
                await _isolationGuard.AcquireAsync(
                    request,
                    executable,
                    workspace,
                    cancellationToken);

            Directory.CreateDirectory(
                workspace);

            RejectReparsePoint(
                workspace);

            var tempRoot =
                Path.Combine(
                    workspace,
                    "temp");

            var outputRoot =
                Path.Combine(
                    workspace,
                    "outputs");

            Directory.CreateDirectory(
                tempRoot);

            Directory.CreateDirectory(
                outputRoot);

            RejectReparsePoint(
                tempRoot);

            RejectReparsePoint(
                outputRoot);

            var scriptPath =
                Path.Combine(
                    workspace,
                    "script.ps1");

            var bootstrapPath =
                Path.Combine(
                    workspace,
                    "bootstrap.ps1");

            var parameterPath =
                Path.Combine(
                    workspace,
                    "parameters.json");

            var outputContractPath =
                Path.Combine(
                    workspace,
                    "output-contract.json");

            await File.WriteAllBytesAsync(
                scriptPath,
                scriptBytes,
                cancellationToken);

            File.SetAttributes(
                scriptPath,
                File.GetAttributes(scriptPath) |
                FileAttributes.ReadOnly);

            await File.WriteAllTextAsync(
                bootstrapPath,
                BootstrapScript,
                Utf8NoBom,
                cancellationToken);

            await File.WriteAllTextAsync(
                parameterPath,
                ParameterPayload(request),
                Utf8NoBom,
                cancellationToken);

            await File.WriteAllTextAsync(
                outputContractPath,
                OutputContract(
                    request,
                    outputRoot),
                Utf8NoBom,
                cancellationToken);

            var startInfo =
                BuildStartInfo(
                    request,
                    executable,
                    workspace,
                    tempRoot,
                    outputRoot,
                    scriptPath,
                    bootstrapPath,
                    parameterPath,
                    outputContractPath);

            using var process =
                new Process
                {
                    StartInfo =
                        startInfo,
                    EnableRaisingEvents =
                        true
                };

            using var job =
                new WindowsProcessJob();

            if (!process.Start())
            {
                throw new InvalidOperationException(
                    "Governed PowerShell process did not start.");
            }

            try
            {
                job.Assign(
                    process);

                isolation.Attach(
                    process);
            }
            catch
            {
                TryKill(
                    process);

                throw;
            }

            var standardOutputTask =
                ReadBoundedAsync(
                    process.StandardOutput,
                    _options
                        .MaximumStandardOutputChars);

            var standardErrorTask =
                ReadBoundedAsync(
                    process.StandardError,
                    _options
                        .MaximumStandardErrorChars);

            using var timeoutSource =
                CancellationTokenSource
                    .CreateLinkedTokenSource(
                        cancellationToken);

            timeoutSource.CancelAfter(
                TimeSpan.FromSeconds(
                    request.TimeoutSeconds));

            try
            {
                await process.WaitForExitAsync(
                    timeoutSource.Token);
            }
            catch (OperationCanceledException)
            {
                TryKill(
                    process);

                try
                {
                    await process.WaitForExitAsync(
                        CancellationToken.None);
                }
                catch
                {
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }

                var timedOutOutput =
                    await standardOutputTask;

                var timedOutError =
                    await standardErrorTask;

                var cleanupSucceeded =
                    TryDeleteWorkspace(
                        workspace);

                return Failure(
                    request,
                    startedAtUtc,
                    DateTime.UtcNow,
                    WindowsPowerShellFailureCodes
                        .Timeout,
                    cleanupSucceeded
                        ? "Governed PowerShell execution exceeded its configured timeout."
                        : "Governed PowerShell execution timed out and workspace cleanup failed.",
                    Redact(
                        timedOutOutput.Content,
                        request),
                    Redact(
                        timedOutError.Content,
                        request),
                    timedOutOutput.Truncated,
                    timedOutError.Truncated);
            }

            var standardOutput =
                await standardOutputTask;

            var standardError =
                await standardErrorTask;

            var redactedOutput =
                Redact(
                    standardOutput.Content,
                    request);

            var redactedError =
                Redact(
                    standardError.Content,
                    request);

            if (process.ExitCode != 0)
            {
                var cleanupSucceeded =
                    TryDeleteWorkspace(
                        workspace);

                return Failure(
                    request,
                    startedAtUtc,
                    DateTime.UtcNow,
                    WindowsPowerShellFailureCodes
                        .ProcessFailed,
                    cleanupSucceeded
                        ? $"Governed PowerShell exited with code {process.ExitCode}."
                        : $"Governed PowerShell exited with code {process.ExitCode}; workspace cleanup failed.",
                    redactedOutput,
                    redactedError,
                    standardOutput.Truncated,
                    standardError.Truncated);
            }

            IReadOnlyList<WindowsPowerShellCapturedOutput>
                outputs;

            string manifest;

            try
            {
                outputs =
                    await CaptureOutputsAsync(
                        request,
                        outputRoot,
                        cancellationToken);

                manifest =
                    Manifest(outputs);
            }
            catch (Exception exception)
                when (
                    exception is IOException ||
                    exception is InvalidOperationException ||
                    exception is JsonException ||
                    exception is UnauthorizedAccessException)
            {
                var cleanupSucceeded =
                    TryDeleteWorkspace(
                        workspace);

                return Failure(
                    request,
                    startedAtUtc,
                    DateTime.UtcNow,
                    WindowsPowerShellFailureCodes
                        .OutputInvalid,
                    cleanupSucceeded
                        ? exception.Message
                        : exception.Message +
                            " Workspace cleanup also failed.",
                    redactedOutput,
                    redactedError,
                    standardOutput.Truncated,
                    standardError.Truncated);
            }

            if (!TryDeleteWorkspace(workspace))
            {
                return Failure(
                    request,
                    startedAtUtc,
                    DateTime.UtcNow,
                    WindowsPowerShellFailureCodes
                        .CleanupFailed,
                    "Governed PowerShell workspace cleanup failed.",
                    redactedOutput,
                    redactedError,
                    standardOutput.Truncated,
                    standardError.Truncated);
            }

            return Success(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                manifest,
                outputs,
                redactedOutput,
                redactedError,
                standardOutput.Truncated,
                standardError.Truncated,
                isolation.RunnerIdentitySid,
                isolation.RunnerIdentityName,
                isolation.ResolvedDestinations);
        }
        catch (OperationCanceledException)
        {
            // The process/job and isolation lease have unwound before this
            // handler. Cancellation must remove source, parameters and outputs
            // just as a successful or timed-out attempt does.
            if (!TryDeleteWorkspace(workspace))
            {
                throw new WindowsPowerShellIsolationException(
                    "Cancelled governed PowerShell workspace cleanup failed.");
            }

            throw;
        }
        catch (WindowsPowerShellIsolationException exception)
        {
            TryDeleteWorkspace(
                workspace);

            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WindowsPowerShellFailureCodes
                    .IsolationUnavailable,
                exception.Message);
        }
        catch (Exception exception)
            when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidOperationException ||
                exception is System.ComponentModel.Win32Exception ||
                exception is System.Security.SecurityException)
        {
            TryDeleteWorkspace(
                workspace);

            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WindowsPowerShellFailureCodes
                    .PolicyDenied,
                Redact(
                    exception.Message,
                    request));
        }
    }

    private ProcessStartInfo BuildStartInfo(
        IWindowsPowerShellRuntimeRequest request,
        string executable,
        string workspace,
        string tempRoot,
        string outputRoot,
        string scriptPath,
        string bootstrapPath,
        string parameterPath,
        string outputContractPath)
    {
        var startInfo =
            new ProcessStartInfo
            {
                FileName =
                    executable,
                WorkingDirectory =
                    workspace,
                UseShellExecute =
                    false,
                CreateNoWindow =
                    true,
                RedirectStandardOutput =
                    true,
                RedirectStandardError =
                    true,
                RedirectStandardInput =
                    false
            };

        startInfo.ArgumentList.Add(
            "-NoLogo");

        startInfo.ArgumentList.Add(
            "-NoProfile");

        startInfo.ArgumentList.Add(
            "-NonInteractive");

        startInfo.ArgumentList.Add(
            "-ExecutionPolicy");

        startInfo.ArgumentList.Add(
            "Bypass");

        startInfo.ArgumentList.Add(
            "-File");

        startInfo.ArgumentList.Add(
            bootstrapPath);

        startInfo.Environment.Clear();

        CopyEnvironment(
            startInfo,
            "SystemRoot");

        CopyEnvironment(
            startInfo,
            "WINDIR");

        CopyEnvironment(
            startInfo,
            "ProgramFiles");

        CopyEnvironment(
            startInfo,
            "ProgramFiles(x86)");

        startInfo.Environment["TEMP"] =
            tempRoot;

        startInfo.Environment["TMP"] =
            tempRoot;

        startInfo.Environment["ARTY_SCRIPT_PATH"] =
            scriptPath;

        startInfo.Environment["ARTY_PARAMETER_FILE"] =
            parameterPath;

        startInfo.Environment["ARTY_OUTPUT_ROOT"] =
            outputRoot;

        startInfo.Environment["ARTY_OUTPUT_CONTRACT_FILE"] =
            outputContractPath;

        startInfo.Environment[
            "ARTY_TARGET_ORGANIZATION_ID"] =
            request.TargetOrganizationId
                .ToString("D");

        startInfo.Environment[
            "ARTY_EXECUTION_ID"] =
            request.ExecutionId
                .ToString("D");

        startInfo.Environment[
            "ARTY_CONNECTION_ID"] =
            request.ConnectionId
                .ToString("D");

        startInfo.Environment[
            "ARTY_CONNECTION_VERSION_ID"] =
            request.ConnectionVersionId
                .ToString("D");

        startInfo.Environment["PSModulePath"] =
            string.Join(
                Path.PathSeparator,
                _options.ApprovedModuleRoots
                    .Where(
                        value =>
                            !string.IsNullOrWhiteSpace(value))
                    .Select(
                        Path.GetFullPath)
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase));

        foreach (
            var variable in
                request.EnvironmentVariables)
        {
            startInfo.Environment[
                variable.Name] =
                variable.Value;
        }

        return startInfo;
    }

    private void CopyEnvironment(
        ProcessStartInfo startInfo,
        string name)
    {
        var value =
            Environment.GetEnvironmentVariable(
                name);

        if (!string.IsNullOrWhiteSpace(value))
        {
            startInfo.Environment[name] =
                value;
        }
    }

    private void EnsureWorkspaceRoot()
    {
        if (
            string.IsNullOrWhiteSpace(
                _options.WorkspaceRoot))
        {
            throw new InvalidOperationException(
                "Governed PowerShell WorkspaceRoot is required.");
        }

        var full =
            Path.GetFullPath(
                _options.WorkspaceRoot);

        Directory.CreateDirectory(
            full);

        RejectReparsePoint(
            full);
    }

    private string WorkspacePath(
        IWindowsPowerShellRuntimeRequest request,
        string snapshotScope)
    {
        return Path.Combine(
            Path.GetFullPath(
                _options.WorkspaceRoot),
            request.TargetOrganizationId
                .ToString("N"),
            request.ExecutionId
                .ToString("N"),
            snapshotScope);
    }

    private string? ResolveExecutable(
        string runtimeEngine)
    {
        return string.Equals(
            runtimeEngine,
            ArtimationScriptRuntimeEngines
                .PowerShell7,
            StringComparison.Ordinal)
            ? _options.PowerShell7ExecutablePath
            : _options.WindowsPowerShell51ExecutablePath;
    }

    private void EnsureModulesAvailable(
        IReadOnlyList<ArtimationScriptModuleRequirement>
            requirements)
    {
        foreach (var requirement in requirements)
        {
            var minimum =
                Version.Parse(
                    requirement.MinimumVersion);

            var found =
                _options.ApprovedModuleRoots
                    .Where(
                        Directory.Exists)
                    .Select(
                        root =>
                            Path.Combine(
                                root,
                                requirement.Name))
                    .Where(
                        Directory.Exists)
                    .SelectMany(
                        path =>
                            Directory.EnumerateDirectories(
                                path))
                    .Select(
                        Path.GetFileName)
                    .Where(
                        value =>
                            Version.TryParse(
                                value,
                                out _))
                    .Select(
                        value =>
                            Version.Parse(
                                value!))
                    .Any(
                        version =>
                            version >= minimum);

            if (!found)
            {
                throw new InvalidOperationException(
                    $"Required PowerShell module '{requirement.Name}' " +
                    $"version {requirement.MinimumVersion} or later is unavailable.");
            }
        }
    }

    private async Task<
        IReadOnlyList<WindowsPowerShellCapturedOutput>>
        CaptureOutputsAsync(
            IWindowsPowerShellRuntimeRequest request,
            string outputRoot,
            CancellationToken cancellationToken)
    {
        var expected =
            request.Outputs
                .ToDictionary(
                    WindowsPowerShellRunnerRules
                        .OutputFileName,
                    StringComparer.OrdinalIgnoreCase);

        foreach (
            var entry in
                Directory.EnumerateFileSystemEntries(
                    outputRoot,
                    "*",
                    SearchOption.TopDirectoryOnly))
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            RejectReparsePoint(
                entry);

            if (Directory.Exists(entry))
            {
                throw new InvalidOperationException(
                    "Governed PowerShell output directories are not allowed.");
            }

            var fileName =
                Path.GetFileName(
                    entry);

            if (!expected.ContainsKey(fileName))
            {
                throw new InvalidOperationException(
                    $"Unexpected governed PowerShell output '{fileName}'.");
            }
        }

        var captured =
            new List<WindowsPowerShellCapturedOutput>();

        long totalBytes = 0;

        foreach (
            var output in
                request.Outputs
                    .OrderBy(
                        value =>
                            value.Key,
                        StringComparer.Ordinal))
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var fileName =
                WindowsPowerShellRunnerRules
                    .OutputFileName(
                        output);

            var path =
                Path.Combine(
                    outputRoot,
                    fileName);

            if (!File.Exists(path))
            {
                throw new InvalidOperationException(
                    $"Declared governed PowerShell output '{output.Key}' was not produced.");
            }

            RejectReparsePoint(
                path);

            var info =
                new FileInfo(path);

            if (
                info.Length >
                    _options.MaximumSingleOutputBytes ||
                info.Length >
                    WindowsPowerShellRunnerRules
                        .MaximumSingleOutputBytes)
            {
                throw new InvalidOperationException(
                    $"Governed PowerShell output '{output.Key}' exceeds the per-output size limit.");
            }

            totalBytes =
                checked(
                    totalBytes +
                    info.Length);

            if (
                totalBytes >
                    _options.MaximumCapturedOutputBytes ||
                totalBytes >
                    WindowsPowerShellRunnerRules
                        .MaximumCapturedOutputBytes)
            {
                throw new InvalidOperationException(
                    "Governed PowerShell outputs exceed the execution size limit.");
            }

            var bytes =
                await File.ReadAllBytesAsync(
                    path,
                    cancellationToken);

            ValidateTypedOutput(
                output,
                bytes);

            captured.Add(
                new WindowsPowerShellCapturedOutput(
                    output.Key,
                    output.Kind,
                    fileName,
                    ContentType(output),
                    bytes,
                    Convert.ToHexString(
                            SHA256.HashData(bytes))
                        .ToLowerInvariant()));
        }

        return captured;
    }

    private static void ValidateTypedOutput(
        ArtimationScriptOutputDefinition output,
        byte[] bytes)
    {
        if (
            string.Equals(
                output.Kind,
                ArtimationScriptOutputKinds.File,
                StringComparison.Ordinal))
        {
            if (bytes.Length == 0)
            {
                throw new InvalidOperationException(
                    $"File output '{output.Key}' is empty.");
            }

            return;
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    bytes);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                $"Typed output '{output.Key}' is not valid JSON.");
        }

        using (document)
        {
            if (
                string.Equals(
                    output.Kind,
                    ArtimationScriptOutputKinds.Metadata,
                    StringComparison.Ordinal) &&
                document.RootElement.ValueKind !=
                    JsonValueKind.Object)
            {
                throw new InvalidOperationException(
                    $"Metadata output '{output.Key}' must be a JSON object.");
            }
        }
    }

    private static string ContentType(
        ArtimationScriptOutputDefinition output)
    {
        if (
            !string.IsNullOrWhiteSpace(
                output.ContentType))
        {
            return output.ContentType!;
        }

        return string.Equals(
            output.Kind,
            ArtimationScriptOutputKinds.File,
            StringComparison.Ordinal)
            ? "application/octet-stream"
            : "application/json";
    }

    private static string ParameterPayload(
        IWindowsPowerShellRuntimeRequest request)
    {
        return JsonSerializer.Serialize(
            new
            {
                parameters =
                    request.Parameters
                        .Select(
                            value =>
                                new
                                {
                                    name =
                                        value.Name,
                                    valueType =
                                        value.ValueType,
                                    valueJson =
                                        value.ValueJson
                                })
                        .ToArray(),
                modules =
                    request.RequiredModules
                        .Select(
                            value =>
                                new
                                {
                                    name =
                                        value.Name,
                                    minimumVersion =
                                        value.MinimumVersion
                                })
                        .ToArray()
            });
    }

    private static string OutputContract(
        IWindowsPowerShellRuntimeRequest request,
        string outputRoot)
    {
        return JsonSerializer.Serialize(
            new
            {
                outputRoot,
                outputs =
                    request.Outputs
                        .Select(
                            value =>
                                new
                                {
                                    key =
                                        value.Key,
                                    kind =
                                        value.Kind,
                                    fileName =
                                        WindowsPowerShellRunnerRules
                                            .OutputFileName(
                                                value),
                                    contentType =
                                        ContentType(
                                            value),
                                    isPrimary =
                                        value.IsPrimary
                                })
                        .ToArray()
            });
    }

    private static string Manifest(
        IReadOnlyList<WindowsPowerShellCapturedOutput>
            outputs)
    {
        return JsonSerializer.Serialize(
            new
            {
                outputs =
                    outputs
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
                        .ToArray()
            });
    }

    private static async Task<BoundedText>
        ReadBoundedAsync(
            StreamReader reader,
            int maximumCharacters)
    {
        var builder =
            new StringBuilder(
                Math.Min(
                    maximumCharacters,
                    16_384));

        var buffer =
            new char[4096];

        var truncated = false;

        while (true)
        {
            var count =
                await reader.ReadAsync(
                    buffer);

            if (count == 0)
            {
                break;
            }

            var remaining =
                maximumCharacters -
                builder.Length;

            if (remaining > 0)
            {
                builder.Append(
                    buffer,
                    0,
                    Math.Min(
                        count,
                        remaining));
            }

            if (count > remaining)
            {
                truncated = true;
            }
        }

        return new(
            builder.ToString(),
            truncated);
    }

    private static string Redact(
        string value,
        IWindowsPowerShellRuntimeRequest request)
    {
        var result =
            value;

        foreach (
            var secret in
                request.EnvironmentVariables
                    .Where(
                        item =>
                            item.Sensitive)
                    .Select(
                        item =>
                            item.Value)
                    .Concat(
                        request.Parameters
                            .Where(
                                item =>
                                    item.Sensitive &&
                                    item.ValueJson is not null)
                            .Select(
                                item =>
                                    SecretParameterValue(
                                        item.ValueJson!)))
                    .Where(
                        item =>
                            !string.IsNullOrEmpty(item) &&
                            item.Length >= 4)
                    .Distinct(
                        StringComparer.Ordinal))
        {
            result =
                result.Replace(
                    secret,
                    "[REDACTED]",
                    StringComparison.Ordinal);
        }

        return result.Length <= 2000
            ? result
            : result[..2000];
    }

    private static string SecretParameterValue(
        string json)
    {
        try
        {
            using var document =
                JsonDocument.Parse(
                    json);

            return document.RootElement
                .ValueKind ==
                JsonValueKind.String
                ? document.RootElement
                    .GetString() ??
                    string.Empty
                : document.RootElement
                    .GetRawText();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static void RejectReparsePoint(
        string path)
    {
        var attributes =
            File.GetAttributes(
                path);

        if (
            attributes.HasFlag(
                FileAttributes.ReparsePoint))
        {
            throw new InvalidOperationException(
                $"Governed PowerShell path '{path}' cannot be a reparse point.");
        }
    }

    private static void TryKill(
        Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(
                    entireProcessTree:
                        true);
            }
        }
        catch
        {
        }
    }

    private static bool TryDeleteWorkspace(
        string workspace)
    {
        if (!Directory.Exists(workspace))
        {
            return true;
        }

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                foreach (
                    var file in
                        Directory.EnumerateFiles(
                            workspace,
                            "*",
                            SearchOption.AllDirectories))
                {
                    try
                    {
                        File.SetAttributes(
                            file,
                            FileAttributes.Normal);
                    }
                    catch
                    {
                    }
                }

                Directory.Delete(
                    workspace,
                    recursive:
                        true);

                return true;
            }
            catch
            {
                Thread.Sleep(
                    100 * (attempt + 1));
            }
        }

        return false;
    }

    private static SandboxResult
        Success(
            IWindowsPowerShellRuntimeRequest request,
            DateTime startedAtUtc,
            DateTime completedAtUtc,
            string manifest,
            IReadOnlyList<WindowsPowerShellCapturedOutput>
                outputs,
            string standardOutput,
            string standardError,
            bool standardOutputTruncated,
            bool standardErrorTruncated,
            string runnerIdentitySid,
            string runnerIdentityName,
            IReadOnlyList<string> resolvedDestinations)
    {
        return new(
            true,
            startedAtUtc,
            completedAtUtc,
            manifest,
            outputs,
            standardOutput,
            standardError,
            standardOutputTruncated,
            standardErrorTruncated,
            null,
            null,
            runnerIdentitySid,
            runnerIdentityName,
            resolvedDestinations);
    }

    private static SandboxResult
        Failure(
            IWindowsPowerShellRuntimeRequest request,
            DateTime startedAtUtc,
            DateTime completedAtUtc,
            string errorCode,
            string errorMessage,
            string standardOutput = "",
            string standardError = "",
            bool standardOutputTruncated = false,
            bool standardErrorTruncated = false)
    {
        return new(
            false,
            startedAtUtc,
            completedAtUtc,
            "{}",
            Array.Empty<
                WindowsPowerShellCapturedOutput>(),
            standardOutput,
            standardError,
            standardOutputTruncated,
            standardErrorTruncated,
            errorCode,
            errorMessage.Length <= 2000
                ? errorMessage
                : errorMessage[..2000]);
    }

    private sealed record SandboxResult(
        bool Succeeded,
        DateTime StartedAtUtc,
        DateTime CompletedAtUtc,
        string OutputManifestJson,
        IReadOnlyList<WindowsPowerShellCapturedOutput> Outputs,
        string StandardOutput,
        string StandardError,
        bool StandardOutputTruncated,
        bool StandardErrorTruncated,
        string? ErrorCode,
        string? ErrorMessage,
        string? RunnerIdentitySid = null,
        string? RunnerIdentityName = null,
        IReadOnlyList<string>? ResolvedDestinations = null);

    private sealed record BoundedText(
        string Content,
        bool Truncated);

    private const string BootstrapScript =
        """
        $ErrorActionPreference = 'Stop'
        $ProgressPreference = 'SilentlyContinue'
        Set-StrictMode -Version Latest

        $payload =
            Get-Content -Raw -LiteralPath $env:ARTY_PARAMETER_FILE |
            ConvertFrom-Json

        foreach ($module in @($payload.modules)) {
            Import-Module `
                -Name $module.name `
                -MinimumVersion $module.minimumVersion `
                -Force `
                -ErrorAction Stop
        }

        $bound = @{}

        foreach ($parameter in @($payload.parameters)) {
            if ($null -eq $parameter.valueJson) {
                continue
            }

            $value =
                $parameter.valueJson |
                ConvertFrom-Json

            switch ($parameter.valueType) {
                'integer' {
                    $value = [long]$value
                }

                'boolean' {
                    $value = [bool]$value
                }

                'guid' {
                    $value = [guid]$value
                }
            }

            $bound[$parameter.name] =
                $value
        }

        & $env:ARTY_SCRIPT_PATH @bound
        """;
}