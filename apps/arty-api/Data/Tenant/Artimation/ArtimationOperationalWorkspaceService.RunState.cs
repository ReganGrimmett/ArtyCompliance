using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed record ArtimationRunSourceSummary(Guid? OriginArtifactId,string? ArtifactName,Guid ArtifactDefinitionId,Guid ArtifactDefinitionVersionId,
    Guid RecipeId,Guid RecipeVersionId,string? RecipeName,int? RecipeVersionNumber,Guid? RunnerInstanceId,
    int NodeCount,int RunningNodeCount,int SettledNodeCount,string? EvidenceState,int? OutputCount,int? CompletedOutputCount);
public sealed record ArtimationRunNodeObservation(Guid Id,string NodeId,string NodeType,string State,int ExecutionCount,int RetryCount,int IterationCount,Guid? LastAttemptId,string? FailureCode,DateTime UpdatedAtUtc,bool MicrosoftAuthenticationActive=false);
public sealed record ArtimationRunAttemptObservation(Guid Id,int AttemptNumber,string State,Guid RunnerInstanceId,string ApplicationVersion,
    DateTime LeaseAcquiredAtUtc,DateTime LeaseExpiresAtUtc,DateTime? LastHeartbeatAtUtc,DateTime? StartedAtUtc,DateTime? CompletedAtUtc,bool Retryable,string? FailureCode);
public sealed record ArtimationRunTransitionObservation(Guid Id,int SequenceNumber,string? FromState,string ToState,string ReasonCode,Guid? AttemptId,Guid? UserId,Guid? RunnerInstanceId,DateTime OccurredAtUtc);
public sealed record ArtimationRunProvenance(Guid ActorOrganizationId,Guid TargetOrganizationId,Guid? RequestedByUserId,string AccessPath,Guid? AccessGrantId);
public sealed record ArtimationRunOperationalState(Guid TargetOrganizationId,Guid JobId,DateTime AsOfUtc,string State,
    ArtimationRunSourceSummary Summary,ArtimationWorkspacePage<ArtimationRunNodeObservation> Nodes,
    ArtimationWorkspacePage<ArtimationRunAttemptObservation> Attempts,ArtimationRunProvenance? Provenance,
    ArtimationWorkspacePage<ArtimationRunTransitionObservation>? Transitions);
