using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Orchestration;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerSettlementSelectorTests
{
    [Fact]
    public void Released_selector_hash_bytes_remain_compatible_with_the_server_proof()
    {
        var host = ArtimationNativeRunnerTransportTests.Options();
        for (var n = 0; n < 3; n++)
        {
            var lease = ArtimationNativeRunnerTransportTests.Claim(host, Guid.NewGuid());
            // Frozen original wire shape from the released native host, including Pascal labels and property order.
            var original = JsonSerializer.Serialize(new { lease.RequestId, lease.TargetOrganizationId, lease.JobId,
                lease.AttemptId, lease.ExecutionId, lease.RunnerInstanceId, lease.AttemptNumber, lease.LeaseToken,
                lease.ProtocolVersion, lease.ApplicationVersion, lease.BuildSha256, lease.TimeoutSeconds });
            var expected = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(original))).ToLowerInvariant();
            Assert.Equal(expected, ArtimationRunnerSelectorRules.LeaseFingerprint(lease));
            Assert.NotEqual(expected, ArtimationRunnerSelectorRules.LeaseFingerprint(lease with { LeaseToken = Guid.NewGuid() }));
            Assert.NotEqual(expected, ArtimationRunnerSelectorRules.LeaseFingerprint(lease with { RequestId = Guid.NewGuid() }));
        }
    }
    [Theory]
    [InlineData("Succeeded")]
    [InlineData("Failed")]
    [InlineData("Cancelled")]
    [InlineData("TimedOut")]
    [InlineData("LeaseLost")]
    [InlineData("ReviewPending")]
    public async Task Exact_original_settlement_clears_only_its_target_and_survives_reopen(string state)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(2); var claim = f.Claim(Guid.NewGuid());
        var other = f.Host.TargetOrganizationIds[1]; var otherRequest = Guid.NewGuid();
        await using (var store = await f.OpenAsync())
        {
            await store.PersistPendingAsync(f.Target, claim.RequestId, default);
            await store.PersistPendingAsync(other, otherRequest, default);
            await store.PersistNativeMayHaveBegunAsync(claim, default);
            await store.AcknowledgeSettlementAsync(store.Snapshot.Targets[0], Receipt(claim) with { AttemptState = state }, f.Host.RunnerInstanceId, default);
            Assert.DoesNotContain(claim.LeaseToken.ToString("D"), await File.ReadAllTextAsync(f.Path));
        }
        await using var restart = await f.OpenAsync();
        Assert.Equal(ArtimationRunnerSelectorRules.Idle, restart.Snapshot.Targets[0].Phase);
        Assert.Equal(otherRequest, restart.Snapshot.Targets[1].RequestId);
    }
    [Theory]
    [InlineData("request")][InlineData("target")][InlineData("job")][InlineData("attempt")]
    [InlineData("execution")][InlineData("runner")][InlineData("hash")][InlineData("state")]
    [InlineData("default_end")][InlineData("local_end")][InlineData("future_end")]
    public async Task Foreign_or_unsettled_receipt_cannot_clear_durable_native_state(string field)
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); await using var store = await f.OpenAsync();
        var claim = f.Claim(Guid.NewGuid()); await store.PersistPendingAsync(f.Target, claim.RequestId, default);
        await store.PersistNativeMayHaveBegunAsync(claim, default); var before = await File.ReadAllBytesAsync(f.Path);
        var receipt = Receipt(claim);
        receipt = field switch
        {
            "request" => receipt with { RequestId = Guid.NewGuid() }, "target" => receipt with { TargetOrganizationId = Guid.NewGuid() },
            "job" => receipt with { JobId = Guid.NewGuid() }, "attempt" => receipt with { AttemptId = Guid.NewGuid() },
            "execution" => receipt with { ExecutionId = Guid.NewGuid() }, "runner" => receipt with { RunnerInstanceId = Guid.NewGuid() },
            "hash" => receipt with { LeaseFingerprint = new string('f', 64) }, "state" => receipt with { AttemptState = "Running" },
            "default_end" => receipt with { CompletedAtUtc = default },
            "local_end" => receipt with { CompletedAtUtc = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified) },
            _ => receipt with { CompletedAtUtc = DateTime.UtcNow.AddDays(1) }
        };
        Assert.Equal("artimation.runner.host.settlement_mismatch", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() =>
            store.AcknowledgeSettlementAsync(store.Snapshot.Targets[0], receipt, f.Host.RunnerInstanceId, default))).Code);
        Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
    }
    [Fact]
    public async Task Failed_durable_settlement_write_is_fatal_and_preserves_prior_native_state()
    {
        await using var f = new ArtimationRunnerSelectorTestDirectory(); var claim = f.Claim(Guid.NewGuid());
        await using (var seed = await f.OpenAsync())
        { await seed.PersistPendingAsync(f.Target, claim.RequestId, default); await seed.PersistNativeMayHaveBegunAsync(claim, default); }
        var before = await File.ReadAllBytesAsync(f.Path);
        await using var failed = await ArtimationRunnerAtomicSelectorStore.OpenCoreAsync(f.Polling, f.Host, f.Certificate,
            (_, _, _) => throw new IOException("private disk data"), default);
        Assert.Equal("artimation.runner.host.state_unavailable", (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() =>
            failed.AcknowledgeSettlementAsync(failed.Snapshot.Targets[0], Receipt(claim), f.Host.RunnerInstanceId, default))).Code);
        Assert.Equal(before, await File.ReadAllBytesAsync(f.Path));
    }
    internal static ArtimationRunnerRequestSettlement Receipt(ArtimationRunnerClaimControl claim) =>
        new(claim.RequestId, claim.TargetOrganizationId, claim.JobId, claim.AttemptId, claim.ExecutionId, claim.RunnerInstanceId,
            ArtimationRunnerSelectorRules.LeaseFingerprint(claim), "LeaseLost", DateTime.UtcNow.AddSeconds(-1));
}