using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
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
    public Task Assessment_selection_PostgreSQL_advances_to_current_publication_and_retains_historical_pins() => RunAsync(async(f,ct)=>
    {
        var (artifact,assessment)=await SeedAssessmentSelection(f,ct);
        var current=f.Current with {Permissions=f.Current.Permissions.Append(ArtyPermissions.Assessment.View).ToHashSet()};
        Guid originalPublication;Guid originalRecipe;
        await using(var first=f.OpenTenant())
        {
            var admitted=await f.Service().AdmitAssessmentArtifactAsync(first,f.Target,assessment,artifact,"selection-pg-original",current,ct);
            var admission=await first.ArtimationRunAdmissions.SingleAsync(x=>x.Id==admitted.AdmissionId,ct);
            originalPublication=admission.ArtifactDefinitionVersionId;originalRecipe=admission.ArtimationVersionId;
        }
        Guid currentPublication;Guid currentRecipe;
        await using(var update=f.OpenTenant())
        {
            var config=await update.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==artifact,ct);
            var root=await update.ArtimationDefinitions.SingleAsync(x=>x.Id==config.ArtimationDefinitionId,ct);
            var recipes=new ArtimationRecipeTenantService(update);
            var saved=await recipes.SaveDraftAsync(new(root.Id,root.ConcurrencyToken,new("Updated Assessment collection",null,
                ArtimationWorkflowSchemaVersions.Graph,f.CaptureRunnerType,"microsoft.graph",
                """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
                ["Commercial"],["graph.microsoft.com"]),new(f.UserId,f.Target,f.Target,"DirectMember",null,null)),ct);
            var published=await recipes.PublishAsync(new(root.Id,saved.ConcurrencyToken,new(f.UserId,f.Target,f.Target,"DirectMember",null,null)),ct);
            var item=await update.Artifacts.SingleAsync(x=>x.Id==artifact,ct);
            var receipt=await new ArtifactAutomationExperienceTenantService(update).PublishBindingAsync(f.Target,artifact,item.ConcurrencyToken,
                config.ConcurrencyToken,published.ArtimationVersionId,ArtifactPublicationContext(f),ct);
            currentPublication=receipt.ArtifactDefinitionVersionId;currentRecipe=published.ArtimationVersionId;
        }
        await using(var second=f.OpenTenant())
        {
            var admitted=await f.Service().AdmitAssessmentArtifactAsync(second,f.Target,assessment,artifact,"selection-pg-current",current,ct);
            var admission=await second.ArtimationRunAdmissions.SingleAsync(x=>x.Id==admitted.AdmissionId,ct);
            Assert.Equal(currentPublication,admission.ArtifactDefinitionVersionId);
            Assert.Equal(currentRecipe,admission.ArtimationVersionId);
        }
        await using var restart=f.OpenTenant();
        var requirement=await restart.AssessmentArtifactRequirements.SingleAsync(x=>x.AssessmentId==assessment,ct);
        Assert.Equal(currentPublication,requirement.ArtifactDefinitionVersionId);Assert.Equal(currentRecipe,requirement.ArtimationVersionId);
        var admissions=await restart.ArtimationRunAdmissions.OrderBy(x=>x.CreatedAtUtc).ToArrayAsync(ct);
        Assert.Equal(originalPublication,admissions[0].ArtifactDefinitionVersionId);Assert.Equal(originalRecipe,admissions[0].ArtimationVersionId);
        Assert.Equal(currentPublication,admissions[1].ArtifactDefinitionVersionId);Assert.Equal(currentRecipe,admissions[1].ArtimationVersionId);
        Assert.Equal(2,await restart.Set<AssessmentArtifactRequirementControlBinding>().CountAsync(x=>x.AssessmentId==assessment,ct));
        Assert.Single(await restart.AssessmentRevisions.Where(x=>x.AssessmentId==assessment && x.EventType=="ArtifactCollectionRequirementAdvanced").ToArrayAsync(ct));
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
        var checkpoint=await service.CreateRecipeAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,null,actor,ct);
        var destination=await db.ArtimationDefinitions.SingleAsync(x=>x.Id==checkpoint.Draft.RecipeId,ct);
        var source=await db.ArtimationDefinitions.AsNoTracking().SingleAsync(x=>x.Id==f.RecipeId,ct);
        var copied=await service.CopyRecipeBaselineAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,checkpoint.ConcurrencyToken!.Value,
            destination.ConcurrencyToken,source.Id,source.ConcurrencyToken,actor,ct);
        var recipe=await new ArtimationRecipeTenantService(db).PublishAsync(new(destination.Id,copied.ConcurrencyToken,
            new(f.UserId,f.Target,f.Target,"DirectMember",null,null)),ct);
        await service.PublishBindingAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,checkpoint.ConcurrencyToken.Value,recipe.ArtimationVersionId,actor,ct);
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