public sealed partial class ArtimationOperationalWorkspaceService
{
    private IQueryable<ArtimationJob> ScopedRuns(Guid target,ActiveSecurityContext current) => db.ArtimationJobs.AsNoTracking().Where(x=>
        x.TargetOrganizationId==target&&x.ExecutionBinding.TargetOrganizationId==target&&x.ExecutionId==x.ExecutionBinding.ExecutionId&&
        (!current.AssessmentId.HasValue||x.AssessmentId==current.AssessmentId));
    // Failure messages, checkpoint/variable JSON, lease tokens and workload credentials never leave this observation surface.
    private static string? ObservationCode(string? code) => code is null ? null : code.Length<=128&&
        Regex.IsMatch(code,@"^artimation\.[a-z0-9_]+(?:\.[a-z0-9_]+)*$",RegexOptions.CultureInvariant) ? code : "failure.recorded";
    // Typed native workflows persist progress in the invocation journal. Older
    // node rows remain admission scaffolding and cannot override that history.
    private IQueryable<ObservedNode> ObservedNodes(Guid target, ActiveSecurityContext current) =>
        from node in db.ArtimationJobNodeStates.AsNoTracking()
        where ScopedRuns(target,current).Any(job=>job.Id==node.JobId)
        let invocation = db.ArtimationActionInvocations.Where(i=>i.JobId==node.JobId && i.Attempt.JobId==node.JobId && i.NodeId==node.NodeId &&
            (node.LastAttemptId.HasValue ? i.AttemptId==node.LastAttemptId :
                i.AttemptId==node.Job.Attempts.OrderByDescending(a=>a.AttemptNumber).Select(a=>a.Id).FirstOrDefault()))
            .OrderByDescending(i=>i.StartedAtUtc).ThenByDescending(i=>i.Id).FirstOrDefault()
        let native = node.ExecutionCount==0 && (node.State=="Pending" || node.State=="Ready") && invocation!=null &&
            (invocation.State=="Running" || invocation.State=="Succeeded" || invocation.State=="Failed" || invocation.State=="Cancelled")
        select new ObservedNode {
            Id=node.Id,JobId=node.JobId,NodeId=node.NodeId,NodeType=node.NodeType,State=native?invocation!.State:node.State,
            ExecutionCount=native?1:node.ExecutionCount,RetryCount=node.RetryCount,IterationCount=node.IterationCount,
            LastAttemptId=native?invocation!.AttemptId:node.LastAttemptId,FailureCode=native?invocation!.FailureCode:node.FailureCode,
            UpdatedAtUtc=native?(invocation!.CompletedAtUtc??invocation.StartedAtUtc):node.UpdatedAtUtc,
            MicrosoftAuthenticationActive=(native?invocation!.State:node.State)=="Running" && invocation!=null && invocation.State=="Running" && invocation.ActionType=="browser.authenticate-microsoft"
        };
    private sealed class ObservedNode {
        public Guid Id {get;init;} public Guid JobId {get;init;} public string NodeId {get;init;}=""; public string NodeType {get;init;}="";
        public string State {get;init;}=""; public int ExecutionCount {get;init;} public int RetryCount {get;init;} public int IterationCount {get;init;}
        public Guid? LastAttemptId {get;init;} public string? FailureCode {get;init;} public DateTime UpdatedAtUtc {get;init;} public bool MicrosoftAuthenticationActive {get;init;}
    }    private async Task<Dictionary<Guid,ArtimationRunSourceSummary>> RunSummariesAsync(Guid target,ActiveSecurityContext current,Guid[] ids,CancellationToken ct)
    {
        if(ids.Length==0)return new();
        var names=current.HasPermission(ArtyPermissions.Artifact.View);
        var recipeNames=names&&current.HasPermission(P.Automation.View);
        var evidenceVisible=names&&current.HasPermission(P.Evidence.View);
        var origins=db.Set<ArtifactArtimationOrigin>().AsNoTracking().Where(x=>x.TargetOrganizationId==target);
        var observations=ObservedNodes(target,current);
        var rows=await ScopedRuns(target,current).Where(x=>ids.Contains(x.Id)).Select(job=>new {
            job.Id, Binding=new { job.ExecutionBinding.ArtifactDefinitionId, job.ExecutionBinding.ArtifactDefinitionVersionId, job.ExecutionBinding.ArtimationDefinitionId, job.ExecutionBinding.ArtimationVersionId },
            OriginId=names?origins.Where(o=>o.ArtifactDefinitionId==job.ExecutionBinding.ArtifactDefinitionId).Select(o=>(Guid?)o.ArtifactId).FirstOrDefault():null,
            ArtifactName=names?db.Artifacts.Where(a=>a.OwnerOrganizationId==target&&!a.IsDeleted&&a.AccessClassification=="Standard"&&
                origins.Any(o=>o.ArtifactId==a.Id&&o.ArtifactDefinitionId==job.ExecutionBinding.ArtifactDefinitionId)).Select(a=>a.Name).FirstOrDefault():null,
            Recipe=recipeNames?db.ArtimationVersions.Where(v=>v.Id==job.ExecutionBinding.ArtimationVersionId&&v.ArtimationDefinitionId==job.ExecutionBinding.ArtimationDefinitionId&&v.Definition.OwnerOrganizationId==target&&v.Definition.SourceType=="Organization")
                .Select(v=>new {v.Name,v.VersionNumber}).FirstOrDefault():null,
            Runner=job.Attempts.OrderByDescending(a=>a.AttemptNumber).ThenBy(a=>a.Id).Select(a=>(Guid?)a.RunnerInstanceId).FirstOrDefault(),
            Nodes=job.NodeStates.Count, Running=observations.Count(n=>n.JobId==job.Id && n.State=="Running"),
            Settled=observations.Count(n=>n.JobId==job.Id && (n.State=="Succeeded"||n.State=="Failed"||n.State=="Skipped"||n.State=="Cancelled")),
            Evidence=evidenceVisible?db.ArtimationEvidenceMaterializations.Where(m=>m.JobId==job.Id&&m.TargetOrganizationId==target)
                .Select(m=>new {State=m.Outputs.Where(o=>o.IsPrimary&&o.ArtifactVersionId.HasValue)
                    .Select(o=>o.ArtifactVersion!.StorageState).FirstOrDefault()??m.State,m.OutputCount,m.CompletedOutputCount}).FirstOrDefault():null
        }).ToArrayAsync(ct);
        return rows.ToDictionary(x=>x.Id,x=>new ArtimationRunSourceSummary(x.OriginId,x.ArtifactName,x.Binding.ArtifactDefinitionId,x.Binding.ArtifactDefinitionVersionId,
            x.Binding.ArtimationDefinitionId,x.Binding.ArtimationVersionId,x.Recipe?.Name,x.Recipe?.VersionNumber,x.Runner,
            x.Nodes,x.Running,x.Settled,x.Evidence?.State,x.Evidence?.OutputCount,x.Evidence?.CompletedOutputCount));
    }
    public async Task<ArtimationRunOperationalState> RunStateAsync(Guid target,Guid jobId,ActiveSecurityContext current,
        int nodeSkip=0,int attemptSkip=0,int transitionSkip=0,CancellationToken ct=default)
    {
        ArtimationWorkspaceAuthority.Require(current,target,P.Runs.View);Page(nodeSkip,100,null);Page(attemptSkip,25,null);Page(transitionSkip,25,null);
        var job=await ScopedRuns(target,current).Where(x=>x.Id==jobId).Select(x=>new { x.Id,x.State,Binding=new { x.ExecutionBinding.ActorOrganizationId,x.ExecutionBinding.TargetOrganizationId,x.ExecutionBinding.RequestedByUserId,x.ExecutionBinding.AccessPath,x.ExecutionBinding.AccessGrantId } }).SingleOrDefaultAsync(ct)
            ??throw new ArtimationNotFoundException("Run observations were not found in the authorized workspace.");
        var summaries=await RunSummariesAsync(target,current,[jobId],ct);
        var nodes=ObservedNodes(target,current).Where(x=>x.JobId==job.Id);
        var nodeCount=await nodes.CountAsync(ct);
        var nodeRows=await nodes.OrderByDescending(x=>x.State=="Running").ThenByDescending(x=>x.UpdatedAtUtc).ThenBy(x=>x.NodeId).Skip(nodeSkip).Take(100)
            .Select(x=>new ArtimationRunNodeObservation(x.Id,x.NodeId,x.NodeType,x.State,x.ExecutionCount,x.RetryCount,x.IterationCount,x.LastAttemptId,x.FailureCode,x.UpdatedAtUtc,x.MicrosoftAuthenticationActive)).ToArrayAsync(ct);
        var attempts=db.ArtimationJobAttempts.AsNoTracking().Where(x=>x.JobId==job.Id);var attemptCount=await attempts.CountAsync(ct);
        var attemptRows=await attempts.OrderByDescending(x=>x.AttemptNumber).ThenBy(x=>x.Id).Skip(attemptSkip).Take(25)
            .Select(x=>new ArtimationRunAttemptObservation(x.Id,x.AttemptNumber,x.State,x.RunnerInstanceId,x.RunnerApplicationVersion,x.LeaseAcquiredAtUtc,x.LeaseExpiresAtUtc,x.LastHeartbeatAtUtc,x.StartedAtUtc,x.CompletedAtUtc,x.Retryable,x.FailureCode)).ToArrayAsync(ct);
        ArtimationRunProvenance? provenance=null;ArtimationWorkspacePage<ArtimationRunTransitionObservation>? history=null;
        if(current.HasPermission(P.Audit.View))
        {
            var b=job.Binding;provenance=new(b.ActorOrganizationId,b.TargetOrganizationId,b.RequestedByUserId,b.AccessPath,b.AccessGrantId);
            var transitions=db.ArtimationJobTransitions.AsNoTracking().Where(x=>x.JobId==job.Id);var count=await transitions.CountAsync(ct);
            var events=await transitions.OrderByDescending(x=>x.SequenceNumber).ThenBy(x=>x.Id).Skip(transitionSkip).Take(25)
                .Select(x=>new ArtimationRunTransitionObservation(x.Id,x.SequenceNumber,x.FromState,x.ToState,x.ReasonCode,x.AttemptId,x.UserId,x.RunnerInstanceId,x.OccurredAtUtc)).ToArrayAsync(ct);
            history=new(transitionSkip,25,count,events.Select(x=>x with { ReasonCode=ObservationCode(x.ReasonCode)??"transition.recorded" }).ToArray());
        }
        return new(target,job.Id,DateTime.UtcNow,job.State,summaries[job.Id],new(nodeSkip,100,nodeCount,nodeRows.Select(x=>x with { FailureCode=ObservationCode(x.FailureCode) }).ToArray()),
            new(attemptSkip,25,attemptCount,attemptRows.Select(x=>x with { FailureCode=ObservationCode(x.FailureCode) }).ToArray()),provenance,history);
    }
}