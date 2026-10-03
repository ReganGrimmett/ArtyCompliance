using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Arty.Artimation.WindowsRunner;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationScriptTestRunTenantServiceTests
{
    // Synthetic Entra-shaped source rows; this executes the real Windows process
    // and lifecycle, but does not claim a live Graph connection or OS isolation.
    private const string CsvScript = """
        param([guid]$TenantId)
        $users = @(
            [pscustomobject][ordered]@{
                id = '11111111-1111-1111-1111-111111111111'
                displayName = ('Ren' + [char]0x00E9 + 'e, "Admin"')
                userPrincipalName = 'renee@example.invalid'
                accountEnabled = $true
            }
        )
        $csv = ($users | ConvertTo-Csv -NoTypeInformation) -join [Environment]::NewLine
        [IO.File]::WriteAllText(
            (Join-Path $env:ARTY_OUTPUT_ROOT 'Entra_Users.csv'),
            $csv + [Environment]::NewLine,
            (New-Object System.Text.UTF8Encoding($false)))
        """;

    [Fact]
    public async Task Sealed_Entra_csv_test_executes_real_script_and_publishes_exact_version()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await Fixture.CreateAsync(scriptContent: CsvScript);
        var lease = await fixture.ClaimAsync();
        var root = Path.Combine(Path.GetTempPath(), "ArtyDraftCsv", Guid.NewGuid().ToString("N"));
        var guard = new CsvTestIsolationGuard();
        try
        {
            IWindowsRunner runner = CsvRunner(root, guard);
            var result = await runner.ExecutePowerShellTestAsync(lease.Request);
            Assert.True(result.Succeeded, result.ErrorMessage);
            Assert.Equal(lease.Run.Id, result.TestRunId);
            Assert.Equal(fixture.Owner, result.TargetOrganizationId);
            Assert.Equal(fixture.ValidationId, result.ValidationSnapshotId);
            Assert.Equal(lease.Run.DraftFingerprint, result.DraftFingerprint);
            Assert.Equal(lease.Run.ContractFingerprint, result.ContractFingerprint);
            Assert.IsType<WindowsPowerShellTestExecutionRequest>(guard.LastRequest);
            Assert.Contains(Path.Combine("tests", lease.Run.Id.ToString("N")), guard.LastWorkspace);
            Assert.False(Directory.Exists(guard.LastWorkspace));

            var output = Assert.Single(result.Outputs);
            var expected = "\"id\",\"displayName\",\"userPrincipalName\",\"accountEnabled\"\r\n" +
                "\"11111111-1111-1111-1111-111111111111\",\"Renée, \"\"Admin\"\"\",\"renee@example.invalid\",\"True\"\r\n";
            Assert.Equal(Encoding.UTF8.GetBytes(expected), output.Content);
            Assert.Equal(Convert.ToHexString(SHA256.HashData(output.Content)).ToLowerInvariant(), output.Sha256Hex);
            Assert.Equal("Entra_Users.csv", output.FileName);

            var completed = await fixture.Service.CompleteAsync(fixture.TenantDb,
                new(fixture.Owner, lease.Run.Id, fixture.Runner.RunnerInstanceId,
                    lease.Run.AttemptId!.Value, lease.LeaseToken, lease.Run.ConcurrencyToken,
                    result.Succeeded, result.OutputManifestJson, result.ErrorCode));
            Assert.Equal(ArtimationScriptTestRunStates.Succeeded, completed.State);
            var scripts = new ArtimationScriptTenantService(fixture.TenantDb, new TestProtector());
            var published = await scripts.PublishAsync(
                new(fixture.ScriptDefinitionId, fixture.ScriptConcurrencyToken,
                    fixture.ValidationId, completed.TestSnapshotId!.Value, fixture.Actor));
            var source = await scripts.GetPublishedSourceAsync(
                published.ScriptDefinitionId, published.ScriptVersionId, fixture.Actor);
            Assert.Equal(CsvScript, source.Content);
            Assert.Equal(lease.Request.ScriptContentSha256, published.ContentSha256);
            await ArtimationEvidenceMaterializationTenantServiceTests.AssertPublishedCsvMaterializationAsync(
                fixture.TenantDb, fixture.Actor, lease.Request, source, runner, output.Content);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("test-id")]
    [InlineData("validation-id")]
    [InlineData("draft-hash")]
    [InlineData("contract-hash")]
    [InlineData("content-hash")]
    [InlineData("cross-target")]
    public async Task Draft_runner_rejects_invalid_sealed_identity_before_isolation(string invalid)
    {
        await using var fixture = await Fixture.CreateAsync(scriptContent: CsvScript);
        var lease = await fixture.ClaimAsync();
        var request = invalid switch
        {
            "test-id" => lease.Request with { TestRunId = Guid.Empty },
            "validation-id" => lease.Request with { ValidationSnapshotId = Guid.Empty },
            "draft-hash" => lease.Request with { DraftFingerprint = "invalid" },
            "contract-hash" => lease.Request with { ContractFingerprint = "invalid" },
            "content-hash" => lease.Request with { ScriptContentSha256 = Hash('f') },
            "cross-target" => lease.Request with { TargetOrganizationId = Guid.NewGuid() },
            _ => throw new InvalidOperationException(invalid)
        };
        var guard = new CsvTestIsolationGuard();
        var root = Path.Combine(Path.GetTempPath(), "ArtyDraftCsv", Guid.NewGuid().ToString("N"));
        await Assert.ThrowsAsync<WindowsRunnerValidationException>(
            () => CsvRunner(root, guard).ExecutePowerShellTestAsync(request));
        Assert.Null(guard.LastRequest);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task Draft_runner_keeps_production_isolation_fail_closed()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var fixture = await Fixture.CreateAsync(scriptContent: CsvScript);
        var lease = await fixture.ClaimAsync();
        var root = Path.Combine(Path.GetTempPath(), "ArtyDraftCsv", Guid.NewGuid().ToString("N"));
        try
        {
            var result = await CsvRunner(root, new DenyAllWindowsPowerShellIsolationGuard())
                .ExecutePowerShellTestAsync(lease.Request);
            Assert.False(result.Succeeded);
            Assert.Equal(WindowsPowerShellFailureCodes.IsolationUnavailable, result.ErrorCode);
            Assert.Empty(result.Outputs);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task Parallel_draft_runs_with_colliding_ids_keep_target_workspaces_and_outputs_separate()
    {
        if (!OperatingSystem.IsWindows()) return;
        const string script = """
            param([guid]$TenantId)
            [IO.File]::WriteAllText(
                (Join-Path $env:ARTY_OUTPUT_ROOT 'Entra_Users.csv'),
                $env:ARTY_TARGET_ORGANIZATION_ID,
                (New-Object System.Text.UTF8Encoding($false)))
            """;
        await using var organizationA = await Fixture.CreateAsync(scriptContent: script);
        await using var organizationB = await Fixture.CreateAsync(scriptContent: script);
        var leaseA = await organizationA.ClaimAsync();
        var leaseB = await organizationB.ClaimAsync();
        var requestB = leaseB.Request with
        {
            ExecutionId = leaseA.Request.ExecutionId,
            TestRunId = leaseA.Request.TestRunId,
            ValidationSnapshotId = leaseA.Request.ValidationSnapshotId
        };
        var root = Path.Combine(Path.GetTempPath(), "ArtyDraftCsv", Guid.NewGuid().ToString("N"));
        var guardA = new CsvTestIsolationGuard();
        var guardB = new CsvTestIsolationGuard();
        try
        {
            var results = await Task.WhenAll(
                CsvRunner(root, guardA).ExecutePowerShellTestAsync(leaseA.Request),
                CsvRunner(root, guardB).ExecutePowerShellTestAsync(requestB));
            Assert.All(results, result => Assert.True(result.Succeeded, result.ErrorMessage));
            Assert.Equal(organizationA.Owner.ToString(),
                Encoding.UTF8.GetString(Assert.Single(results[0].Outputs).Content));
            Assert.Equal(organizationB.Owner.ToString(),
                Encoding.UTF8.GetString(Assert.Single(results[1].Outputs).Content));
            Assert.NotEqual(guardA.LastWorkspace, guardB.LastWorkspace);
            Assert.False(Directory.Exists(guardA.LastWorkspace));
            Assert.False(Directory.Exists(guardB.LastWorkspace));
            Assert.Empty(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Draft_timeout_and_cancellation_remove_workspace_and_emit_no_evidence(bool cancel)
    {
        if (!OperatingSystem.IsWindows()) return;
        const string script = """
            param([guid]$TenantId)
            [Threading.Thread]::Sleep(30000)
            [IO.File]::WriteAllText(
                (Join-Path $env:ARTY_OUTPUT_ROOT 'Entra_Users.csv'), 'late-output')
            """;
        await using var fixture = await Fixture.CreateAsync(scriptContent: script);
        var lease = await fixture.ClaimAsync();
        var root = Path.Combine(Path.GetTempPath(), "ArtyDraftCsv", Guid.NewGuid().ToString("N"));
        var guard = new CsvTestIsolationGuard();
        using var cancellation = new CancellationTokenSource();
        try
        {
            var runner = CsvRunner(root, guard);
            if (cancel)
            {
                cancellation.CancelAfter(TimeSpan.FromSeconds(1));
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => runner.ExecutePowerShellTestAsync(lease.Request, cancellation.Token));
            }
            else
            {
                var result = await runner.ExecutePowerShellTestAsync(
                    lease.Request with { TimeoutSeconds = WindowsRunnerRules.MinimumTimeoutSeconds });
                Assert.False(result.Succeeded);
                Assert.Equal(WindowsPowerShellFailureCodes.Timeout, result.ErrorCode);
                Assert.Empty(result.Outputs);
            }
            Assert.NotNull(guard.LastWorkspace);
            Assert.False(Directory.Exists(guard.LastWorkspace));
            Assert.Empty(Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    private static SafeWindowsRunner CsvRunner(
        string root, IWindowsPowerShellIsolationGuard guard) =>
        new(powerShellSandbox: new GovernedPowerShellSandbox(
            new WindowsPowerShellSandboxOptions(
                root, Array.Empty<string>(),
                PowerShell7ExecutablePath: null,
                WindowsPowerShell51ExecutablePath: Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.System),
                    "WindowsPowerShell", "v1.0", "powershell.exe")), guard));

    private sealed class CsvTestIsolationGuard : IWindowsPowerShellIsolationGuard
    {
        public IWindowsPowerShellRuntimeRequest? LastRequest { get; private set; }
        public string? LastWorkspace { get; private set; }

        public Task<IWindowsPowerShellIsolationLease> AcquireAsync(
            IWindowsPowerShellRuntimeRequest request, string executablePath,
            string workspacePath, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            LastWorkspace = workspacePath;
            return Task.FromResult<IWindowsPowerShellIsolationLease>(new Lease());
        }

        private sealed class Lease : IWindowsPowerShellIsolationLease
        {
            public void Attach(Process process) { }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
