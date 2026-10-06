using System.Text.Json.Serialization;
namespace Arty.Infrastructure.Artimation.Runner;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRecipeTestClaimRequest(Guid RequestId,int ProtocolVersion,string ApplicationVersion,string BuildSha256,Guid TargetMachineId);
public sealed record ArtimationRecipeTestLease(Guid TestRunId,Guid SnapshotId,Guid TargetOrganizationId,Guid ExecutionId,
    Guid AttemptId,Guid RunnerInstanceId,Guid TargetMachineId,Guid LeaseToken,DateTime LeaseExpiresAtUtc,
    int ProtocolVersion,string ApplicationVersion,string BuildSha256,int TimeoutSeconds,DateTime AdmittedNotAfterUtc,bool WasReplay,bool CancellationRequested,Guid RequestId);
public sealed record ArtimationRecipeTestAdmission(Arty.Application.Artimation.Workflow.ArtimationScheduleDecision Decision,
    IReadOnlyList<Arty.Application.Artimation.Workflow.ArtimationNativeActionRequest> Actions);
public sealed record ArtimationRecipeTestCompletion(Guid TestRunId,Guid TargetOrganizationId,Guid ExecutionId,
    string State,bool CancellationRequested,DateTime? CompletedAtUtc,string? CompletionFingerprint,Guid RequestId,Guid SnapshotId,Guid AttemptId,Guid RunnerInstanceId,Guid TargetMachineId,string LeaseFingerprint);
public interface IArtimationRecipeTestRunnerTransport
{
    Task<ArtimationRecipeTestLease?> ClaimTestAsync(Guid target,Guid requestId,CancellationToken ct=default);
    Task<ArtimationRecipeTestLease> HeartbeatTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default);
    Task<ArtimationRecipeTestAdmission> AdmitTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default);
    Task<Arty.Application.Artimation.Workflow.ArtimationScheduleDecision> ObserveTestAsync(ArtimationRecipeTestLease lease,
        Arty.Application.Artimation.Workflow.ArtimationNativeActionResult result,CancellationToken ct=default);
    Task<Arty.Application.Artimation.Workflow.ArtimationNativeActionResult> StageTestOutputsAsync(ArtimationRecipeTestLease lease,
        Arty.Application.Artimation.Workflow.ArtimationNativeActionRequest request,Arty.Application.Artimation.Workflow.ArtimationNativeActionResult result,
        CancellationToken ct=default) => throw ArtimationRunnerPollingOptions.Error("test_output_staging_required");
    Task<ArtimationRecipeTestCompletion> CompleteTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default);
    Task<ArtimationRecipeTestCompletion?> ReadTestSettlementAsync(Guid target,Guid requestId,CancellationToken ct=default);
}
public interface IArtimationRecipeTestExecutorFactory
{
    Task<IArtimationNativeAttemptExecutor> CreateTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default);
}
public static class ArtimationRecipeTestLeaseRules
{
    public static string Fingerprint(ArtimationRecipeTestLease lease)=>Arty.Application.Artimation.ArtimationFingerprint.ComputeObject(new{
        Purpose="RecipeAuthoringTest",lease.TestRunId,lease.SnapshotId,lease.TargetOrganizationId,lease.ExecutionId,lease.AttemptId,lease.RunnerInstanceId,
        lease.TargetMachineId,lease.LeaseToken,lease.ProtocolVersion,lease.ApplicationVersion,lease.BuildSha256,lease.TimeoutSeconds,lease.AdmittedNotAfterUtc,lease.RequestId});
    public static void Require(ArtimationRecipeTestLease lease,ArtimationRunnerHostOptions host,DateTime now)
    {
        if(lease is null||new[]{lease.TestRunId,lease.SnapshotId,lease.TargetOrganizationId,lease.ExecutionId,lease.AttemptId,lease.RunnerInstanceId,
            lease.TargetMachineId,lease.LeaseToken,lease.RequestId}.Any(x=>x==Guid.Empty)||!host.TargetOrganizationIds.Contains(lease.TargetOrganizationId)||
            lease.RunnerInstanceId!=host.RunnerInstanceId||lease.TargetMachineId!=(host.TargetMachineId??host.RunnerInstanceId)||lease.ProtocolVersion!=Arty.Application.Artimation.Orchestration.ArtimationProtocol.CurrentVersion||
            lease.ApplicationVersion!=host.ApplicationVersion||lease.BuildSha256!=host.BuildSha256||lease.TimeoutSeconds is <1 or >600||
            lease.LeaseExpiresAtUtc.Kind!=DateTimeKind.Utc||lease.AdmittedNotAfterUtc.Kind!=DateTimeKind.Utc||lease.LeaseExpiresAtUtc<=now||lease.LeaseExpiresAtUtc>lease.AdmittedNotAfterUtc||
            lease.LeaseExpiresAtUtc>now.AddSeconds(91)||lease.AdmittedNotAfterUtc<=now)throw ArtimationRunnerPollingOptions.Error("test_lease_invalid");
    }
}
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRecipeTestOutcomeRequest(Guid LeaseToken,int ProtocolVersion,string ApplicationVersion,string BuildSha256,
    Guid ExpectedConcurrencyToken,bool Succeeded,string OutputsJson,string? FailureCode);