using System.Text.Json.Serialization;
namespace Arty.Infrastructure.Artimation.Runner;
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRecipeTestClaimRequest(Guid RequestId,int ProtocolVersion,string ApplicationVersion,string BuildSha256,Guid TargetMachineId);
public sealed record ArtimationRecipeTestLease(Guid TestRunId,Guid SnapshotId,Guid TargetOrganizationId,Guid ExecutionId,
    Guid AttemptId,Guid RunnerInstanceId,Guid TargetMachineId,Guid LeaseToken,DateTime LeaseExpiresAtUtc,
    int ProtocolVersion,string ApplicationVersion,string BuildSha256,int TimeoutSeconds,DateTime AdmittedNotAfterUtc,bool WasReplay,bool CancellationRequested);
public sealed record ArtimationRecipeTestAdmission(Arty.Application.Artimation.Workflow.ArtimationScheduleDecision Decision,
    IReadOnlyList<Arty.Application.Artimation.Workflow.ArtimationNativeActionRequest> Actions);
public sealed record ArtimationRecipeTestCompletion(Guid TestRunId,Guid TargetOrganizationId,Guid ExecutionId,
    string State,bool CancellationRequested,DateTime? CompletedAtUtc,string? CompletionFingerprint);