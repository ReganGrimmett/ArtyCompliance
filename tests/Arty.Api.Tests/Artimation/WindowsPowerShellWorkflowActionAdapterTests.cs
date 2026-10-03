using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed class WindowsPowerShellWorkflowActionAdapterTests
{
    [Fact]
    public async Task Server_bound_action_executes_exact_script_and_connection()
    {
        var native =
            Request();

        var runner =
            new FakeRunner(
                SuccessResult(
                    native));

        var adapter =
            new WindowsWorkflowActionAdapter(
                runner);

        var machine =
            Guid.NewGuid();

        var result =
            await adapter.ExecuteAsync(
                native,
                machine);

        Assert.True(
            result.Succeeded);

        Assert.NotNull(
            runner.LastPowerShell);

        Assert.Equal(
            native.PowerShell!.ScriptVersionId,
            runner.LastPowerShell!
                .ScriptVersionId);

        Assert.Equal(
            native.PowerShell.ConnectionVersionId,
            runner.LastPowerShell
                .ConnectionVersionId);

        Assert.Equal(
            machine,
            runner.LastPowerShell
                .TargetMachineId);

        Assert.DoesNotContain(
            "artifact-bytes-secret",
            result.OutputsJson,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_server_binding_fails_closed()
    {
        var runner =
            new FakeRunner(
                null);

        var adapter =
            new WindowsWorkflowActionAdapter(
                runner);

        var result =
            await adapter.ExecuteAsync(
                Request() with
                {
                    PowerShell =
                        null
                },
                Guid.NewGuid());

        Assert.False(
            result.Succeeded);

        Assert.Null(
            runner.LastPowerShell);
    }

    [Fact]
    public async Task Runner_identity_mismatch_is_rejected()
    {
        var native =
            Request();

        var mismatched =
            SuccessResult(
                native) with
            {
                ConnectionVersionId =
                    Guid.NewGuid()
            };

        var adapter =
            new WindowsWorkflowActionAdapter(
                new FakeRunner(
                    mismatched));

        var result =
            await adapter.ExecuteAsync(
                native,
                Guid.NewGuid());

        Assert.False(
            result.Succeeded);

        Assert.Equal(
            ArtimationNativeActionFailureCodes
                .SessionMismatch,
            result.FailureCode);
    }

    [Theory]
    [InlineData("assessment")]
    [InlineData("content")]
    [InlineData("file")]
    [InlineData("manifest")]
    public async Task Untrusted_published_result_cannot_complete_native_action(string corruption)
    {
        var native = Request();
        var valid = SuccessResult(native);
        var bad = corruption switch
        {
            "assessment" => valid with { AssessmentId = Guid.NewGuid() },
            "content" => valid with { Outputs = [valid.Outputs[0] with { Content = [1, 2, 3] }] },
            "file" => valid with { Outputs = [valid.Outputs[0] with { FileName = "different.csv" }] },
            "manifest" => valid with { OutputManifestJson = """{"outputs":[],"unexpected":"untrusted-marker"}""" },
            _ => throw new InvalidOperationException()
        };
        var result = await new WindowsWorkflowActionAdapter(new FakeRunner(bad))
            .ExecuteAsync(native, Guid.NewGuid());
        Assert.False(result.Succeeded);
        Assert.DoesNotContain("untrusted-marker", result.FailureMessage);
        Assert.Equal("{}", result.OutputsJson);
    }
    private static ArtimationNativeActionRequest
        Request()
    {
        var connection =
            Guid.NewGuid();

        var connectionVersion =
            Guid.NewGuid();

        var scriptDefinition =
            Guid.NewGuid();

        var scriptVersion =
            Guid.NewGuid();

        var binding =
            new WindowsPowerShellExecutionBinding(
                connection,
                connectionVersion,
                Hash('c'),
                Guid.NewGuid(),
                scriptDefinition,
                scriptVersion,
                Hash('a'),
                Convert.ToBase64String(
                    Encoding.UTF8.GetBytes(
                        "param([string]$Name)`n")),
                Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("param([string]$Name)`n"))).ToLowerInvariant(),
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
                        "users",
                        ArtimationScriptOutputKinds.File,
                        true,
                        "Entra_Users.csv",
                        "text/csv")
                },
                Array.Empty<
                    ArtimationScriptModuleRequirement>(),
                Array.Empty<string>(),
                Array.Empty<
                    WindowsPowerShellEnvironmentVariable>());

        return new(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "script.powershell",
            1,
            "{}",
            120,
            DateTime.UtcNow.AddMinutes(2),
            new[]
            {
                "graph.microsoft.com"
            },
            Array.Empty<string>(),
            Array.Empty<string>(),
            binding);
    }

    private static WindowsPowerShellExecutionResult
        SuccessResult(
            ArtimationNativeActionRequest request)
    {
        var binding =
            request.PowerShell!;

        var bytes =
            Encoding.UTF8.GetBytes(
                "artifact-bytes-secret");

        var output =
            new WindowsPowerShellCapturedOutput(
                "users",
                ArtimationScriptOutputKinds.File,
                "Entra_Users.csv",
                "text/csv",
                bytes,
                Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant());

        var manifest =
            JsonSerializer.Serialize(
                new
                {
                    outputs =
                        new[]
                        {
                            new
                            {
                                key =
                                    output.Key,
                                kind =
                                    output.Kind,
                                fileName =
                                    output.FileName,
                                contentType =
                                    output.ContentType,
                                bytes =
                                    output.Content.LongLength,
                                sha256 =
                                    output.Sha256Hex
                            }
                        }
                });

        return new(
            request.ExecutionId,
            request.ActorOrganizationId,
            request.TargetOrganizationId,
            request.AssessmentId,
            request.ArtimationDefinitionId,
            request.ArtimationVersionId,
            request.RunnerInstanceId,
            Guid.Empty,
            binding.ConnectionId,
            binding.ConnectionVersionId,
            binding.ConnectionFingerprint,
            binding.ScriptDefinitionId,
            binding.ScriptVersionId,
            binding.ScriptPublicationFingerprint,
            binding.ScriptContentSha256,
            binding.RuntimeEngine,
            true,
            DateTime.UtcNow,
            DateTime.UtcNow,
            manifest,
            new[]
            {
                output
            },
            "",
            "",
            false,
            false,
            null,
            null,
            "S-1-5-80-1234",
            "NT SERVICE\\ArtyArtimationRunner",
            new[]
            {
                "graph.microsoft.com=20.190.128.1"
            });
    }

    private static string Hash(
        char value) =>
        new(value, 64);

    private sealed class FakeRunner
        : IWindowsRunner
    {
        private readonly WindowsPowerShellExecutionResult?
            _result;

        public FakeRunner(
            WindowsPowerShellExecutionResult? result)
        {
            _result =
                result;
        }

        public WindowsPowerShellExecutionRequest?
            LastPowerShell
        {
            get;
            private set;
        }

        public Task<WindowsRunnerExecutionResult>
            ExecuteAsync(
                WindowsRunnerExecutionRequest request,
                CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<WindowsPowerShellExecutionResult>
            ExecutePowerShellAsync(
                WindowsPowerShellExecutionRequest request,
                CancellationToken cancellationToken = default)
        {
            LastPowerShell =
                request;

            var result =
                _result ??
                throw new InvalidOperationException(
                    "No fake PowerShell result was configured.");

            return Task.FromResult(
                result with
                {
                    TargetMachineId =
                        request.TargetMachineId
                });
        }
    }
}