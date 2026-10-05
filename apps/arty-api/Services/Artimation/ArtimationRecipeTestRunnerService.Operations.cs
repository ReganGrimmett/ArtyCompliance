using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    private static async Task<ArtimationScheduleDecision> DecisionAsync(Operation operation,CancellationToken ct)
    {
        var payload=operation.Payload;var context=payload.Runtime;
        var restored=ArtimationRuntimeContextRules.Restore(payload.Plan,context.SchedulingContractVersion,context.SchedulingLimitsJson,
            context.InitialVariablesJson,context.ExecutionContractFingerprint,context.RuntimeContextFingerprint);
        var rows=await operation.Db.Set<ArtimationRecipeTestInvocation>().AsNoTracking().Where(x=>x.TestRunId==operation.Run.Id&&x.AttemptId==operation.Run.AttemptId)
            .OrderBy(x=>x.StartedAtUtc).ThenBy(x=>x.Id).ToArrayAsync(ct);
        var observations=rows.Select(x=>new ArtimationScheduleObservation(x.FramePath,x.NodeId,x.ActionType,x.ActionVersion,x.InputFingerprint,
            x.State,x.OutputsJson,x.OutcomeFingerprint,x.FailureCode,null,x.StartedAtUtc,x.CompletedAtUtc)).ToArray();
        return ArtimationWorkflowScheduler.PlanNext(restored.Model,context.InitialVariablesJson,observations,operation.Run.StartedAtUtc!.Value,Now,Purpose(operation));
    }
    internal async Task<ArtimationRecipeTestLease> HeartbeatAsync(HttpContext request,Guid target,Guid testRunId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,CancellationToken ct)
    {
        await using var operation=await OpenAsync(request,target,testRunId,attempt,envelope,ct);var run=operation.Run;
        var expiry=new[]{Now.AddSeconds(90),run.AdmittedNotAfterUtc}.Min();
        if(!await capacity.RenewAsync(run.RunnerInstanceId!.Value,target,run.Id,attempt,run.LeaseToken!.Value,expiry,ct))throw Denied();
        run.LeaseExpiresAtUtc=expiry;run.ConcurrencyToken=Guid.NewGuid();await operation.CommitAsync(ct);
        return Lease(run,operation.Payload,envelope.ProtocolVersion,false,operation.Claim.RequestId);
    }
    internal async Task<ArtimationRecipeTestAdmission> AdmitNextAsync(HttpContext request,Guid target,Guid testRunId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,CancellationToken ct)
    {
        await using var operation=await OpenAsync(request,target,testRunId,attempt,envelope,ct);
        if(operation.Run.CancellationRequested)throw Conflict();
        var settled=await SettleUnknownActionsAsync(operation.Db,operation.Run,false,ct);
        if(settled)await operation.Db.SaveChangesAsync(ct);
        var decision=await DecisionAsync(operation,ct);
        if(decision.Actions.Count>128)throw Denied();var requests=new List<ArtimationNativeActionRequest>();
        foreach(var action in decision.Actions) {
            var row=new ArtimationRecipeTestInvocation{TestRunId=testRunId,AttemptId=attempt,FramePath=action.FramePath,NodeId=action.NodeId,
                ActionType=action.ActionType,ActionVersion=action.ActionVersion,InputsJson=action.InputsJson,InputFingerprint=action.InputFingerprint,
                StartedAtUtc=Now,NotAfterUtc=new[]{action.NotAfterUtc,operation.Run.AdmittedNotAfterUtc}.Min()};
            row.AdmissionToken=row.ConcurrencyToken;operation.Db.Add(row);requests.Add(await BindAsync(operation,row,ct));
        }
        if(requests.Count>0||settled) {
            operation.Run.ConcurrencyToken=Guid.NewGuid();await operation.CommitAsync(ct);
        } else await operation.RequireCurrentAsync(ct);
        if(requests.Count>0) {
            await using var delivery=await OpenAsync(request,target,testRunId,attempt,envelope,ct);
            await RequirePreparedAsync(delivery,requests,ct);await delivery.RequireCurrentAsync(ct);
            if(delivery.Run.CancellationRequested||requests.Any(x=>x.NotAfterUtc<=Now))throw Conflict();
        }
        return new(decision,requests);
    }
    internal async Task<ArtimationScheduleDecision> ObserveAsync(HttpContext request,Guid target,Guid testRunId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,ArtimationNativeActionResult result,CancellationToken ct)
    {
        await using var operation=await OpenAsync(request,target,testRunId,attempt,envelope,ct);
        var row=await operation.Db.Set<ArtimationRecipeTestInvocation>().SingleOrDefaultAsync(x=>x.Id==result.InvocationId&&x.TestRunId==testRunId&&x.AttemptId==attempt,ct)??throw Denied();
        var outputs=ArtimationInvocationRules.CanonicalObject(result.OutputsJson,65536);
        if(result.Succeeded)await RequireCapturedObservationAsync(operation,row,outputs,ct);
        var failure=result.Succeeded?null:ArtimationInvocationRules.NormalizeFailureCode(result.FailureCode);
        var fingerprint=ArtimationInvocationRules.OutcomeFingerprint(result.Succeeded,outputs,failure,null);
        if(row.AdmissionToken!=result.ExpectedConcurrencyToken)throw Conflict();
        if(row.State!="Running") {
            if(row.OutcomeFingerprint!=fingerprint||ArtimationInvocationRules.CanonicalObject(row.OutputsJson!,65536)!=outputs||row.State!=(result.Succeeded?"Succeeded":"Failed"))throw Conflict();
            await operation.RequireCurrentAsync(ct);return await DecisionAsync(operation,ct);
        }
        if(row.ConcurrencyToken!=result.ExpectedConcurrencyToken||row.NotAfterUtc<=Now||operation.Run.CancellationRequested)throw Conflict();
        row.State=result.Succeeded?"Succeeded":"Failed";row.OutputsJson=outputs;row.OutcomeFingerprint=fingerprint;row.FailureCode=failure;
        row.CompletedAtUtc=Now;row.ConcurrencyToken=Guid.NewGuid();operation.Run.ConcurrencyToken=Guid.NewGuid();
        // Replay verifies declared outputs and resulting control flow before committing the authoritative journal.
        var rows=await operation.Db.Set<ArtimationRecipeTestInvocation>().AsNoTracking().Where(x=>x.TestRunId==testRunId&&x.AttemptId==attempt&&x.Id!=row.Id).ToArrayAsync(ct);
        var context=operation.Payload.Runtime;var restored=ArtimationRuntimeContextRules.Restore(operation.Payload.Plan,context.SchedulingContractVersion,
            context.SchedulingLimitsJson,context.InitialVariablesJson,context.ExecutionContractFingerprint,context.RuntimeContextFingerprint);
        var observations=rows.Append(row).Select(x=>new ArtimationScheduleObservation(x.FramePath,x.NodeId,x.ActionType,x.ActionVersion,x.InputFingerprint,x.State,x.OutputsJson,x.OutcomeFingerprint,x.FailureCode,null,x.StartedAtUtc,x.CompletedAtUtc)).ToArray();
        var decision=ArtimationWorkflowScheduler.PlanNext(restored.Model,context.InitialVariablesJson,observations,operation.Run.StartedAtUtc!.Value,Now,Purpose(operation));
        await operation.CommitAsync(ct);return decision;
    }
    internal async Task<ArtimationRecipeTestCompletion> CompleteAsync(HttpContext request,Guid target,Guid testRunId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,CancellationToken ct)
    {
        var prior=await ReadTerminalAsync(request,target,testRunId,attempt,envelope,ct);if(prior is not null)return prior;
        await using var operation=await OpenAsync(request,target,testRunId,attempt,envelope,ct);var run=operation.Run;
        if(await SettleUnknownActionsAsync(operation.Db,run,run.CancellationRequested,ct))await operation.Db.SaveChangesAsync(ct);
        var decision=await DecisionAsync(operation,ct);
        if(!run.CancellationRequested&&(decision.ActiveInvocationCount!=0||decision.Actions.Count!=0||decision.State is "Ready" or "Waiting"))throw Conflict();
        run.State=run.CancellationRequested?"Cancelled":decision.State switch{"Succeeded"=>"Succeeded","Failed"=>"Failed","InDoubt"=>"InDoubt","ReviewRequired"=>"Failed",_=>throw Conflict()};
        run.CompletedAtUtc=Now;run.FailureCode=run.State=="Succeeded"?null:decision.ReasonCode??"artimation.recipe.test.not_succeeded";
        run.CompletionFingerprint=ArtimationFingerprint.ComputeObject(new{Purpose="RecipeAuthoringTest",run.Id,run.SnapshotId,run.ExecutionId,run.AttemptId,
            run.State,operation.Payload.Scope.Fingerprint,decision.ExecutionContractFingerprint,decision.OutputsJson,run.CompletedAtUtc});run.ConcurrencyToken=Guid.NewGuid();
        operation.Db.ArtimationAuditEvents.Add(new(){EventType="artimation.recipe.test_completed",ArtimationDefinitionId=run.RecipeDefinitionId,
            UserId=run.RequestedByUserId,ActorOrganizationId=target,TargetOrganizationId=target,AccessPath="DirectMember",OccurredAtUtc=Now,
            MetadataJson=JsonSerializer.Serialize(new{run.Id,run.SnapshotId,run.State,run.CompletionFingerprint},Json)});
        await operation.CommitAsync(ct,true);
        await capacity.ReleaseAsync(run.RunnerInstanceId!.Value,target,run.Id,attempt,run.LeaseToken!.Value,"RecipeTestCompleted",ct);
        return Completion(run,operation.Claim,operation.Payload);
    }
}