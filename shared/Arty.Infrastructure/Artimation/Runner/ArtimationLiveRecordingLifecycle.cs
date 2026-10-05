using Arty.Application.Artimation.Recording;
namespace Arty.Infrastructure.Artimation.Runner;
public interface IArtimationLiveRecordingTransport
{
    Task<ArtimationLiveRecordingLease?> ClaimRecordingAsync(Guid target,Guid requestId,CancellationToken ct);
    Task<ArtimationLiveRecordingLease> CurrentRecordingAsync(ArtimationLiveRecordingLease lease,CancellationToken ct);
    Task<ArtimationLiveRecordingDelivery> NextRecordingAsync(ArtimationLiveRecordingLease lease,CancellationToken ct);
    Task<ArtimationLiveRecordingCommandState> ObserveRecordingAsync(ArtimationLiveRecordingLease lease,Guid commandId,bool succeeded,string? frame,CancellationToken ct);
}
public interface IArtimationLiveRecordingExecutorFactory
{
    Task<IArtimationLiveRecordingExecutor> CreateRecordingAsync(ArtimationRecordingContext context,CancellationToken ct);
}
public interface IArtimationLiveRecordingExecutor:IAsyncDisposable
{
    Task<byte[]?> ExecuteRecordingAsync(ArtimationLiveRecordingCommand command,CancellationToken ct);
}
/// <summary>A server claim is single-use and never reassigned. No uncertain claim/admission/native effect is retried or resumed after restart.</summary>
public sealed class ArtimationLiveRecordingLifecycle(IArtimationRunnerTransport registration,IArtimationLiveRecordingTransport transport,
    IArtimationLiveRecordingExecutorFactory executors,ArtimationRunnerHostOptions host)
{
    public async Task RunAsync(Guid target,CancellationToken ct)
    {
        var lease=await transport.ClaimRecordingAsync(target,Guid.NewGuid(),ct);
        if(lease is null)return;
        ArtimationLiveRecordingRules.RequireLease(lease,target,host.RunnerInstanceId,host.TargetMachineId??host.RunnerInstanceId,DateTime.UtcNow);
        if(lease.IsReplay)throw ArtimationRunnerPollingOptions.Error("recording_replay_denied");
        using var lifetime=CancellationTokenSource.CreateLinkedTokenSource(ct);
        lifetime.CancelAfter(lease.Context.ExpiresAtUtc-DateTime.UtcNow);
        await using var browser=await executors.CreateRecordingAsync(lease.Context,lifetime.Token);
        async Task MonitorAsync(CancellationTokenSource native,CancellationToken watch)
        {
            try{
                while(!watch.IsCancellationRequested) {
                    await Task.Delay(1500,watch);
                    var current=await registration.SelfAsync(watch);host.RequireRegistration(current);
                    host.RequireRegistration(await registration.RegistryHeartbeatAsync(current,watch));
                    var authority=await transport.CurrentRecordingAsync(lease,watch);
                    if(authority.ClaimFingerprint!=lease.ClaimFingerprint||authority.LeaseToken!=lease.LeaseToken)throw ArtimationRunnerPollingOptions.Error("recording_lease_changed");
                }
            }catch(OperationCanceledException) when(watch.IsCancellationRequested){ }
            catch{native.Cancel();throw;}
        }
        while(!lifetime.IsCancellationRequested) {
            host.RequireRegistration(await registration.SelfAsync(lifetime.Token));
            var current=await registration.SelfAsync(lifetime.Token);
            host.RequireRegistration(await registration.RegistryHeartbeatAsync(current,lifetime.Token));
            // Admission must succeed exactly once. Unknown delivery cannot authorize another native action.
            var next=await transport.NextRecordingAsync(lease,lifetime.Token);
            ArtimationLiveRecordingRules.RequireLease(next.Lease,target,host.RunnerInstanceId,host.TargetMachineId??host.RunnerInstanceId,DateTime.UtcNow);
            if(next.Lease.ClaimFingerprint!=lease.ClaimFingerprint||next.Lease.AttemptId!=lease.AttemptId||
                next.Lease.LeaseToken!=lease.LeaseToken||next.Lease.Context!=lease.Context&&
                Arty.Application.Artimation.ArtimationFingerprint.ComputeObject(next.Lease.Context)!=Arty.Application.Artimation.ArtimationFingerprint.ComputeObject(lease.Context))
                throw ArtimationRunnerPollingOptions.Error("recording_lease_changed");
            if(next.Command is not { } command){await Task.Delay(1000,lifetime.Token);continue;}
            byte[]? bytes=null;bool succeeded=false;
            try {
                using var actionStop=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                using var monitorStop=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                var monitor=MonitorAsync(actionStop,monitorStop.Token);
                try{bytes=await browser.ExecuteRecordingAsync(command,actionStop.Token);succeeded=true;}
                finally{monitorStop.Cancel();await monitor;}
            }catch(OperationCanceledException){throw;}
            catch { /* Never send page/form/private exception output. Failure terminates this isolated browser. */ }
            try {
                var frame=bytes is null?null:Convert.ToBase64String(bytes);
                ArtimationLiveRecordingCommandState? receipt=null;
                for(var attempt=1;attempt<=3;attempt++) {
                    try{receipt=await transport.ObserveRecordingAsync(lease,command.CommandId,succeeded,frame,lifetime.Token);break;}
                    catch(ArtimationRunnerHostException ex) when(ex.IsTransient&&attempt<3){await Task.Delay(250*attempt,lifetime.Token);}
                }
                if(receipt?.CommandId!=command.CommandId||receipt.State!=(succeeded?"Succeeded":"Failed"))throw ArtimationRunnerPollingOptions.Error("recording_receipt_invalid");
            }finally{if(bytes is not null)Array.Clear(bytes);}
            if(!succeeded)return;
        }
    }
}