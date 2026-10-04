using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

/// <summary>Real atomic local files and test-owned private directory. Stored public IDs/hashes are not live workload authority.</summary>
public sealed class ArtimationRunnerAtomicSelectorStoreTests
{
    [Fact]
    public async Task Original_claim_selector_survives_restart_without_raw_tokens_payloads_or_BOM()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var request = Guid.NewGuid();
        await using (var store = await f.OpenAsync())
        { await store.PersistPendingAsync(f.Target, request, default); }
        var bytes = await File.ReadAllBytesAsync(f.Path);
        Assert.False(bytes.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }));
        var json = Encoding.UTF8.GetString(bytes);
        Assert.DoesNotContain("accessToken", json); Assert.DoesNotContain("leaseToken", json);
        Assert.DoesNotContain("outputsJson", json); Assert.DoesNotContain("credential", json); Assert.DoesNotContain("source", json);
        await using var restart = await f.OpenAsync();
        var target = Assert.Single(restart.Snapshot.Targets);
        Assert.Equal(f.Target, target.TargetOrganizationId); Assert.Equal(request, target.RequestId);
        Assert.Equal(ArtimationRunnerSelectorRules.PendingClaim, target.Phase); Assert.Equal(1, restart.Snapshot.Revision);
    }
    [Fact]
    public async Task Fresh_operator_directory_is_initialized_durably_before_the_store_is_returned()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory();
        byte[] initial;
        await using (var fresh = await f.OpenAsync())
        {
            Assert.True(File.Exists(f.Path)); Assert.Equal(0, fresh.Snapshot.Revision);
            Assert.Equal(ArtimationRunnerSelectorRules.Idle, Assert.Single(fresh.Snapshot.Targets).Phase);
            initial = await File.ReadAllBytesAsync(f.Path);
            Assert.False(initial.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }));
        }
        Assert.Equal("ARTY_NATIVE_RUNNER_STATE_V1\n", await File.ReadAllTextAsync(System.IO.Path.Combine(f.Directory, "runner.lock")));
        await using var reopened = await f.OpenAsync();
        Assert.Equal(0, reopened.Snapshot.Revision); Assert.Equal(initial, await File.ReadAllBytesAsync(f.Path));
    }
    [Fact]
    public async Task Deleted_state_after_native_begun_is_denied_on_real_reopen_without_rotating_the_request()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var lease = f.Claim(Guid.NewGuid());
        await using (var original = await f.OpenAsync())
        {
            await original.PersistPendingAsync(f.Target, lease.RequestId, default);
            await original.PersistNativeMayHaveBegunAsync(lease, default);
        }
        var markerPath = System.IO.Path.Combine(f.Directory, "runner.lock"); var marker = await File.ReadAllBytesAsync(markerPath);
        File.Delete(f.Path);
        Assert.Equal("artimation.runner.host.state_unavailable", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.OpenAsync())).Code);
        Assert.False(File.Exists(f.Path)); Assert.Equal(marker, await File.ReadAllBytesAsync(markerPath));
        Assert.Equal("artimation.runner.host.state_unavailable", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.OpenAsync())).Code);
        Assert.False(File.Exists(f.Path)); Assert.Empty(Directory.EnumerateFiles(f.Directory, "*.tmp"));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Uncertain_initialization_does_not_return_a_store_and_cannot_reset_missing_state(bool afterMove)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory();
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => ArtimationRunnerAtomicSelectorStore.OpenCoreAsync(
            f.Polling, f.Host, f.Certificate, (temporary, destination, _) =>
            { if (afterMove) File.Move(temporary, destination, overwrite: true); throw new IOException("private initialization details"); }, default));
        Assert.Equal("artimation.runner.host.state_unavailable", error.Code); Assert.DoesNotContain("private", error.ToString());
        Assert.True(File.Exists(System.IO.Path.Combine(f.Directory, "runner.lock"))); Assert.Empty(Directory.EnumerateFiles(f.Directory, "*.tmp"));
        if (afterMove)
        {
            // No store was returned and no claim/native work began; a verified durable initial file can be reopened.
            await using var restart = await f.OpenAsync();
            Assert.Equal(0, restart.Snapshot.Revision);
            Assert.Equal(ArtimationRunnerSelectorRules.Idle, Assert.Single(restart.Snapshot.Targets).Phase);
        }
        else
        {
            Assert.False(File.Exists(f.Path));
            Assert.Equal("artimation.runner.host.state_unavailable", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.OpenAsync())).Code);
            Assert.False(File.Exists(f.Path));
        }
    }
    [Fact]
    public async Task Exclusive_process_owner_cannot_be_bypassed_by_a_second_host()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); await using var owner = await f.OpenAsync();
        await owner.PersistPendingAsync(f.Target, Guid.NewGuid(), default); var before = await File.ReadAllBytesAsync(f.Path);
        Assert.Equal("artimation.runner.host.state_unavailable", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.OpenAsync())).Code);
        Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Atomic_write_failure_keeps_prior_selector_and_prevents_same_process_reuse(bool afterMove)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var request = Guid.NewGuid();
        await using (var seed = await f.OpenAsync()) { await seed.PersistPendingAsync(f.Target, request, default); }
        var before = await File.ReadAllBytesAsync(f.Path); var lease = f.Claim(request);
        await using (var failed = await ArtimationRunnerAtomicSelectorStore.OpenCoreAsync(f.Polling, f.Host, f.Certificate,
            (temporary, destination, _) => { if (afterMove) File.Move(temporary, destination, overwrite: true); throw new IOException("private disk details"); }, default))
        {
            var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => failed.PersistNativeMayHaveBegunAsync(lease, default));
            Assert.Equal("artimation.runner.host.state_unavailable", error.Code); Assert.DoesNotContain("private", error.ToString());
            Assert.Equal(request, Assert.Single(failed.Snapshot.Targets).RequestId);
            await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => failed.AcknowledgeNoWorkAsync(f.Target, request, default));
        }
        await using var restart = await f.OpenAsync();
        Assert.Equal(afterMove ? ArtimationRunnerSelectorRules.NativeMayHaveBegun : ArtimationRunnerSelectorRules.PendingClaim,
            Assert.Single(restart.Snapshot.Targets).Phase);
        if (!afterMove) Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
        Assert.Empty(Directory.EnumerateFiles(f.Directory, "*.tmp"));
    }
    [Theory]
    [InlineData("unknown_root")]
    [InlineData("duplicate_root")]
    [InlineData("duplicate_root_case")]
    [InlineData("duplicate_phase_case")]
    [InlineData("unknown_phase")]
    [InlineData("wrong_target")]
    [InlineData("empty_request")]
    [InlineData("missing_attempt")]
    [InlineData("uppercase_hash")]
    [InlineData("unbounded")]
    public async Task Corrupted_or_foreign_state_is_denied_without_resetting_the_original_file(string change)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var request = Guid.NewGuid(); var lease = f.Claim(request);
        await using (var seed = await f.OpenAsync())
        { await seed.PersistPendingAsync(f.Target, request, default); await seed.PersistNativeMayHaveBegunAsync(lease, default); }
        var json = await File.ReadAllTextAsync(f.Path);
        json = change switch
        {
            "unknown_root" => json.Insert(1, "\"actorOrganizationId\":\"unsafe\","),
            "duplicate_root" => json.Insert(1, "\"schemaVersion\":1,"),
            "duplicate_root_case" => json.Insert(1, "\"SchemaVersion\":1,"),
            "duplicate_phase_case" => json.Replace("\"phase\":\"NativeMayHaveBegun\"",
                "\"phase\":\"NativeMayHaveBegun\",\"Phase\":\"NativeMayHaveBegun\"", StringComparison.Ordinal),
            "unknown_phase" => json.Replace("NativeMayHaveBegun", "ReadyAgain", StringComparison.Ordinal),
            "wrong_target" => json.Replace(f.Target.ToString("D"), Guid.NewGuid().ToString("D"), StringComparison.Ordinal),
            "empty_request" => json.Replace(request.ToString("D"), Guid.Empty.ToString("D"), StringComparison.Ordinal),
            "missing_attempt" => json.Replace(lease.AttemptId.ToString("D"), Guid.Empty.ToString("D"), StringComparison.Ordinal),
            "uppercase_hash" => json.Replace(ArtimationRunnerSelectorRules.LeaseFingerprint(lease), new string('A', 64), StringComparison.Ordinal),
            "unbounded" => new string(' ', 131073), _ => throw new InvalidOperationException()
        };
        await File.WriteAllTextAsync(f.Path, json, new UTF8Encoding(false)); var before = await File.ReadAllBytesAsync(f.Path);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => f.OpenAsync());
        Assert.Contains(error.Code, new[] { "artimation.runner.host.state_invalid", "artimation.runner.host.state_unavailable", "artimation.runner.host.response_limit" });
        Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
    }
    [Theory]
    [InlineData("build")]
    [InlineData("profile")]
    public async Task Changed_build_or_identity_configuration_cannot_clear_an_unresolved_original_selector(string change)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var request = Guid.NewGuid();
        await using (var seed = await f.OpenAsync()) { await seed.PersistPendingAsync(f.Target, request, default); }
        var before = await File.ReadAllBytesAsync(f.Path);
        var host = change == "build" ? f.Host with { BuildSha256 = new string('b', 64) } : f.Host;
        var certificate = change == "profile" ? f.Certificate with { TenantId = Guid.NewGuid() } : f.Certificate;
        Assert.Equal("artimation.runner.host.state_invalid", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() =>
            ArtimationRunnerAtomicSelectorStore.OpenAsync(f.Polling, host, certificate))).Code);
        Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
    }
    [Theory]
    [InlineData("false_ack")]
    [InlineData("wrong_lease")]
    [InlineData("wrong_request")]
    public async Task Native_begun_phase_cannot_be_cleared_by_an_inferred_or_foreign_receipt(string change)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); await using var store = await f.OpenAsync(); var lease = f.Claim(Guid.NewGuid());
        await store.PersistPendingAsync(f.Target, lease.RequestId, default); await store.PersistNativeMayHaveBegunAsync(lease, default);
        var before = await File.ReadAllBytesAsync(f.Path); var receipt = new ArtimationRunnerAttemptExit("artimation.runner.host.succeeded", change != "false_ack");
        var candidate = change == "wrong_lease" ? lease with { LeaseToken = Guid.NewGuid() }
            : change == "wrong_request" ? lease with { RequestId = Guid.NewGuid() } : lease;
        Assert.Equal("artimation.runner.host.state_transition_invalid", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() =>
            store.AcknowledgeTerminalAsync(candidate, receipt, default))).Code);
        Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
    }
    [Theory]
    [InlineData("artimation.runner.host.succeeded")]
    [InlineData("artimation.runner.host.cancelled")]
    [InlineData("artimation.runner.host.failed")]
    public async Task Genuine_terminal_receipt_clears_only_its_exact_original_Target(string reason)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(2); await using var store = await f.OpenAsync(); var lease = f.Claim(Guid.NewGuid());
        var other = f.Host.TargetOrganizationIds[1]; var otherRequest = Guid.NewGuid();
        await store.PersistPendingAsync(f.Target, lease.RequestId, default); await store.PersistPendingAsync(other, otherRequest, default);
        await store.PersistNativeMayHaveBegunAsync(lease, default);
        Assert.DoesNotContain(lease.LeaseToken.ToString("D"), await File.ReadAllTextAsync(f.Path));
        await store.AcknowledgeTerminalAsync(lease, new(reason, true), default);
        Assert.Equal(ArtimationRunnerSelectorRules.Idle, store.Snapshot.Targets[0].Phase);
        Assert.Equal(otherRequest, store.Snapshot.Targets[1].RequestId);
    }
}

