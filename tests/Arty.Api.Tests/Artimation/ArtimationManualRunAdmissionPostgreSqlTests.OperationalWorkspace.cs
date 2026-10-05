using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_operational_workspace_queries_real_runs_scripts_audit_settings_and_runner_registry()=>RunAsync(async(f,ct)=>
    {
        await SeedCaptureAssessmentAsync(f,ct);
        await using var db=f.OpenTenant();
        var admitted=await f.Service().AdmitManualAsync(db,f.Target,f.Command("ops-workspace"),f.Current,ct);
        var permissions=f.Current.Permissions.ToHashSet();permissions.UnionWith([P.Automation.View,P.Automation.Edit,
            P.Script.View,P.Runs.View,P.Audit.View,P.Runner.Admin,ArtyPermissions.Assessment.View,
            Arty.Api.Data.Tenant.Artifacts.ArtifactDefinitionPermissions.Manage]);
        var current=f.Current with{Permissions=permissions,ActorOrganizationId=f.Target,AccessPath=AccessPath.DirectMember,
            AccessGrantId=null,Designation=null};
        var author=ArtimationRequestActorResolver.Require(current,f.Target);
        var script=await new ArtimationScriptTenantService(db,f.OutputProtector).CreateAsync(new("ops-script","Organization",f.Target,author),ct);
        var automationDraft=new ArtifactDefinitionDraft("Unpublished audit automation",null,"workspace.evidence","Required","Automatic",null,"{}",
            null,null,f.RecipeId,f.RecipeVersionId,null,null,[],[]);
        var automation=await new ArtimationAutomationWorkspaceService(db).CreateAsync(f.Target,"ops-unpublished-automation","Customer",automationDraft,current,ct);
        var metadata=f.Audit("workspace.metadata_projection");metadata.MetadataJson="{\"note\":\"do-not-expose\"}";
        metadata.AssessmentId=f.EvidenceAssessmentId;db.Add(metadata);
        var policy=new ArtifactApplicabilitySettings{TargetOrganizationId=f.Target,RequireTechnologyAssociations=true};db.Add(policy);await db.SaveChangesAsync(ct);
        var service=new ArtimationOperationalWorkspaceService(db);
        Assert.Equal(script.Id,Assert.Single((await service.ScriptsAsync(f.Target,current,query:"ops-script",ct:ct)).Items).Id);
        var runs=await service.RunsAsync(f.Target,current with{AssessmentId=f.EvidenceAssessmentId},state:"Queued",ct:ct);
        Assert.Equal(1,runs.TotalCount);Assert.Equal(admitted.Job.Id,Assert.Single(runs.Items).Id);
        var observed=await service.RunStateAsync(f.Target,admitted.Job.Id,current,ct:ct);
        Assert.Equal(f.Target,observed.TargetOrganizationId);Assert.Equal(f.RecipeVersionId,observed.Summary.RecipeVersionId);
        Assert.NotNull(observed.Provenance);Assert.Equal(f.Target,observed.Provenance.TargetOrganizationId);
        Assert.Equal(observed.Summary,Assert.Single(runs.Items).OperationalSummary);
        var noAudit=await service.RunStateAsync(f.Target,admitted.Job.Id,current with{Permissions=new HashSet<string>{P.Runs.View}},ct:ct);
        Assert.Null(noAudit.Provenance);Assert.Null(noAudit.Transitions);Assert.Null(noAudit.Summary.ArtifactName);Assert.Null(noAudit.Summary.EvidenceState);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.RunStateAsync(f.Target,admitted.Job.Id,current with{AssessmentId=Guid.NewGuid()},ct:ct));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>service.RunStateAsync(f.ForeignTarget,admitted.Job.Id,current,ct:ct));
        Assert.Empty((await service.RunsAsync(f.Target,current with{AssessmentId=Guid.NewGuid()},ct:ct)).Items);
        var legacy=new ArtimationJobTenantService(f.Authority);var originalActor=ArtimationRequestActorResolver.Require(f.Current,f.Target);var otherScope=Guid.NewGuid();
        Assert.Empty(await legacy.ListAsync(db,f.Target,originalActor,25,ct,otherScope));
        Assert.Equal(404,(await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>legacy.GetAsync(db,f.Target,admitted.Job.Id,originalActor,ct,otherScope))).StatusCode);
        Assert.Equal(404,(await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>legacy.CancelAsync(db,f.Target,
            new(admitted.Job.Id,admitted.Job.ConcurrencyToken,originalActor){AssessmentScopeId=otherScope},ct))).StatusCode);
        Assert.Equal(404,(await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>legacy.CreateAsync(db,f.Target,
            new(admitted.Job.ExecutionBindingId,"ops-other-assessment",null,null,null,originalActor){AssessmentScopeId=otherScope},ct))).StatusCode);
        var draftAudit=await service.AuditAsync(f.Target,current,eventType:"artifact_definition.draft_saved",kind:"Automation",ct:ct);
        Assert.Equal(1,draftAudit.TotalCount);Assert.Equal(automation.Id,Assert.Single(draftAudit.Items).ObjectId);
        var audit=await service.AuditAsync(f.Target,current,ct:ct);Assert.True(audit.TotalCount>0);
        Assert.Contains(audit.Items,x=>x.Kind=="Run");
        var filtered=await service.AuditAsync(f.Target,current,eventType:metadata.EventType,kind:"Artimation",ct:ct);
        Assert.Equal(1,filtered.TotalCount);Assert.DoesNotContain("do-not-expose",JsonSerializer.Serialize(filtered));
        var scopedAudit=await service.AuditAsync(f.Target,current with{AssessmentId=f.EvidenceAssessmentId},ct:ct);
        Assert.Contains(scopedAudit.Items,x=>x.Id==metadata.Id);
        var settings=await service.SettingsAsync(f.Target,current,new ArtimationRunScheduleWorkerOptions{IntervalSeconds=37},ct);
        Assert.True(settings.RequireTechnologyAssociations);Assert.Equal(policy.ConcurrencyToken,settings.ApplicabilityConcurrencyToken);
        await using var central=await f.ControlPlanes.OpenAsync(ct);
        var enrolled=await SeedWorkloadConsumptionAsync(f,central.Db,ct);
        var runners=await new ArtimationRunnerWorkspaceService(central.Db).ListAsync(f.Target,current,ct:ct);
        var runner=Assert.Single(runners.Items);Assert.Equal(enrolled.Registration.RunnerInstanceId,runner.RunnerInstanceId);Assert.True(runner.WorkloadEnrolled);
        await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>new ArtimationRunnerWorkspaceService(central.Db).ListAsync(f.ForeignTarget,current,ct:ct));
        Assert.False(db.ChangeTracker.HasChanges());Assert.False(db.Database.HasPendingModelChanges());
    });
}