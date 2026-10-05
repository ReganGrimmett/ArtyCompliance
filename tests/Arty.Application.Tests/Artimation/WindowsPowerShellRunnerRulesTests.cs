using System.Security.Cryptography;
using System.Text;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;

namespace Arty.Application.Tests.Artimation;

public sealed class WindowsPowerShellRunnerRulesTests
{
    [Fact]
    public void Valid_request_is_accepted()
    {
        var request =
            Request();

        var bytes =
            WindowsPowerShellRunnerRules
                .Validate(
                    request);

        Assert.NotEmpty(bytes);
    }

    [Fact]
    public void Script_hash_mismatch_is_rejected()
    {
        var request =
            Request() with
            {
                ScriptContentSha256 =
                    new string('0', 64)
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Missing_required_parameter_is_rejected()
    {
        var request =
            Request() with
            {
                Parameters =
                    new[]
                    {
                        new WindowsPowerShellParameterBinding(
                            "TenantId",
                            ArtimationScriptParameterValueTypes
                                .Guid,
                            true,
                            null)
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Parameter_type_mismatch_is_rejected()
    {
        var request =
            Request() with
            {
                Parameters =
                    new[]
                    {
                        new WindowsPowerShellParameterBinding(
                            "Count",
                            ArtimationScriptParameterValueTypes
                                .Integer,
                            true,
                            "\"not-an-integer\"")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Unsafe_output_file_name_is_rejected()
    {
        var request =
            Request() with
            {
                Outputs =
                    new[]
                    {
                        new ArtimationScriptOutputDefinition(
                            "users",
                            ArtimationScriptOutputKinds.File,
                            true,
                            @"..\users.csv",
                            "text/csv")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Duplicate_output_file_names_are_rejected()
    {
        var request =
            Request() with
            {
                Outputs =
                    new[]
                    {
                        new ArtimationScriptOutputDefinition(
                            "one",
                            ArtimationScriptOutputKinds.File,
                            true,
                            "same.csv",
                            "text/csv"),
                        new ArtimationScriptOutputDefinition(
                            "two",
                            ArtimationScriptOutputKinds.File,
                            false,
                            "same.csv",
                            "text/csv")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Secret_environment_name_is_reserved_and_validated()
    {
        var request =
            Request() with
            {
                EnvironmentVariables =
                    new[]
                    {
                        new WindowsPowerShellEnvironmentVariable(
                            "PATH",
                            "bad")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Invalid_module_version_is_rejected()
    {
        var request =
            Request() with
            {
                RequiredModules =
                    new[]
                    {
                        new ArtimationScriptModuleRequirement(
                            "Microsoft.Graph",
                            "latest")
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Host_with_scheme_is_rejected()
    {
        var request =
            Request() with
            {
                AllowedHosts =
                    new[]
                    {
                        "https://graph.microsoft.com"
                    }
            };

        Assert.Throws<
            WindowsRunnerValidationException>(
                () =>
                    WindowsPowerShellRunnerRules
                        .Validate(
                            request));
    }

    [Fact]
    public void Json_and_metadata_outputs_receive_deterministic_names()
    {
        Assert.Equal(
            "inventory.json",
            WindowsPowerShellRunnerRules
                .OutputFileName(
                    new ArtimationScriptOutputDefinition(
                        "inventory",
                        ArtimationScriptOutputKinds.Json,
                        true,
                        null,
                        "application/json")));

        Assert.Equal(
            "run_metadata.metadata.json",
            WindowsPowerShellRunnerRules
                .OutputFileName(
                    new ArtimationScriptOutputDefinition(
                        "run:metadata",
                        ArtimationScriptOutputKinds.Metadata,
                        false,
                        null,
                        "application/json")));
    }

    [Fact]
    public void Published_script_can_execute_in_a_distinct_Recipe_authoring_test_without_a_fake_Recipe_version()
    {
        var request=Request();request=request with{ActorOrganizationId=request.TargetOrganizationId,AssessmentId=null,ArtimationVersionId=Guid.Empty};
        var test=new Arty.Application.Artimation.Workflow.ArtimationRecipeAuthoringTestBinding(Guid.NewGuid(),Guid.NewGuid(),request.ArtimationDefinitionId,
            request.ExecutionId,Guid.NewGuid(),request.RunnerInstanceId,request.TargetOrganizationId,Guid.NewGuid(),Hash('a'),Hash('b'),
            request.ConnectionId,request.ConnectionVersionId,request.ConnectionFingerprint,DateTime.UtcNow.AddMinutes(15));
        request=request with{AuthoringTest=test};Assert.NotEmpty(WindowsPowerShellRunnerRules.Validate(request));
        Assert.Throws<WindowsRunnerValidationException>(()=>WindowsPowerShellRunnerRules.Validate(request with{ArtimationVersionId=Guid.NewGuid()}));
        Assert.Throws<WindowsRunnerValidationException>(()=>WindowsPowerShellRunnerRules.Validate(request with{ScriptVersionId=Guid.Empty}));
        Assert.Throws<WindowsRunnerValidationException>(()=>WindowsPowerShellRunnerRules.Validate(request with{ConnectionVersionId=Guid.NewGuid()}));
    }
    private static WindowsPowerShellExecutionRequest
        Request()
    {
        var script =
            Encoding.UTF8.GetBytes(
                "param([string]$Name)`n");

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

    private static string Hash(
        char value) =>
        new(value, 64);
}