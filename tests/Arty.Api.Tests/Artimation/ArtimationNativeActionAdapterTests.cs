using System.Text.Json;
using Arty.Application.Artimation.Windows;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WindowsRunner;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationNativeActionAdapterTests
{
    [Fact]
    public async Task File_metadata_maps_to_existing_windows_primitive()
    {
        var fake = new FakeRunner(Result(
            WindowsRunnerStepKind.FileMetadata,
            """{"Name":"a.txt"}"""));
        var result = await new WindowsWorkflowActionAdapter(fake)
            .ExecuteAsync(Request("windows.file-metadata", """{"path":"C:\\Data\\a.txt"}"""),
                Guid.NewGuid());
        Assert.True(result.Succeeded);
        Assert.Equal(WindowsRunnerStepKind.FileMetadata, Assert.Single(fake.Last!.Steps).Kind);
        Assert.Equal(@"C:\Data\a.txt", fake.Last.Steps[0].Path);
    }

    [Fact]
    public async Task Sha256_is_normalized_to_declared_value_output()
    {
        var fake = new FakeRunner(Result(
            WindowsRunnerStepKind.FileSha256,
            """{"Sha256":"abc"}"""));
        var result = await new WindowsWorkflowActionAdapter(fake)
            .ExecuteAsync(Request("windows.file-sha256", """{"path":"C:\\Data\\a.txt"}"""),
                Guid.NewGuid());
        Assert.Equal("""{"value":"abc"}""", result.OutputsJson);
    }

    [Fact]
    public async Task Text_file_is_normalized_to_declared_value_output()
    {
        var fake = new FakeRunner(new WindowsRunnerExecutionResult(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), true, DateTime.UtcNow, DateTime.UtcNow,
            new[] { new WindowsRunnerStepResult("x", WindowsRunnerStepKind.ReadTextFile,
                "text/plain", "hello", "abc") }, null, null));
        var result = await new WindowsWorkflowActionAdapter(fake)
            .ExecuteAsync(Request("windows.read-text-file",
                """{"path":"C:\\Data\\a.txt","maxBytes":100}"""), Guid.NewGuid());
        Assert.Equal("""{"value":"hello"}""", result.OutputsJson);
    }

    [Fact]
    public async Task Target_machine_identity_is_passed_to_hardened_runner()
    {
        var fake = new FakeRunner(Result(
            WindowsRunnerStepKind.SystemInfo,
            """{"MachineName":"test"}"""));
        var machine = Guid.NewGuid();
        _ = await new WindowsWorkflowActionAdapter(fake)
            .ExecuteAsync(Request("windows.system-info", "{}"), machine);
        Assert.Equal(machine, fake.Last!.TargetMachineId);
    }

    [Fact]
    public async Task Expired_native_request_never_calls_runner()
    {
        var fake = new FakeRunner(Result(
            WindowsRunnerStepKind.SystemInfo,
            """{"MachineName":"test"}"""));
        var request = Request("windows.system-info", "{}") with
        {
            NotAfterUtc = DateTime.UtcNow.AddSeconds(-1)
        };
        var result = await new WindowsWorkflowActionAdapter(fake)
            .ExecuteAsync(request, Guid.NewGuid());
        Assert.False(result.Succeeded);
        Assert.Null(fake.Last);
        Assert.Equal(ArtimationNativeActionFailureCodes.DeadlineExceeded, result.FailureCode);
    }

    [Fact]
    public async Task Native_runner_failure_is_preserved_as_sanitizable_outcome()
    {
        var fake = new FakeRunner(new WindowsRunnerExecutionResult(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), false, DateTime.UtcNow, DateTime.UtcNow,
            Array.Empty<WindowsRunnerStepResult>(), "windows.failed", "synthetic"));
        var result = await new WindowsWorkflowActionAdapter(fake)
            .ExecuteAsync(Request("windows.system-info", "{}"), Guid.NewGuid());
        Assert.False(result.Succeeded);
        Assert.Equal("windows.failed", result.FailureCode);
        Assert.Equal("{}", result.OutputsJson);
    }

    [Fact]
    public async Task Windows_authoring_purpose_reaches_hardened_runner_without_a_fabricated_publication()
    {
        var fake=new FakeRunner(Result(WindowsRunnerStepKind.SystemInfo,"{}"));
        var request=ArtimationNativePurposeTests.Authoring(Request("windows.system-info","{}"));
        var result=await new WindowsWorkflowActionAdapter(fake).ExecuteAsync(request,Guid.NewGuid());
        Assert.True(result.Succeeded);Assert.Equal(Guid.Empty,fake.Last!.ArtimationVersionId);Assert.Equal(request.AuthoringTest,fake.Last.AuthoringTest);
        WindowsRunnerRules.Validate(fake.Last);
        fake=new FakeRunner(Result(WindowsRunnerStepKind.SystemInfo,"{}"));
        result=await new WindowsWorkflowActionAdapter(fake).ExecuteAsync(request with{ActorOrganizationId=Guid.NewGuid()},Guid.NewGuid());
        Assert.False(result.Succeeded);Assert.Null(fake.Last);
    }
    private static ArtimationNativeActionRequest Request(string action, string inputs) =>
        new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
            action, 1, inputs, 30, DateTime.UtcNow.AddMinutes(1),
            Array.Empty<string>(), new[] { @"C:\Data" }, Array.Empty<string>());

    private static WindowsRunnerExecutionResult Result(
        WindowsRunnerStepKind kind,
        string content) =>
        new(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), true, DateTime.UtcNow, DateTime.UtcNow,
            new[] { new WindowsRunnerStepResult("x", kind, "application/json", content, "abc") },
            null, null);

    private sealed class FakeRunner : IWindowsRunner
    {
        private readonly WindowsRunnerExecutionResult _result;
        public WindowsRunnerExecutionRequest? Last { get; private set; }

        public FakeRunner(WindowsRunnerExecutionResult result) => _result = result;

        public Task<WindowsRunnerExecutionResult> ExecuteAsync(
            WindowsRunnerExecutionRequest request,
            CancellationToken cancellationToken = default)
        {
            Last = request;
            return Task.FromResult(_result with
            {
                ExecutionId = request.ExecutionId,
                ActorOrganizationId = request.ActorOrganizationId,
                TargetOrganizationId = request.TargetOrganizationId,
                AssessmentId = request.AssessmentId,
                ArtimationDefinitionId = request.ArtimationDefinitionId,
                ArtimationVersionId = request.ArtimationVersionId,
                RunnerInstanceId = request.RunnerInstanceId,
                TargetMachineId = request.TargetMachineId
            });
        }
    }
}
