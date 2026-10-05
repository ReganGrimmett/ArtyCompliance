using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed record ArtimationWorkspacePage<T>(int Skip, int Take, int TotalCount, IReadOnlyList<T> Items);
public sealed record ArtimationArtifactAutomationItem(Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId,
    string Key, string Name, string SourceType, Guid? SourceOrganizationId, string Status, int VersionNumber,
    Guid RecipeId, Guid RecipeVersionId, string ArtifactFingerprint, bool CanConfigure, bool CanPublish);
public sealed record ArtimationWorkspaceOverview(Guid TargetOrganizationId, Guid? AssessmentId, DateTime AsOfUtc,
    int AutomationCount, int? RunCount, int? ActiveRunCount, int? ConnectionCount, int? ScheduleCount, int? EvidenceCount)
{
    public int? FailedRunCount { get; init; }
    public int? RetryingRunCount { get; init; }
    public int ActiveScheduleCount { get; init; }
    public ArtifactAutomationNextSchedule? NextSchedule { get; init; }
}
public sealed record ArtimationEvidenceFreshnessItem(Guid ArtifactId, Guid? ArtifactVersionId, string Name,
    Guid? ArtifactDefinitionId, Guid? ArtifactDefinitionVersionId, string? StorageState, string FreshnessState,
    DateTime? EvidenceObservedAtUtc, DateTime? FreshUntilUtc, DateTime? ExpiresAtUtc);

