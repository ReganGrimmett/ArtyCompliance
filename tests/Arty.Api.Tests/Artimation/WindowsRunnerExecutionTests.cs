using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Windows;
using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsRunnerExecutionTests
{
    [Fact]
    public async Task System_info_executes_on_windows()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var runner =
            new SafeWindowsRunner();

        var result =
            await runner.ExecuteAsync(
                CreateRequest(
                    Array.Empty<string>(),
                    new[]
                    {
                        new WindowsRunnerStep(
                            "system",
                            WindowsRunnerStepKind.SystemInfo)
                    }));

        Assert.True(result.Succeeded);
        Assert.Single(result.Results);
        Assert.Equal(
            "application/json",
            result.Results[0].ContentType);
    }

    [Fact]
    public async Task File_sha256_matches_expected_hash()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            CreateTemporaryDirectory();

        try
        {
            var path =
                Path.Combine(
                    root,
                    "evidence.txt");

            var bytes =
                Encoding.UTF8.GetBytes(
                    "Arty Windows Runner");

            await File.WriteAllBytesAsync(
                path,
                bytes);

            var expected =
                Convert
                    .ToHexString(
                        SHA256.HashData(bytes))
                    .ToLowerInvariant();

            var runner =
                new SafeWindowsRunner();

            var result =
                await runner.ExecuteAsync(
                    CreateRequest(
                        new[]
                        {
                            root
                        },
                        new[]
                        {
                            new WindowsRunnerStep(
                                "hash",
                                WindowsRunnerStepKind.FileSha256,
                                Path: path)
                        }));

            Assert.True(result.Succeeded);

            using var document =
                JsonDocument.Parse(
                    result.Results[0].Content);

            Assert.Equal(
                expected,
                document
                    .RootElement
                    .GetProperty("sha256")
                    .GetString());
        }
        finally
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

    [Fact]
    public async Task Utf8_text_file_is_collected()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var root =
            CreateTemporaryDirectory();

        try
        {
            var path =
                Path.Combine(
                    root,
                    "configuration.txt");

            await File.WriteAllTextAsync(
                path,
                "secure configuration",
                new UTF8Encoding(false));

            var runner =
                new SafeWindowsRunner();

            var result =
                await runner.ExecuteAsync(
                    CreateRequest(
                        new[]
                        {
                            root
                        },
                        new[]
                        {
                            new WindowsRunnerStep(
                                "text",
                                WindowsRunnerStepKind.ReadTextFile,
                                Path: path)
                        }));

            Assert.True(result.Succeeded);

            Assert.Equal(
                "secure configuration",
                result.Results[0].Content);
        }
        finally
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

    [Fact]
    public async Task File_outside_allowed_root_fails_closed()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var parent =
            CreateTemporaryDirectory();

        var allowed =
            Path.Combine(
                parent,
                "allowed");

        var denied =
            Path.Combine(
                parent,
                "denied");

        Directory.CreateDirectory(allowed);
        Directory.CreateDirectory(denied);

        try
        {
            var path =
                Path.Combine(
                    denied,
                    "secret.txt");

            await File.WriteAllTextAsync(
                path,
                "not authorized");

            var runner =
                new SafeWindowsRunner();

            var result =
                await runner.ExecuteAsync(
                    CreateRequest(
                        new[]
                        {
                            allowed
                        },
                        new[]
                        {
                            new WindowsRunnerStep(
                                "denied",
                                WindowsRunnerStepKind.FileSha256,
                                Path: path)
                        }));

            Assert.False(result.Succeeded);

            Assert.Equal(
                WindowsRunnerFailureCodes
                    .PolicyDenied,
                result.ErrorCode);
        }
        finally
        {
            Directory.Delete(
                parent,
                recursive: true);
        }
    }

    private static WindowsRunnerExecutionRequest CreateRequest(
        IReadOnlyList<string> allowedFileRoots,
        IReadOnlyList<WindowsRunnerStep> steps)
    {
        return new WindowsRunnerExecutionRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            allowedFileRoots,
            Array.Empty<string>(),
            steps);
    }

    private static string CreateTemporaryDirectory()
    {
        var path =
            Path.Combine(
                Path.GetTempPath(),
                "arty-windows-runner-" +
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(path);

        return path;
    }
}