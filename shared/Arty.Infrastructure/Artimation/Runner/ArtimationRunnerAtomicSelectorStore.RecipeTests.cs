using Arty.Application.Artimation;
namespace Arty.Infrastructure.Artimation.Runner;
public sealed partial class ArtimationRunnerAtomicSelectorStore
{
    internal Task PersistPendingTestAsync(Guid target,Guid requestId,CancellationToken ct)=>ChangeAsync(target,current=>{
        if(current.Phase!=ArtimationRunnerSelectorRules.Idle||requestId==Guid.Empty)throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(target,ArtimationRunnerSelectorRules.PendingClaim,requestId,NativePurpose:"RecipeAuthoringTest");
    },ct);
    internal Task PersistTestMayHaveBegunAsync(ArtimationRecipeTestLease lease,CancellationToken ct)=>ChangeAsync(lease.TargetOrganizationId,current=>{
        if(current.Phase!=ArtimationRunnerSelectorRules.PendingClaim||current.NativePurpose!="RecipeAuthoringTest"||current.RequestId!=lease.RequestId)
            throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
        return new(lease.TargetOrganizationId,ArtimationRunnerSelectorRules.NativeMayHaveBegun,lease.RequestId,null,lease.AttemptId,lease.ExecutionId,
            ArtimationRecipeTestLeaseRules.Fingerprint(lease),"RecipeAuthoringTest",lease.TestRunId,lease.SnapshotId);
    },ct);
    internal Task AcknowledgeTestAsync(ArtimationRunnerTargetSelector original,ArtimationRecipeTestCompletion receipt,Guid runner,Guid machine,CancellationToken ct)=>
        ChangeAsync(original.TargetOrganizationId,current=>{
            RequireTestSettlement(original,receipt,runner,machine,DateTime.UtcNow);
            if(current!=original)throw ArtimationRunnerPollingOptions.Error("state_transition_invalid");
            return new(current.TargetOrganizationId,ArtimationRunnerSelectorRules.Idle);
        },ct);
    internal static void RequireTestSettlement(ArtimationRunnerTargetSelector original,ArtimationRecipeTestCompletion receipt,Guid runner,Guid machine,DateTime now)
    {
        if(original.NativePurpose!="RecipeAuthoringTest"||original.Phase!=ArtimationRunnerSelectorRules.NativeMayHaveBegun||original.JobId.HasValue||
            receipt is null||receipt.TestRunId!=original.TestRunId||receipt.SnapshotId!=original.SnapshotId||receipt.RequestId!=original.RequestId||
            receipt.TargetOrganizationId!=original.TargetOrganizationId||receipt.AttemptId!=original.AttemptId||receipt.ExecutionId!=original.ExecutionId||
            receipt.RunnerInstanceId!=runner||receipt.TargetMachineId!=machine||receipt.LeaseFingerprint!=original.LeaseFingerprint||
            receipt.State is not ("Succeeded" or "Failed" or "Cancelled" or "TimedOut" or "InDoubt")||receipt.CompletedAtUtc is not DateTime completed||completed.Kind!=DateTimeKind.Utc||completed>now||
            !ArtimationGovernanceRules.IsSha256(receipt.CompletionFingerprint)||receipt.State=="Cancelled"&&!receipt.CancellationRequested)
            throw ArtimationRunnerPollingOptions.Error("test_settlement_invalid");
    }
}