internal sealed class ArtimationRunnerSelectorTestDirectory : IAsyncDisposable
{
    internal string Directory { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "arty-native-state-" + Guid.NewGuid().ToString("N"));
    internal string Path => System.IO.Path.Combine(Directory, "selectors.json");
    internal ArtimationRunnerHostOptions Host { get; }
    internal ArtimationRunnerCertificateOptions Certificate { get; } = ArtimationRunnerCertificateTokenProviderTests.Options();
    internal ArtimationRunnerPollingOptions Polling => new(Directory, 2, 1, 3);
    internal Guid Target => Host.TargetOrganizationIds[0];
    internal ArtimationRunnerSelectorTestDirectory(int targets = 1)
    {
        Host = ArtimationNativeRunnerTransportTests.Options() with { TargetOrganizationIds = Enumerable.Range(0, targets).Select(_ => Guid.NewGuid()).ToArray() };
        System.IO.Directory.CreateDirectory(Directory);
        if (OperatingSystem.IsWindows())
        {
            using var identity = WindowsIdentity.GetCurrent(); var user = identity.User!;
            var security = new DirectorySecurity(); security.SetAccessRuleProtection(true, false); security.SetOwner(user);
            security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(Directory).SetAccessControl(security);
        }
        else File.SetUnixFileMode(Directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
    internal Task<ArtimationRunnerAtomicSelectorStore> OpenAsync() => ArtimationRunnerAtomicSelectorStore.OpenAsync(Polling, Host, Certificate);
    internal ArtimationRunnerClaimControl Claim(Guid request) => ArtimationNativeRunnerTransportTests.Claim(Host, request);
    public ValueTask DisposeAsync() { System.IO.Directory.Delete(Directory, recursive: true); return ValueTask.CompletedTask; }
}