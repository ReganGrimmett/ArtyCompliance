using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsPowerShellSandboxTests
{
    [Fact]
    public async Task Production_default_fails_closed_before_execution()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            var sandbox =
                new GovernedPowerShellSandbox(
                    Options(root));

            var result =
                await sandbox.ExecuteAsync(
                    Request(
                        """
                        param([string]$Name)
                        [System.IO.File]::WriteAllText(
                            (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                            $Name)
                        """));

            Assert.False(result.Succeeded);

            Assert.Equal(
                WindowsPowerShellFailureCodes
                    .IsolationUnavailable,
                result.ErrorCode);

            Assert.Empty(result.Outputs);
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public async Task Permissive_test_guard_captures_declared_file_output()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            var sandbox =
                TestSandbox(root);

            var result =
                await sandbox.ExecuteAsync(
                    Request(
                        """
                        param([string]$Name)
                        [System.IO.File]::WriteAllText(
                            (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                            ('hello-' + $Name))
                        """));

            Assert.True(
                result.Succeeded,
                result.ErrorMessage);

            var output =
                Assert.Single(
                    result.Outputs);

            Assert.Equal(
                "result",
                output.Key);

            Assert.NotEmpty(
                output.Content);

            Assert.Equal(
                Convert.ToHexString(
                        SHA256.HashData(
                            output.Content))
                    .ToLowerInvariant(),
                output.Sha256Hex);

            Assert.Contains(
                "result.txt",
                result.OutputManifestJson,
                StringComparison.Ordinal);
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public async Task Sensitive_environment_values_are_redacted()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            const string secret =
                "super-secret-value";

            var request =
                Request(
                    """
                    param([string]$Name)
                    Write-Output $env:ARTY_SECRET_TOKEN
                    [System.IO.File]::WriteAllText(
                        (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                        $Name)
                    """) with
                {
                    EnvironmentVariables =
                        new[]
                        {
                            new WindowsPowerShellEnvironmentVariable(
                                "ARTY_SECRET_TOKEN",
                                secret,
                                true)
                        }
                };

            var result =
                await TestSandbox(root)
                    .ExecuteAsync(
                        request);

            Assert.True(result.Succeeded);

            Assert.DoesNotContain(
                secret,
                result.StandardOutput,
                StringComparison.Ordinal);

            Assert.Contains(
                "[REDACTED]",
                result.StandardOutput,
                StringComparison.Ordinal);
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public async Task Unexpected_output_is_rejected()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            var result =
                await TestSandbox(root)
                    .ExecuteAsync(
                        Request(
                            """
                            param([string]$Name)
                            [System.IO.File]::WriteAllText(
                                (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                                $Name)
                            [System.IO.File]::WriteAllText(
                                (Join-Path $env:ARTY_OUTPUT_ROOT 'unexpected.txt'),
                                'unexpected')
                            """));

            Assert.False(result.Succeeded);

            Assert.Equal(
                WindowsPowerShellFailureCodes
                    .OutputInvalid,
                result.ErrorCode);
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public async Task External_cancellation_terminates_execution()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            using var cancellation =
                new CancellationTokenSource(
                    TimeSpan.FromMilliseconds(
                        500));

            var stopwatch =
                Stopwatch.StartNew();

            await Assert.ThrowsAnyAsync<
                OperationCanceledException>(
                    () =>
                        TestSandbox(root)
                            .ExecuteAsync(
                                Request(
                                    """
                                    param([string]$Name)
                                    Start-Sleep -Seconds 30
                                    [System.IO.File]::WriteAllText(
                                        (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                                        $Name)
                                    """),
                                cancellation.Token));

            stopwatch.Stop();

            Assert.True(
                stopwatch.Elapsed <
                    TimeSpan.FromSeconds(10));
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public async Task Networked_request_is_still_guard_controlled()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            var guard =
                new CapturingIsolationGuard();

            var request =
                Request(
                    """
                    param([string]$Name)
                    [System.IO.File]::WriteAllText(
                        (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                        $Name)
                    """) with
                {
                    AllowedHosts =
                        new[]
                        {
                            "graph.microsoft.com"
                        }
                };

            var result =
                await new GovernedPowerShellSandbox(
                        Options(root),
                        guard)
                    .ExecuteAsync(
                        request);

            Assert.True(result.Succeeded);

            Assert.NotNull(
                guard.LastRequest);

            Assert.Contains(
                "graph.microsoft.com",
                guard.LastRequest!
                    .AllowedHosts);
        }
        finally
        {
            Delete(root);
        }
    }

    [Fact]
    public async Task Workspace_is_removed_after_success()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            TemporaryDirectory();

        try
        {
            var request =
                Request(
                    """
                    param([string]$Name)
                    [System.IO.File]::WriteAllText(
                        (Join-Path $env:ARTY_OUTPUT_ROOT 'result.txt'),
                        $Name)
                    """);

            var expectedWorkspace =
                Path.Combine(
                    root,
                    request.TargetOrganizationId
                        .ToString("N"),
                    request.ExecutionId
                        .ToString("N"),
                    request.ScriptVersionId
                        .ToString("N"));

            var result =
                await TestSandbox(root)
                    .ExecuteAsync(
                        request);

            Assert.True(result.Succeeded);

            Assert.False(
                Directory.Exists(
                    expectedWorkspace));
        }
        finally
        {
            Delete(root);
        }
    }

    private static GovernedPowerShellSandbox
        TestSandbox(
            string root)
    {
        return new(
            Options(root),
            new PermissiveIsolationGuard());
    }

    private static WindowsPowerShellSandboxOptions
        Options(
            string root)
    {
        var systemRoot =
            Environment.GetEnvironmentVariable(
                "SystemRoot") ??
            @"C:\Windows";

        return new(
            root,
            new[]
            {
                Path.Combine(
                    systemRoot,
                    "System32",
                    "WindowsPowerShell",
                    "v1.0",
                    "Modules")
            },
            PowerShell7ExecutablePath:
                null,
            WindowsPowerShell51ExecutablePath:
                Path.Combine(
                    systemRoot,
                    "System32",
                    "WindowsPowerShell",
                    "v1.0",
                    "powershell.exe"));
    }

    private static WindowsPowerShellExecutionRequest
        Request(
            string scriptText)
    {
        var script =
            new UTF8Encoding(false)
                .GetBytes(
                    scriptText);

        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Hash('c'),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Hash('a'),
            Convert.ToBase64String(
                script),
            Convert.ToHexString(
                    SHA256.HashData(script))
                .ToLowerInvariant(),
            ArtimationScriptRuntimeEngines
                .WindowsPowerShell51,
            new[]
            {
                new WindowsPowerShellParameterBinding(
                    "Name",
                    ArtimationScriptParameterValueTypes
                        .String,
                    true,
                    "\"Arty\"")
            },
            new[]
            {
                new ArtimationScriptOutputDefinition(
                    "result",
                    ArtimationScriptOutputKinds.File,
                    true,
                    "result.txt",
                    "text/plain")
            },
            Array.Empty<
                ArtimationScriptModuleRequirement>(),
            Array.Empty<string>(),
            Array.Empty<
                WindowsPowerShellEnvironmentVariable>(),
            Array.Empty<string>(),
            30);
    }

    private static string TemporaryDirectory()
    {
        var path =
            Path.Combine(
                Path.GetTempPath(),
                "ArtyPowerShellSandboxTests",
                Guid.NewGuid()
                    .ToString("N"));

        Directory.CreateDirectory(
            path);

        return path;
    }

    private static void Delete(
        string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        try
        {
            Directory.Delete(
                path,
                recursive:
                    true);
        }
        catch
        {
        }
    }

    private static string Hash(
        char value) =>
        new(value, 64);

    private sealed class PermissiveIsolationGuard
        : IWindowsPowerShellIsolationGuard
    {
        public Task<IWindowsPowerShellIsolationLease>
            AcquireAsync(
                WindowsPowerShellExecutionRequest request,
                string executablePath,
                string workspacePath,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult<
                IWindowsPowerShellIsolationLease>(
                    new Lease());
        }

        private sealed class Lease
            : IWindowsPowerShellIsolationLease
        {
            public void Attach(
                Process process)
            {
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class CapturingIsolationGuard
        : IWindowsPowerShellIsolationGuard
    {
        public WindowsPowerShellExecutionRequest?
            LastRequest { get; private set; }

        public Task<IWindowsPowerShellIsolationLease>
            AcquireAsync(
                WindowsPowerShellExecutionRequest request,
                string executablePath,
                string workspacePath,
                CancellationToken cancellationToken = default)
        {
            LastRequest =
                request;

            return Task.FromResult<
                IWindowsPowerShellIsolationLease>(
                    new Lease());
        }

        private sealed class Lease
            : IWindowsPowerShellIsolationLease
        {
            public void Attach(
                Process process)
            {
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }
}