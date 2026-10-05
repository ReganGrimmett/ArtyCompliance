namespace Arty.Infrastructure.Artimation.Runner;
public sealed partial class ArtimationRunnerSerialPoller
{
    private async Task ProcessTestAsync(Guid target,CancellationToken ct)
    {
        if(_transport is not IArtimationRecipeTestRunnerTransport tests||_testRun is null)return;
        var selector=_store.Snapshot.Targets.Single(x=>x.TargetOrganizationId==target);
        if(selector.Phase==ArtimationRunnerSelectorRules.Idle) {
            await _store.PersistPendingTestAsync(target,Guid.NewGuid(),ct);selector=_store.Snapshot.Targets.Single(x=>x.TargetOrganizationId==target);
        }
        try {
            var registration=await _transport.SelfAsync(ct);_host.RequireRegistration(registration);
            _host.RequireRegistration(await _transport.RegistryHeartbeatAsync(registration,ct));
            if(selector.Phase==ArtimationRunnerSelectorRules.NativeMayHaveBegun) {
                var receipt=await tests.ReadTestSettlementAsync(target,selector.RequestId!.Value,ct);
                if(receipt is not null)await _store.AcknowledgeTestAsync(selector,receipt,_host.RunnerInstanceId,_host.TargetMachineId??_host.RunnerInstanceId,ct);
                return; // Settlement never admits new work in this cycle.
            }
            ArtimationRecipeTestLease? lease;
            for(var attempt=1;;attempt++)try{lease=await tests.ClaimTestAsync(target,selector.RequestId!.Value,ct);break;}
                catch(ArtimationRunnerHostException error) when(error.IsTransient&&attempt<_polling.MaximumClaimAttempts){await _delay(TimeSpan.FromMilliseconds(250*attempt),ct);}
            if(lease is null){await _store.AcknowledgeNoWorkAsync(target,selector.RequestId!.Value,ct);return;}
            ArtimationRecipeTestLeaseRules.Require(lease,_host,_clock.GetUtcNow().UtcDateTime);
            if(lease.RequestId!=selector.RequestId||lease.TargetOrganizationId!=target)throw ArtimationRunnerPollingOptions.Error("test_selector_invalid");
            await _store.PersistTestMayHaveBegunAsync(lease,ct);
            var completed=await _testRun(lease,ct);
            if(completed is not null)await _store.AcknowledgeTestAsync(_store.Snapshot.Targets.Single(x=>x.TargetOrganizationId==target),completed,
                _host.RunnerInstanceId,_host.TargetMachineId??_host.RunnerInstanceId,ct);
        } catch(ArtimationRunnerHostException) { /* Preserve unresolved selectors; another Target may remain eligible. */ }
    }
}