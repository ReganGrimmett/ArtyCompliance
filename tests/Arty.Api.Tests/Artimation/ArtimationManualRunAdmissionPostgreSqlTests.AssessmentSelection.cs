using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task Assessment_selection_PostgreSQL_commits_requirements_objectives_job_and_replays_after_restart() => RunAsync(async(f,ct)=>
    {
        var (artifact,assessment)=await SeedAssessmentSelection(f,ct);
        var current=f.Current with {Permissions=f.Current.Permissions.Append(ArtyPermissions.Assessment.View).ToHashSet()};
        Guid job;
        await using(var db=f.OpenTenant())job=(await f.Service().AdmitAssessmentArtifactAsync(db,f.Target,assessment,artifact,"selection-pg",current,ct)).Job.Id;
        await using var restart=f.OpenTenant();var replay=await f.Service().AdmitAssessmentArtifactAsync(restart,f.Target,assessment,artifact,"selection-pg",current,ct);
        Assert.True(replay.WasReplay);Assert.Equal(job,replay.Job.Id);
        Assert.Single(await restart.AssessmentArtifactRequirements.Where(x=>x.AssessmentId==assessment).ToArrayAsync(ct));
        Assert.Single(await restart.Set<AssessmentArtifactRequirementControlBinding>().Where(x=>x.AssessmentId==assessment).ToArrayAsync(ct));
        Assert.Single(await restart.AssessmentRevisions.Where(x=>x.AssessmentId==assessment && x.EventType=="ArtifactCollectionRequirementMaterialized").ToArrayAsync(ct));
        Assert.Single(await restart.ArtimationJobs.ToArrayAsync(ct));Assert.Empty(await restart.ArtifactVersions.ToArrayAsync(ct));
    });
    [Fact]
    public Task Assessment_selection_PostgreSQL_failure_after_requirement_save_rolls_back_all_new_state() => RunAsync(async(f,ct)=>
    {
        var (artifact,assessment)=await SeedAssessmentSelection(f,ct);
        var current=f.Current with {Permissions=f.Current.Permissions.Append(ArtyPermissions.Assessment.View).ToHashSet()};
        Guid before;
        await using(var read=f.OpenTenant())before=(await read.Assessments.SingleAsync(x=>x.Id==assessment,ct)).ConcurrencyToken;
        await using(var db=f.OpenTenant(new SelectionFinalSaveFailure()))
            await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>f.Service().AdmitAssessmentArtifactAsync(db,f.Target,assessment,artifact,"selection-pg-failure",current,ct));
        await using var verify=f.OpenTenant();
        Assert.Empty(await verify.AssessmentArtifactRequirements.Where(x=>x.AssessmentId==assessment).ToArrayAsync(ct));
        Assert.Empty(await verify.Set<AssessmentArtifactRequirementControlBinding>().Where(x=>x.AssessmentId==assessment).ToArrayAsync(ct));
        Assert.Empty(await verify.AssessmentRevisions.Where(x=>x.AssessmentId==assessment && x.EventType=="ArtifactCollectionRequirementMaterialized").ToArrayAsync(ct));
        Assert.Empty(await verify.ArtimationJobs.ToArrayAsync(ct));Assert.Empty(await verify.ArtimationExecutionBindings.ToArrayAsync(ct));Assert.Empty(await verify.ArtimationRunAdmissions.ToArrayAsync(ct));
        Assert.Equal(before,(await verify.Assessments.SingleAsync(x=>x.Id==assessment,ct)).ConcurrencyToken);
    });
    [Fact]
    public Task Artifact_selection_PostgreSQL_commits_exact_job_without_assessment_state_and_recovers_after_restart() => RunAsync(async(f,ct)=>
    {
        var (artifact,assessment) = await SeedAssessmentSelection(f,ct); Guid job;
        await using(var db=f.OpenTenant()) job=(await f.Service().AdmitConfiguredArtifactAsync(db,f.Target,null,artifact,"artifact-selection-pg",f.Current,ct)).Job.Id;
        await using(var changes=f.OpenTenant())
        {
            var config=await changes.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==artifact,ct);
            config.IntegrationConnectionId=null;config.ConcurrencyToken=Guid.NewGuid();await changes.SaveChangesAsync(ct);
        }
        await using var restart=f.OpenTenant();
        var again=await f.Service().AdmitConfiguredArtifactAsync(restart,f.Target,null,artifact,"artifact-selection-pg",f.Current,ct);
        Assert.True(again.WasReplay);Assert.Equal(job,again.Job.Id);Assert.Null(again.Job.AssessmentId);
        Assert.Single(await restart.ArtimationJobs.ToArrayAsync(ct));Assert.Empty(await restart.AssessmentArtifactRequirements.ToArrayAsync(ct));
        Assert.Empty(await restart.AssessmentRevisions.Where(x=>x.AssessmentId==assessment).ToArrayAsync(ct));Assert.Empty(await restart.ArtifactVersions.ToArrayAsync(ct));
    });
    [Fact]
    public Task Assessment_collection_session_PostgreSQL_persists_ordered_actor_bound_receipt_after_restart() => RunAsync(async(f,ct)=>
    {
        var (artifact,assessment)=await SeedAssessmentSelection(f,ct);
        Guid secondArtifact;
        await using(var seed=f.OpenTenant())
        {
            var second=new Artifact{OwnerOrganizationId=f.Target,Name="Second grouped Artifact",ArtifactType="evidence",CollectionMethod="Automatic"};
            seed.Add(second);await seed.SaveChangesAsync(ct);secondArtifact=second.Id;
        }
        var current=f.Current with {Permissions=f.Current.Permissions.Append(ArtyPermissions.Assessment.View).ToHashSet()};
        Guid sessionId;
        await using(var db=f.OpenTenant())
        {
            var service=new AssessmentArtimationCollectionSessionService(db);
            var session=await service.BeginAsync(f.Target,assessment,"assessment-session-pg",[secondArtifact,artifact],current,ct);
            sessionId=session.Id;
            await service.RecordAsync(f.Target,session.Id,artifact,null,"artimation.collection.not_ready",ct);
            await service.RecordAsync(f.Target,session.Id,secondArtifact,null,"artimation.collection.not_ready",ct);
            var sealedSession=await service.SealAsync(f.Target,session.Id,current,ct);
            Assert.Equal(ArtimationAssessmentCollectionSessionStates.Ready,sealedSession.State);
            Assert.False(sealedSession.AuthenticationReuseEnabled);
        }
        await using var restart=f.OpenTenant();
        var recovered=await new AssessmentArtimationCollectionSessionService(restart)
            .ReadAsync(f.Target,assessment,"assessment-session-pg",current,ct);
        Assert.Equal(sessionId,recovered.Id);Assert.Equal(2,recovered.Items.Count);
        Assert.Equal(new[]{artifact,secondArtifact}.OrderBy(value=>value),recovered.Items.OrderBy(value=>value.Ordinal).Select(value=>value.ArtifactId));
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>new AssessmentArtimationCollectionSessionService(restart)
            .ReadAsync(f.Target,assessment,"assessment-session-pg",current with{ActorOrganizationId=Guid.NewGuid()},ct));
    });
    private static async Task<(Guid Artifact,Guid Assessment)> SeedAssessmentSelection(Fixture f,CancellationToken ct)
    {
        await using var db=f.OpenTenant();var actor=ArtifactPublicationContext(f);
        var artifact=new Artifact{OwnerOrganizationId=f.Target,Name="Assessment collection",ArtifactType="evidence",CollectionMethod="Automatic"};
        db.Add(artifact);await db.SaveChangesAsync(ct);var mapping=await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db,artifact,ct);
        var node=await db.Set<FrameworkNode>().SingleAsync(x=>x.Id==mapping.FrameworkNodeId,ct);
        var assessment=new Assessment{Name="Collection acceptance",FrameworkId=mapping.FrameworkId,FrameworkVersionId=mapping.FrameworkVersionId};
        db.AddRange(assessment,new AssessmentFrameworkNode{AssessmentId=assessment.Id,FrameworkVersionId=mapping.FrameworkVersionId,FrameworkNodeId=node.Id,
            LogicalNodeId=node.LogicalNodeId,NodeKey=node.Key,Code=node.Code,Title=node.Title,CanonicalType="Objective",IsAssessable=true});await db.SaveChangesAsync(ct);
        var service=new ArtifactAutomationExperienceTenantService(db);
        var checkpoint=await service.SaveAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,null,new(f.RecipeId,3),actor,ct);
        await service.PublishBindingAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,checkpoint.ConcurrencyToken!.Value,f.RecipeVersionId,actor,ct);
        (await db.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==artifact.Id,ct)).IntegrationConnectionId=f.RuntimeId;
        await db.SaveChangesAsync(ct);return(artifact.Id,assessment.Id);
    }
    private sealed class SelectionFinalSaveFailure:SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(eventData.Context!.ChangeTracker.Entries<ArtimationJob>().Any(x=>x.State==EntityState.Added))throw new DbUpdateConcurrencyException("Synthetic final selection admission failure.");
            return ValueTask.FromResult(result);
        }
    }
}