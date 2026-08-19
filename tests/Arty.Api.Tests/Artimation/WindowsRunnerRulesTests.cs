using Arty.Application.Artimation.Windows;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsRunnerRulesTests
{
    [Fact]
    public void Validate_accepts_bound_system_info_execution()
    {
        WindowsRunnerRules.Validate(
            CreateRequest());
    }

    [Fact]
    public void Validate_rejects_missing_runner_identity()
    {
        var request =
            CreateRequest() with
            {
                RunnerInstanceId =
                    Guid.Empty
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void Validate_rejects_duplicate_step_keys()
    {
        var request =
            CreateRequest() with
            {
                Steps =
                    new[]
                    {
                        new WindowsRunnerStep(
                            "same",
                            WindowsRunnerStepKind.SystemInfo),
                        new WindowsRunnerStep(
                            "same",
                            WindowsRunnerStepKind.SystemInfo)
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void File_step_requires_path()
    {
        var request =
            CreateRequest() with
            {
                AllowedFileRoots =
                    new[]
                    {
                        @"C:\Evidence"
                    },
                Steps =
                    new[]
                    {
                        new WindowsRunnerStep(
                            "file",
                            WindowsRunnerStepKind.FileSha256)
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void Directory_pattern_cannot_contain_path()
    {
        var request =
            CreateRequest() with
            {
                AllowedFileRoots =
                    new[]
                    {
                        @"C:\Evidence"
                    },
                Steps =
                    new[]
                    {
                        new WindowsRunnerStep(
                            "list",
                            WindowsRunnerStepKind.DirectoryListing,
                            Path: @"C:\Evidence",
                            SearchPattern: @"..\*.txt")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void Registry_step_requires_registry_roots()
    {
        var request =
            CreateRequest() with
            {
                Steps =
                    new[]
                    {
                        new WindowsRunnerStep(
                            "registry",
                            WindowsRunnerStepKind.RegistryValue,
                            RegistryPath:
                                @"HKLM\SOFTWARE",
                            RegistryValueName:
                                "Example")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsRunnerRules.Validate(
                        request));
    }

    private static WindowsRunnerExecutionRequest
        CreateRequest()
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
            Array.Empty<string>(),
            Array.Empty<string>(),
            new[]
            {
                new WindowsRunnerStep(
                    "system",
                    WindowsRunnerStepKind.SystemInfo)
            });
    }
}