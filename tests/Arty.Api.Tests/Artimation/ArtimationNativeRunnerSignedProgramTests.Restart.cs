using Arty.Api.Data;
using Arty.Application.Artimation;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationNativeRunnerSignedProgramTests
{
    [Theory]
    [InlineData(false, "succeeded")][InlineData(true, "succeeded")]
    [InlineData(false, "failed")][InlineData(true, "failed")]
    [InlineData(false, "active")][InlineData(true, "active")]
    [InlineData(false, "workload_disabled")][InlineData(true, "workload_disabled")]
    public async Task Durable_native_restart_requires_real_original_request_settlement_without_reexecution(bool legacy, string scenario)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        await using var directory = new ArtimationRunnerSelectorTestDirectory();
        var host = Options(f); var polling = directory.Polling with { MaximumCycles = 1 };
        using var wire = new Wire(f, false); using var transport = Transport(f, host, wire);
        var request = Guid.NewGuid(); var executor = new Native(scenario != "failed");
        ArtimationRunnerClaimControl lease;
        await using (var beforeCrash = await ArtimationRunnerAtomicSelectorStore.OpenAsync(polling, host, directory.Certificate))
        {
            await beforeCrash.PersistPendingAsync(f.Target, request, default);
            lease = (await transport.ClaimAsync(f.Target, request))!; Assert.NotNull(lease);
            await beforeCrash.PersistNativeMayHaveBegunAsync(lease, default);
            if (scenario != "active")
            {
                var exit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), host).RunAsync(lease);
                Assert.True(exit.TerminalAcknowledged); Assert.Equal(1, executor.Calls);
                // Crash after server settlement and before local disk acknowledgment.
                Assert.Equal(ArtimationRunnerSelectorRules.NativeMayHaveBegun, Assert.Single(beforeCrash.Snapshot.Targets).Phase);
                if (scenario != "workload_disabled")
                {
                    await using var tenant = f.OpenTenant();
                    var binding = await tenant.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
                    var connection = await tenant.ArtimationConnections.SingleAsync(v => v.Id == binding.ConnectionId);
                    connection.Status = ArtimationConnectionStatuses.Disabled; await tenant.SaveChangesAsync();
                }
                else
                {
                    await using var scope = f.App.Services.CreateAsyncScope();
                    var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
                    var binding = await central.ArtimationRunnerWorkloadBindings.SingleAsync(v => v.Id == f.WorkloadBindingId);
                    binding.IsEnabled = false; binding.DisabledAtUtc = DateTime.UtcNow; binding.ConcurrencyToken = Guid.NewGuid();
                    await central.SaveChangesAsync();
                }
            }
        }
        var bytes = await File.ReadAllBytesAsync(directory.Path);
        var privateState = await File.ReadAllTextAsync(directory.Path);
        Assert.DoesNotContain(lease.LeaseToken.ToString("D"), privateState);
        Assert.DoesNotContain(f.Authentication.Token(), privateState);
        var serverBefore = await f.SnapshotAsync(); var nativeBefore = executor.Calls;
        await using (var restart = await ArtimationRunnerAtomicSelectorStore.OpenAsync(polling, host, directory.Certificate))
        {
            var poller = new ArtimationRunnerSerialPoller(host, polling, transport, restart,
                (_, _) => throw new InvalidOperationException("Restart must never execute or reclaim old native work."),
                (_, _) => Task.CompletedTask, TimeProvider.System);
            var result = await poller.RunAsync();
            var settled = scenario is "succeeded" or "failed";
            Assert.Equal(settled, result.TerminalAcknowledged);
            var selector = Assert.Single(restart.Snapshot.Targets);
            Assert.Equal(settled ? ArtimationRunnerSelectorRules.Idle : ArtimationRunnerSelectorRules.NativeMayHaveBegun, selector.Phase);
            if (settled) Assert.Null(selector.RequestId);
            else { Assert.Equal(request, selector.RequestId); Assert.Equal(bytes, await File.ReadAllBytesAsync(directory.Path)); }
        }
        Assert.Equal(nativeBefore, executor.Calls);
        Assert.Equal(serverBefore, await f.SnapshotAsync());
        await using var final = f.OpenTenant();
        Assert.Single(await final.ArtimationJobAttempts.AsNoTracking().ToArrayAsync());
        Assert.Equal(request, (await final.ArtimationJobAttempts.AsNoTracking().SingleAsync()).WorkloadClaimRequestId);
    }
}