public sealed partial class ArtimationTargetWorkspaceService(TenantDbContext db, TimeProvider? clock = null)
{
    private DateTime Now => (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
    public async Task<ArtimationWorkspacePage<ArtimationArtifactAutomationItem>> AutomationsAsync(Guid target,
        ActiveSecurityContext current, int skip=0, int take=25, string? query=null, string? status=null,
        string sort="key", CancellationToken ct=default)
    {
        RequireAutomation(current,target); RequirePage(skip,take);
        query=query?.Trim().ToLowerInvariant(); status=string.IsNullOrWhiteSpace(status)?null:status.Trim();
        if(query is {Length:>256} || status is not(null or "Draft" or "Published" or "Retired") || sort is not("key" or "name")) throw Invalid();
        var versions=AutomationVersions(target,current);
        if(query is {Length:>0}) versions=versions.Where(x=>x.Definition.Key.Contains(query)||x.Name.ToLower().Contains(query));
        if(status is not null) versions=versions.Where(x=>x.Definition.Status==status);
        var total=await versions.CountAsync(ct);
        var ordered=sort=="name"?versions.OrderBy(x=>x.Name).ThenBy(x=>x.Id):versions.OrderBy(x=>x.Definition.Key).ThenBy(x=>x.Id);
        var selected=await ordered.Include(x=>x.Definition).Skip(skip).Take(take).ToArrayAsync(ct);
        return new(skip,take,total,selected.Select(x=>AutomationItem(target,current,x)).ToArray());
    }
    public async Task<ArtimationArtifactAutomationItem> AutomationAsync(Guid target, Guid definitionId, Guid versionId,
        ActiveSecurityContext current, CancellationToken ct=default)
    {
        RequireAutomation(current,target);
        var version=await AutomationVersions(target,current).Include(x=>x.Definition).SingleOrDefaultAsync(x=>
            x.ArtifactDefinitionId==definitionId&&x.Id==versionId,ct)??throw new ArtimationNotFoundException("Automation binding was not found in the authorized workspace.");
        return AutomationItem(target,current,version);
    }
    public async Task<ArtimationWorkspaceOverview> OverviewAsync(Guid target, ActiveSecurityContext current, CancellationToken ct=default)
    {
        RequireAutomation(current,target);
        var count=await AutomationVersions(target,current).CountAsync(ct);
        int? runs=null,active=null,connections=null,schedules=null,evidence=null,failed=null,retrying=null;
        if(ArtimationPermissionCatalog.IsGranted(current.Permissions,P.Runs.View))
        {
            var jobs=db.ArtimationJobs.AsNoTracking().Where(x=>x.TargetOrganizationId==target && x.ExecutionBinding.TargetOrganizationId==target && x.ExecutionId==x.ExecutionBinding.ExecutionId);
            if(current.AssessmentId.HasValue) jobs=jobs.Where(x=>x.AssessmentId==current.AssessmentId);
            runs=await jobs.CountAsync(ct);
            active=await jobs.CountAsync(x=>x.State=="Queued"||x.State=="Dispatching"||x.State=="Running"||x.State=="ReviewPending",ct);
            failed=await jobs.CountAsync(x=>x.State=="Failed"||x.State=="TimedOut",ct);
            retrying=await jobs.CountAsync(x=>x.AttemptCount>1&&(x.State=="Queued"||x.State=="Dispatching"||x.State=="Running"),ct);
        }
        // Connections are Organization configuration, not Assessment-scoped counts.
        if(!current.AssessmentId.HasValue&&ArtimationPermissionCatalog.IsGranted(current.Permissions,P.Connection.View))
            connections=await db.ArtimationConnections.AsNoTracking().CountAsync(x=>x.TargetOrganizationId==target,ct);
        var schedulesQuery=db.ArtimationRunSchedules.AsNoTracking().Where(x=>x.TargetOrganizationId==target);
        if(current.AssessmentId.HasValue) schedulesQuery=schedulesQuery.Where(x=>db.ArtimationRunScheduleVersions.Any(v=>
            v.TargetOrganizationId==target&&v.ScheduleId==x.Id&&v.VersionNumber==x.CurrentVersionNumber&&v.AssessmentId==current.AssessmentId));
        schedules=await schedulesQuery.CountAsync(ct);
        var currentSchedules=from root in schedulesQuery
            join version in db.ArtimationRunScheduleVersions.AsNoTracking() on root.Id equals version.ScheduleId
            where version.TargetOrganizationId==target && version.VersionNumber==root.CurrentVersionNumber
            select new { Root=root, Version=version };
        var activeSchedules=await currentSchedules.CountAsync(x=>x.Root.Status=="Active",ct);
        var nextSchedule=await currentSchedules.Where(x=>x.Root.Status=="Active"&&x.Root.CursorInitialized&&
            x.Root.CursorVersionNumber==x.Root.CurrentVersionNumber&&x.Root.NextOccurrenceUtc.HasValue&&x.Root.NextEvaluationAtUtc.HasValue)
            .OrderBy(x=>x.Root.NextOccurrenceUtc).ThenBy(x=>x.Root.Id)
            .Select(x=>new ArtifactAutomationNextSchedule(x.Root.Id,x.Version.Name,x.Root.NextOccurrenceUtc!.Value,x.Version.TimeZoneId)).FirstOrDefaultAsync(ct);
        if(ArtimationPermissionCatalog.IsGranted(current.Permissions,P.Evidence.View)&&current.HasPermission(ArtyPermissions.Artifact.View))
        {
            var artifacts=EvidenceArtifacts(target,current);
            if(current.AssessmentId.HasValue)
                evidence=await artifacts.CountAsync(a=>db.ArtifactVersions.Any(v=>v.ArtifactId==a.Id&&v.Id==
                    (db.AssessmentArtifactAssociations.Where(x=>x.AssessmentId==current.AssessmentId&&x.ArtifactId==a.Id&&
                        x.ArtifactOwnerOrganizationId==target&&x.IsActive).Select(x=>x.ArtifactVersionId).FirstOrDefault()??a.CurrentVersionId)),ct);
            else evidence=await artifacts.CountAsync(a=>db.ArtifactVersions.Any(v=>v.ArtifactId==a.Id&&v.Id==a.CurrentVersionId),ct);
        }
        return new(target,current.AssessmentId,Now,count,runs,active,connections,schedules,evidence) { FailedRunCount=failed, RetryingRunCount=retrying, ActiveScheduleCount=activeSchedules, NextSchedule=nextSchedule };
    }
    public async Task<ArtimationWorkspacePage<ArtimationEvidenceFreshnessItem>> FreshnessAsync(Guid target,
        ActiveSecurityContext current, int skip=0,int take=25,string? query=null,CancellationToken ct=default)
    {
        ArtimationWorkspaceAuthority.Require(current,target,P.Evidence.View);
        if(!current.HasPermission(ArtyPermissions.Artifact.View)) throw new UnauthorizedAccessException();
        RequirePage(skip,take); query=query?.Trim().ToLowerInvariant(); if(query is {Length:>256}) throw Invalid();
        var artifacts=EvidenceArtifacts(target,current);
        if(query is {Length:>0}) artifacts=artifacts.Where(x=>x.Name.ToLower().Contains(query));
        var count=await artifacts.CountAsync(ct);
        var selected=await artifacts.OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip(skip).Take(take).ToArrayAsync(ct);
        var rows=new List<ArtimationEvidenceFreshnessItem>(selected.Length); var now=Now;
        foreach(var artifact in selected)
        {
            Guid? versionId=artifact.CurrentVersionId;
            if(current.AssessmentId.HasValue)
            {
                var association=await db.AssessmentArtifactAssociations.AsNoTracking().SingleOrDefaultAsync(x=>
                    x.AssessmentId==current.AssessmentId&&x.ArtifactId==artifact.Id&&x.ArtifactOwnerOrganizationId==target&&x.IsActive,ct);
                if(association is not null) versionId=association.ArtifactVersionId??artifact.CurrentVersionId;
            }
            var version=versionId.HasValue?await db.ArtifactVersions.AsNoTracking().SingleOrDefaultAsync(x=>
                x.Id==versionId&&x.ArtifactId==artifact.Id,ct):null;
            if(versionId.HasValue&&version is null) throw Invalid();
            var state=version is null?"Missing":ArtifactFreshnessEvaluator.Evaluate(new(version.EvidenceObservedAtUtc,version.FreshUntilUtc,version.ExpiresAtUtc),now);
            rows.Add(new(artifact.Id,version?.Id,artifact.Name,artifact.ArtifactDefinitionId,artifact.ArtifactDefinitionVersionId,
                version?.StorageState,state,version?.EvidenceObservedAtUtc,version?.FreshUntilUtc,version?.ExpiresAtUtc));
        }
        return new(skip,take,count,rows);
    }
    private IQueryable<ArtifactDefinitionVersion> AutomationVersions(Guid target,ActiveSecurityContext current)
    {
        var versions=BaseAutomationVersions(target);
        if(current.AssessmentId.HasValue) return versions.Where(x=>db.AssessmentArtifactRequirements.Any(r=>
            r.AssessmentId==current.AssessmentId&&r.ArtifactDefinitionId==x.ArtifactDefinitionId&&r.ArtifactDefinitionVersionId==x.Id));
        return versions.Where(x=>x.VersionNumber==x.Definition.CurrentPublishedVersionNumber);
    }
    private IQueryable<ArtifactDefinitionVersion> BaseAutomationVersions(Guid target) => db.ArtifactDefinitionVersions.AsNoTracking().Where(x=>
            (x.CollectionMethod=="Automatic"||x.CollectionMethod=="Artimation")&&x.ArtimationDefinitionId.HasValue&&
            x.ArtimationDefinitionId!=Guid.Empty&&x.ArtimationVersionId.HasValue&&x.ArtimationVersionId!=Guid.Empty&&
            ((x.Definition.SourceType=="Customer"&&x.Definition.SourceOrganizationId==target)||
             (x.Definition.SourceType=="Provider"&&x.Definition.SourceOrganizationId.HasValue&&x.Definition.SourceOrganizationId!=Guid.Empty)||
             ((x.Definition.SourceType=="Arty"||x.Definition.SourceType=="Framework")&&!x.Definition.SourceOrganizationId.HasValue)));
    private IQueryable<Artifact> EvidenceArtifacts(Guid target,ActiveSecurityContext current)
    {
        // No classification-specific visibility grant exists here. Fail closed
        // rather than treating a sensitive classification label as authority.
        var query=db.Artifacts.AsNoTracking().Where(x=>x.OwnerOrganizationId==target&&!x.IsDeleted&&!x.IsArchived&&
            x.AccessClassification=="Standard"&&(x.CollectionMethod=="Automatic"||x.CollectionMethod=="Artimation"));
        if(current.AssessmentId.HasValue) query=query.Where(x=>(x.AssessmentId==current.AssessmentId&&!db.AssessmentArtifactAssociations.Any(a=>a.AssessmentId==current.AssessmentId&&a.ArtifactId==x.Id))||
            db.AssessmentArtifactAssociations.Any(a=>a.AssessmentId==current.AssessmentId&&a.ArtifactId==x.Id&&a.ArtifactOwnerOrganizationId==target&&a.IsActive));
        return query;
    }
    private static ArtimationArtifactAutomationItem AutomationItem(Guid target,ActiveSecurityContext current,ArtifactDefinitionVersion version)
    {
        var root=version.Definition;
        var ownerScope=!current.AssessmentId.HasValue&&((root.SourceType=="Customer"&&root.SourceOrganizationId==target&&current.ActorOrganizationId==target)||
            (root.SourceType=="Provider"&&root.SourceOrganizationId==current.ActorOrganizationId&&current.ActorOrganizationId!=target));
        var editable=ownerScope&&root.Status!="Retired"&&current.HasPermission(ArtifactDefinitionPermissions.Manage)&&
            ArtimationPermissionCatalog.IsGranted(current.Permissions,P.Automation.Edit);
        var publish=editable&&current.HasPermission(ArtifactDefinitionPermissions.Publish)&&
            ArtimationPermissionCatalog.IsGranted(current.Permissions,P.Automation.Publish);
        return new(root.Id,version.Id,root.Key,version.Name,root.SourceType,root.SourceOrganizationId,root.Status,version.VersionNumber,
            version.ArtimationDefinitionId!.Value,version.ArtimationVersionId!.Value,version.Fingerprint,editable,publish);
    }
    private static void RequireAutomation(ActiveSecurityContext current,Guid target)
    { ArtimationWorkspaceAuthority.Require(current,target,P.Automation.View); if(!current.HasPermission(ArtifactDefinitionPermissions.View)) throw new UnauthorizedAccessException(); }
    private static void RequirePage(int skip,int take) {if(skip is <0 or >1000000||take is <1 or >100)throw Invalid();}
    private static ArtimationPolicyException Invalid()=>new("artimation.workspace.invalid","Workspace request or persisted evidence state is invalid.");
}
