using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Windows;

namespace Arty.Artimation.WindowsRunner;

public sealed class SafeWindowsRunner
    : IWindowsRunner
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web);

    private static readonly UTF8Encoding
        StrictUtf8 =
            new(
                encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true);

    private readonly WindowsRunnerPathPolicy
        _pathPolicy;

    private readonly WindowsRunnerRegistryPolicy
        _registryPolicy;

    private readonly GovernedPowerShellSandbox
        _powerShellSandbox;

    public SafeWindowsRunner(
        WindowsRunnerPathPolicy? pathPolicy = null,
        WindowsRunnerRegistryPolicy? registryPolicy = null,
        GovernedPowerShellSandbox? powerShellSandbox = null)
    {
        _pathPolicy =
            pathPolicy ??
            new WindowsRunnerPathPolicy();

        _registryPolicy =
            registryPolicy ??
            new WindowsRunnerRegistryPolicy();

        _powerShellSandbox =
            powerShellSandbox ??
            new GovernedPowerShellSandbox();
    }

    public Task<WindowsPowerShellExecutionResult>
        ExecutePowerShellAsync(
            WindowsPowerShellExecutionRequest request,
            CancellationToken cancellationToken = default) =>
        _powerShellSandbox.ExecuteAsync(
            request,
            cancellationToken);

    public Task<WindowsPowerShellTestExecutionResult> ExecutePowerShellTestAsync(
        WindowsPowerShellTestExecutionRequest request,
        CancellationToken cancellationToken = default) =>
        _powerShellSandbox.ExecuteTestAsync(request, cancellationToken);

    public async Task<WindowsRunnerExecutionResult>
        ExecuteAsync(
            WindowsRunnerExecutionRequest request,
            CancellationToken cancellationToken = default)
    {
        WindowsRunnerRules.Validate(request);

        var startedAtUtc =
            DateTime.UtcNow;

        if (!OperatingSystem.IsWindows())
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                Array.Empty<WindowsRunnerStepResult>(),
                WindowsRunnerFailureCodes
                    .UnsupportedPlatform,
                "The Artimation Windows Runner can only " +
                "execute on Windows.");
        }

        var fileRoots =
            _pathPolicy.NormalizeAllowedRoots(
                request.AllowedFileRoots);

        var registryRoots =
            _registryPolicy.NormalizeAllowedRoots(
                request.AllowedRegistryRoots);

        var results =
            new List<WindowsRunnerStepResult>();

        using var timeoutSource =
            CancellationTokenSource
                .CreateLinkedTokenSource(
                    cancellationToken);

        timeoutSource.CancelAfter(
            TimeSpan.FromSeconds(
                request.TimeoutSeconds));

        var executionToken =
            timeoutSource.Token;

        string? currentStepKey = null;

        try
        {
            foreach (var step in request.Steps)
            {
                executionToken
                    .ThrowIfCancellationRequested();

                currentStepKey =
                    step.Key;

                var result =
                    await ExecuteStepAsync(
                        step,
                        fileRoots,
                        registryRoots,
                        executionToken);

                results.Add(result);
            }

            return Success(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                results);
        }
        catch (OperationCanceledException)
            when (
                !cancellationToken
                    .IsCancellationRequested)
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                results,
                WindowsRunnerFailureCodes.Timeout,
                "The Windows Runner execution exceeded " +
                "its configured timeout.");
        }
        catch (WindowsRunnerPolicyException exception)
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                results,
                WindowsRunnerFailureCodes.PolicyDenied,
                FormatStepError(
                    currentStepKey,
                    exception.Message));
        }
        catch (Exception exception)
            when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is FileNotFoundException ||
                exception is DirectoryNotFoundException ||
                exception is InvalidOperationException ||
                exception is ArgumentException ||
                exception is DecoderFallbackException ||
                exception is System.Security.SecurityException)
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                results,
                WindowsRunnerFailureCodes.StepFailed,
                FormatStepError(
                    currentStepKey,
                    exception.Message));
        }
    }

    private async Task<WindowsRunnerStepResult>
        ExecuteStepAsync(
            WindowsRunnerStep step,
            IReadOnlyList<string> fileRoots,
            IReadOnlyList<string> registryRoots,
            CancellationToken cancellationToken)
    {
        switch (step.Kind)
        {
            case WindowsRunnerStepKind.SystemInfo:
                return CreateJsonResult(
                    step,
                    new
                    {
                        MachineName =
                            Environment.MachineName,
                        OperatingSystem =
                            RuntimeInformation
                                .OSDescription,
                        OsArchitecture =
                            RuntimeInformation
                                .OSArchitecture
                                .ToString(),
                        ProcessArchitecture =
                            RuntimeInformation
                                .ProcessArchitecture
                                .ToString(),
                        Framework =
                            RuntimeInformation
                                .FrameworkDescription,
                        Is64BitOperatingSystem =
                            Environment
                                .Is64BitOperatingSystem,
                        ProcessorCount =
                            Environment
                                .ProcessorCount
                    });

            case WindowsRunnerStepKind.FileMetadata:
                return FileMetadata(
                    step,
                    fileRoots);

            case WindowsRunnerStepKind.FileSha256:
                return await FileSha256Async(
                    step,
                    fileRoots,
                    cancellationToken);

            case WindowsRunnerStepKind.ReadTextFile:
                return await ReadTextFileAsync(
                    step,
                    fileRoots,
                    cancellationToken);

            case WindowsRunnerStepKind.DirectoryListing:
                return DirectoryListing(
                    step,
                    fileRoots);

            case WindowsRunnerStepKind.RegistryValue:
                return RegistryValue(
                    step,
                    registryRoots);

            case WindowsRunnerStepKind.ProcessSnapshot:
                return ProcessSnapshot(step);

            default:
                throw new InvalidOperationException(
                    $"Windows Runner step kind " +
                    $"'{step.Kind}' is not supported.");
        }
    }

    private WindowsRunnerStepResult FileMetadata(
        WindowsRunnerStep step,
        IReadOnlyList<string> allowedRoots)
    {
        var path =
            _pathPolicy.ResolveAuthorizedPath(
                step.Path!,
                allowedRoots);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"File '{path}' was not found.");
        }

        var file =
            new FileInfo(path);

        return CreateJsonResult(
            step,
            new
            {
                file.FullName,
                file.Name,
                file.Length,
                file.CreationTimeUtc,
                file.LastWriteTimeUtc,
                Attributes =
                    file.Attributes.ToString()
            });
    }

    private async Task<WindowsRunnerStepResult>
        FileSha256Async(
            WindowsRunnerStep step,
            IReadOnlyList<string> allowedRoots,
            CancellationToken cancellationToken)
    {
        var path =
            _pathPolicy.ResolveAuthorizedPath(
                step.Path!,
                allowedRoots);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"File '{path}' was not found.");
        }

        var file =
            new FileInfo(path);

        await using var stream =
            new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite |
                FileShare.Delete,
                bufferSize: 131072,
                FileOptions.Asynchronous |
                FileOptions.SequentialScan);

        using var sha256 =
            SHA256.Create();

        var hash =
            await sha256.ComputeHashAsync(
                stream,
                cancellationToken);

        return CreateJsonResult(
            step,
            new
            {
                file.FullName,
                file.Name,
                file.Length,
                Sha256 =
                    Convert
                        .ToHexString(hash)
                        .ToLowerInvariant()
            });
    }

    private async Task<WindowsRunnerStepResult>
        ReadTextFileAsync(
            WindowsRunnerStep step,
            IReadOnlyList<string> allowedRoots,
            CancellationToken cancellationToken)
    {
        var path =
            _pathPolicy.ResolveAuthorizedPath(
                step.Path!,
                allowedRoots);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"File '{path}' was not found.");
        }

        var maximumBytes =
            step.MaxBytes ??
            WindowsRunnerRules
                .DefaultTextMaximumBytes;

        var file =
            new FileInfo(path);

        if (file.Length > maximumBytes)
        {
            throw new InvalidOperationException(
                $"File '{path}' exceeds the configured " +
                $"maximum of {maximumBytes} bytes.");
        }

        var bytes =
            await File.ReadAllBytesAsync(
                path,
                cancellationToken);

        if (bytes.Length > maximumBytes)
        {
            throw new InvalidOperationException(
                $"File '{path}' exceeds the configured " +
                $"maximum of {maximumBytes} bytes.");
        }

        var content =
            StrictUtf8.GetString(bytes);

        return new WindowsRunnerStepResult(
            step.Key,
            step.Kind,
            "text/plain; charset=utf-8",
            content,
            Hash(bytes));
    }

    private WindowsRunnerStepResult DirectoryListing(
        WindowsRunnerStep step,
        IReadOnlyList<string> allowedRoots)
    {
        var path =
            _pathPolicy.ResolveAuthorizedPath(
                step.Path!,
                allowedRoots);

        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException(
                $"Directory '{path}' was not found.");
        }

        var pattern =
            step.SearchPattern ??
            "*";

        var maximumItems =
            step.MaxItems ??
            WindowsRunnerRules
                .DefaultMaximumItems;

        var items =
            new List<object>();

        var skippedReparsePoints = 0;
        var discovered = 0;

        foreach (
            var entry in Directory
                .EnumerateFileSystemEntries(
                    path,
                    pattern,
                    SearchOption.TopDirectoryOnly))
        {
            var attributes =
                File.GetAttributes(entry);

            if (
                attributes.HasFlag(
                    FileAttributes.ReparsePoint))
            {
                skippedReparsePoints++;
                continue;
            }

            discovered++;

            if (items.Count >= maximumItems)
            {
                continue;
            }

            var isDirectory =
                attributes.HasFlag(
                    FileAttributes.Directory);

            long? length = null;

            if (!isDirectory)
            {
                length =
                    new FileInfo(entry)
                        .Length;
            }

            items.Add(
                new
                {
                    Name =
                        Path.GetFileName(entry),
                    FullPath =
                        Path.GetFullPath(entry),
                    IsDirectory =
                        isDirectory,
                    Length =
                        length,
                    LastWriteTimeUtc =
                        File.GetLastWriteTimeUtc(
                            entry),
                    Attributes =
                        attributes.ToString()
                });
        }

        return CreateJsonResult(
            step,
            new
            {
                Directory = path,
                SearchPattern = pattern,
                Items = items,
                Truncated =
                    discovered > maximumItems,
                SkippedReparsePoints =
                    skippedReparsePoints
            });
    }

    private WindowsRunnerStepResult RegistryValue(
        WindowsRunnerStep step,
        IReadOnlyList<string> allowedRoots)
    {
        var path =
            _registryPolicy.ResolveAuthorizedPath(
                step.RegistryPath!,
                allowedRoots);

        var value =
            _registryPolicy.ReadValue(
                path,
                step.RegistryValueName!);

        return CreateJsonResult(
            step,
            value);
    }

    private static WindowsRunnerStepResult ProcessSnapshot(
        WindowsRunnerStep step)
    {
        var maximumItems =
            step.MaxItems ??
            WindowsRunnerRules
                .DefaultMaximumItems;

        var snapshots =
            new List<object>();

        var matchingCount = 0;

        var processes =
            Process.GetProcesses();

        try
        {
            foreach (
                var process in processes
                    .OrderBy(
                        value =>
                            SafeProcessName(value),
                        StringComparer
                            .OrdinalIgnoreCase)
                    .ThenBy(
                        value => value.Id))
            {
                var processName =
                    SafeProcessName(process);

                if (
                    step.ProcessName is not null &&
                    !string.Equals(
                        processName,
                        step.ProcessName,
                        StringComparison
                            .OrdinalIgnoreCase))
                {
                    continue;
                }

                matchingCount++;

                if (
                    snapshots.Count >=
                    maximumItems)
                {
                    continue;
                }

                snapshots.Add(
                    new
                    {
                        process.Id,
                        ProcessName =
                            processName
                    });
            }
        }
        finally
        {
            foreach (var process in processes)
            {
                process.Dispose();
            }
        }

        return CreateJsonResult(
            step,
            new
            {
                Filter =
                    step.ProcessName,
                Processes =
                    snapshots,
                Truncated =
                    matchingCount >
                    maximumItems
            });
    }

    private static string SafeProcessName(
        Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch
        {
            return "<unavailable>";
        }
    }

    private static WindowsRunnerStepResult CreateJsonResult(
        WindowsRunnerStep step,
        object value)
    {
        var content =
            JsonSerializer.Serialize(
                value,
                JsonOptions);

        var bytes =
            Encoding.UTF8.GetBytes(
                content);

        return new WindowsRunnerStepResult(
            step.Key,
            step.Kind,
            "application/json",
            content,
            Hash(bytes));
    }

    private static string Hash(
        byte[] bytes)
    {
        return Convert
            .ToHexString(
                SHA256.HashData(bytes))
            .ToLowerInvariant();
    }

    private static WindowsRunnerExecutionResult Success(
        WindowsRunnerExecutionRequest request,
        DateTime startedAtUtc,
        DateTime completedAtUtc,
        IReadOnlyList<WindowsRunnerStepResult> results)
    {
        return new WindowsRunnerExecutionResult(
            request.ExecutionId,
            request.ActorOrganizationId,
            request.TargetOrganizationId,
            request.AssessmentId,
            request.ArtimationDefinitionId,
            request.ArtimationVersionId,
            request.RunnerInstanceId,
            request.TargetMachineId,
            true,
            startedAtUtc,
            completedAtUtc,
            results,
            null,
            null);
    }

    private static WindowsRunnerExecutionResult Failure(
        WindowsRunnerExecutionRequest request,
        DateTime startedAtUtc,
        DateTime completedAtUtc,
        IReadOnlyList<WindowsRunnerStepResult> results,
        string errorCode,
        string errorMessage)
    {
        return new WindowsRunnerExecutionResult(
            request.ExecutionId,
            request.ActorOrganizationId,
            request.TargetOrganizationId,
            request.AssessmentId,
            request.ArtimationDefinitionId,
            request.ArtimationVersionId,
            request.RunnerInstanceId,
            request.TargetMachineId,
            false,
            startedAtUtc,
            completedAtUtc,
            results,
            errorCode,
            LimitErrorMessage(
                errorMessage));
    }

    private static string FormatStepError(
        string? stepKey,
        string message)
    {
        if (string.IsNullOrWhiteSpace(stepKey))
        {
            return message;
        }

        return $"Step '{stepKey}' failed: {message}";
    }

    private static string LimitErrorMessage(
        string value)
    {
        const int maximumLength = 2000;

        return value.Length <= maximumLength
            ? value
            : value[..maximumLength];
    }
}