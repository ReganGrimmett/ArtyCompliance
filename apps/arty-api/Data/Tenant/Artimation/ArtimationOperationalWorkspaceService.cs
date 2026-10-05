using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationWorkspaceAuditItem(Guid Id,string Kind,string EventType,Guid? ObjectId,Guid? VersionId,
    Guid? AssessmentId,Guid? UserId,Guid? ActorOrganizationId,DateTime OccurredAtUtc);
public sealed record ArtimationWorkspaceSettings(Guid TargetOrganizationId,int ProtocolVersion,int ScheduleSweepIntervalSeconds,
    int ScheduleCandidateTimeoutSeconds,bool HasConfiguredApplicabilityPolicy,bool? RequireTechnologyAssociations,
    bool? RequireServiceAgreementAssociations,Guid? ApplicabilityConcurrencyToken,IReadOnlyList<ArtimationWorkflowActionDescriptor> Actions);

public sealed partial class ArtimationOperationalWorkspaceService(TenantDbContext db)
{
    public async Task<ArtimationWorkspacePage<ArtimationScriptDefinitionState>> ScriptsAsync(Guid target,ActiveSecurityContext current,
        int skip=0,int take=25,string? query=null,string? status=null,string sort="key",CancellationToken ct=default)
    {
        ArtimationRecipeWorkspaceAuthority.RequireOwner(current,target,P.Script.View);Page(skip,take,query);
        if(status is not(null or "Draft" or "Published" or "Retired")||sort is not("key" or "updated"))throw Invalid();
        var roots=db.ArtimationScriptDefinitions.AsNoTracking().Where(x=>x.OwnerOrganizationId==target&&
            (x.SourceType=="Organization"||x.SourceType=="Provider"));
        query=query?.Trim().ToLowerInvariant();if(!string.IsNullOrEmpty(query))roots=roots.Where(x=>x.Key.ToLower().Contains(query));
        if(status is not null)roots=roots.Where(x=>x.Status==status);var total=await roots.CountAsync(ct);
        var ordered=sort=="updated"?roots.OrderByDescending(x=>x.UpdatedAtUtc).ThenBy(x=>x.Id):roots.OrderBy(x=>x.Key).ThenBy(x=>x.Id);
        var items=await ordered.Skip(skip).Take(take).Select(x=>new ArtimationScriptDefinitionState(x.Id,x.Key,x.SourceType,
            x.OwnerOrganizationId,x.Status,x.CurrentPublishedVersionNumber,x.DraftBaseVersionNumber,x.DraftContentCiphertext!=null,
            x.ConcurrencyToken,x.CreatedAtUtc,x.UpdatedAtUtc)).ToArrayAsync(ct);return new(skip,take,total,items);
    }
    public async Task<ArtimationWorkspacePage<ArtimationJobState>> RunsAsync(Guid target,ActiveSecurityContext current,
        int skip=0,int take=25,string? state=null,string? runnerType=null,string sort="newest",CancellationToken ct=default)
    {
        ArtimationWorkspaceAuthority.Require(current,target,P.Runs.View);Page(skip,take,null);
        if(state is {Length:>64}||runnerType is {Length:>64}||sort is not("newest" or "oldest"))throw Invalid();
        var jobs=ScopedRuns(target,current);
        if(current.AssessmentId.HasValue)jobs=jobs.Where(x=>x.AssessmentId==current.AssessmentId);
        if(!string.IsNullOrWhiteSpace(state))jobs=jobs.Where(x=>x.State==state);
        if(!string.IsNullOrWhiteSpace(runnerType))jobs=jobs.Where(x=>x.RunnerType==runnerType);
        var total=await jobs.CountAsync(ct);var ordered=sort=="oldest"?jobs.OrderBy(x=>x.CreatedAtUtc).ThenBy(x=>x.Id):jobs.OrderByDescending(x=>x.CreatedAtUtc).ThenBy(x=>x.Id);
        var rows=await ordered.Skip(skip).Take(take).ToArrayAsync(ct);
        var summaries=await RunSummariesAsync(target,current,rows.Select(x=>x.Id).ToArray(),ct);
        return new(skip,take,total,rows.Select(row=>ArtimationJobTenantService.State(row) with { OperationalSummary=summaries.GetValueOrDefault(row.Id), OriginArtifactId=summaries.GetValueOrDefault(row.Id)?.OriginArtifactId }).ToArray());
    }
    public async Task<ArtimationWorkspacePage<ArtimationWorkspaceAuditItem>> AuditAsync(Guid target,ActiveSecurityContext current,
        int skip=0,int take=25,string? eventType=null,string? kind=null,CancellationToken ct=default)
    {
        ArtimationWorkspaceAuthority.Require(current,target,P.Audit.View);Page(skip,take,eventType);
        if(kind is not(null or "Artimation" or "Schedule" or "Run" or "Automation"))throw Invalid();
        var common=db.ArtimationAuditEvents.AsNoTracking().Where(x=>x.TargetOrganizationId==target);
        if(current.AssessmentId.HasValue)common=common.Where(x=>x.AssessmentId==current.AssessmentId);
        var schedules=db.ArtimationRunScheduleAudits.AsNoTracking().Where(x=>x.TargetOrganizationId==target);
        if(current.AssessmentId.HasValue)schedules=schedules.Where(x=>db.ArtimationRunScheduleVersions.Any(v=>
            v.Id==x.ScheduleVersionId&&v.TargetOrganizationId==target&&v.AssessmentId==current.AssessmentId));
        var transitions=db.ArtimationJobTransitions.AsNoTracking().Where(x=>x.Job.TargetOrganizationId==target);
        if(current.AssessmentId.HasValue)transitions=transitions.Where(x=>x.Job.AssessmentId==current.AssessmentId);
        var automationRoots=db.ArtifactDefinitions.AsNoTracking().Where(d=>
            (d.SourceType=="Customer"&&d.SourceOrganizationId==target)||
            (d.SourceType=="Provider"&&d.SourceOrganizationId.HasValue&&d.SourceOrganizationId!=Guid.Empty)||
            ((d.SourceType=="Arty"||d.SourceType=="Framework")&&!d.SourceOrganizationId.HasValue));
        if(db.Database.IsNpgsql())automationRoots=automationRoots.Where(d=>
            d.Versions.Any(v=>v.CollectionMethod=="Automatic"||v.CollectionMethod=="Artimation")||
            (d.DraftDefinitionJson!=null&&(EF.Functions.JsonContains(d.DraftDefinitionJson,"{\"collectionMethod\":\"Automatic\"}")||
                EF.Functions.JsonContains(d.DraftDefinitionJson,"{\"collectionMethod\":\"Artimation\"}"))));
        else automationRoots=automationRoots.Where(d=>
            d.Versions.Any(v=>v.CollectionMethod=="Automatic"||v.CollectionMethod=="Artimation")||
            (d.DraftDefinitionJson!=null&&(d.DraftDefinitionJson.Contains("\"collectionMethod\":\"Automatic\"")||
                d.DraftDefinitionJson.Contains("\"collectionMethod\":\"Artimation\""))));
        var definitions=db.ArtifactDefinitionAuditEvents.AsNoTracking().Where(x=>automationRoots.Any(d=>d.Id==x.ArtifactDefinitionId));
        if(current.AssessmentId.HasValue)definitions=definitions.Where(x=>x.AssessmentId==current.AssessmentId);
        // Scalar identity/type/time metadata only: no arbitrary payloads, variables, script content, paths or credentials.
        var feed=common.Select(x=>new{Id=x.Id,Kind="Artimation",EventType=x.EventType,ObjectId=x.ArtimationDefinitionId??x.ArtimationScriptDefinitionId??x.ConnectionId??x.ExecutionBindingId,
            VersionId=x.ArtimationVersionId??x.ArtimationScriptVersionId??x.ConnectionVersionId,AssessmentId=x.AssessmentId,UserId=x.UserId,
            ActorOrganizationId=(Guid?)x.ActorOrganizationId,OccurredAtUtc=x.OccurredAtUtc})
            .Concat(schedules.Select(x=>new{Id=x.Id,Kind="Schedule",EventType=x.EventType,ObjectId=(Guid?)x.ScheduleId,VersionId=(Guid?)x.ScheduleVersionId,
                AssessmentId=(Guid?)null,UserId=(Guid?)x.UserId,ActorOrganizationId=(Guid?)x.ActorOrganizationId,OccurredAtUtc=x.OccurredAtUtc}))
            .Concat(transitions.Select(x=>new{Id=x.Id,Kind="Run",EventType=x.ReasonCode,ObjectId=(Guid?)x.JobId,VersionId=(Guid?)null,
                AssessmentId=x.Job.AssessmentId,UserId=x.UserId,ActorOrganizationId=(Guid?)x.Job.ExecutionBinding.ActorOrganizationId,OccurredAtUtc=x.OccurredAtUtc}))
            .Concat(definitions.Select(x=>new{Id=x.Id,Kind="Automation",EventType=x.EventType,ObjectId=x.ArtifactDefinitionId,VersionId=x.ArtifactDefinitionVersionId,
                AssessmentId=x.AssessmentId,UserId=x.UserId,ActorOrganizationId=x.ActorOrganizationId,OccurredAtUtc=x.OccurredAtUtc}));
        if(!string.IsNullOrWhiteSpace(eventType))feed=feed.Where(x=>x.EventType==eventType);if(kind is not null)feed=feed.Where(x=>x.Kind==kind);
        var total=await feed.CountAsync(ct);var items=await feed.OrderByDescending(x=>x.OccurredAtUtc).ThenBy(x=>x.Kind).ThenBy(x=>x.Id)
            .Skip(skip).Take(take).Select(x=>new ArtimationWorkspaceAuditItem(x.Id,x.Kind,x.EventType,x.ObjectId,x.VersionId,x.AssessmentId,
                x.UserId,x.ActorOrganizationId,x.OccurredAtUtc)).ToArrayAsync(ct);return new(skip,take,total,items);
    }
    internal async Task<ArtimationWorkspaceSettings> SettingsAsync(Guid target,ActiveSecurityContext current,ArtimationRunScheduleWorkerOptions worker,CancellationToken ct=default)
    {
        ArtimationAutomationWorkspaceService.RequireMutation(current,target,P.Automation.Edit);
        var policy=await db.Set<ArtifactApplicabilitySettings>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target,ct);
        return new(target,Arty.Application.Artimation.Orchestration.ArtimationProtocol.CurrentVersion,worker.IntervalSeconds,worker.CandidateTimeoutSeconds,
            policy is not null,policy?.RequireTechnologyAssociations,policy?.RequireServiceAgreementAssociations,policy?.ConcurrencyToken,
            ArtimationWorkflowActionCatalog.All);
    }
    private static void Page(int skip,int take,string? query){if(skip is <0 or >1000000||take is <1 or >100||query is {Length:>256})throw Invalid();}
    private static ArtimationPolicyException Invalid()=>new("artimation.workspace.query_invalid","Workspace paging/filter/sort request is invalid.");
}