using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;
public sealed class AssessmentArtimationSelectionTests
{
    [Fact]
    public async Task Selection_resolves_pins_materializes_exact_objectives_and_replays_without_duplicate_evidence()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var s = await Seed(f);
        var choices = await new AssessmentArtimationCollectionResolver(f.Db).ReadAsync(f.Target, s.Assessment.Id, f.Current);
        Assert.True(Assert.Single(choices.Items).Available);
        var first = await f.Service.AdmitAssessmentArtifactAsync(f.Db, f.Target, s.Assessment.Id, s.Artifact.Id, "selection-once", f.Current);
        var changedDefaults = await f.Db.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==s.Artifact.Id);
        changedDefaults.IntegrationConnectionId=null; changedDefaults.ConcurrencyToken=Guid.NewGuid();await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();
        var again = await f.Service.AdmitAssessmentArtifactAsync(f.Db, f.Target, s.Assessment.Id, s.Artifact.Id, "selection-once", f.Current);
        Assert.False(first.WasReplay); Assert.True(again.WasReplay); Assert.Equal(first.Job.Id, again.Job.Id);
        var requirement = Assert.Single(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());
        Assert.Equal(s.Artifact.Id, requirement.ArtifactId); Assert.Equal(s.Artifact.ArtifactDefinitionVersionId, requirement.ArtifactDefinitionVersionId);
        Assert.Equal(f.Recipe.ArtimationVersionId, requirement.ArtimationVersionId);
        Assert.Single(await f.Db.Set<AssessmentArtifactRequirementControlBinding>().ToArrayAsync());
        Assert.Single(await f.Db.AssessmentRevisions.Where(x => x.EventType == "ArtifactCollectionRequirementMaterialized").ToArrayAsync());
        Assert.Single(await f.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
        Assert.Null((await f.Db.Artifacts.SingleAsync(x=>x.Id==s.Artifact.Id)).CurrentVersionId);
    }
    [Theory]
    [InlineData("manual")][InlineData("archived")][InlineData("deleted")][InlineData("finalized")]
    [InlineData("no-connection")][InlineData("foreign-connection")][InlineData("disabled-connection")]
    [InlineData("no-binding")][InlineData("mapping-removed")][InlineData("pending-approval")][InlineData("unpublished-objective")]
    public async Task Invalid_selection_does_not_create_requirements_jobs_or_evidence(string cause)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f, cause == "finalized");
        s = new(await f.Db.Assessments.SingleAsync(x=>x.Id==s.Assessment.Id),await f.Db.Artifacts.SingleAsync(x=>x.Id==s.Artifact.Id),await f.Db.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==s.Artifact.Id));
        switch(cause)
        {
            case "manual": s.Artifact.CollectionMethod="Manual"; break;
            case "archived": s.Artifact.IsArchived=true; break;
            case "deleted": s.Artifact.IsDeleted=true; break;
            case "finalized": break;
            case "pending-approval": s.Artifact.PublicationState="PendingApproval"; break;
            case "no-connection": s.Config.IntegrationConnectionId=null; break;
            case "foreign-connection": s.Config.IntegrationConnectionId=Guid.NewGuid(); break;
            case "disabled-connection": (await f.Db.ArtimationConnections.SingleAsync(x=>x.Id==f.Connection.ConnectionId)).Status="Disabled"; break;
            case "no-binding": s.Config.ArtimationVersionId=null; break;
            case "unpublished-objective":
                var changed = await f.Db.OrganizationArtifactObjectiveMappings.SingleAsync(); changed.LogicalNodeId=Guid.NewGuid();
                f.Db.AssessmentFrameworkNodes.Add(new(){AssessmentId=s.Assessment.Id,FrameworkVersionId=s.Assessment.FrameworkVersionId!.Value,
                    LogicalNodeId=changed.LogicalNodeId,NodeKey="new-objective",Code="NEW.1",CanonicalType="Objective",IsAssessable=true});break;
            case "mapping-removed": f.Db.RemoveRange(await f.Db.OrganizationArtifactObjectiveMappings.ToArrayAsync()); break;
        }
        await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>f.Service.AdmitAssessmentArtifactAsync(f.Db,f.Target,s.Assessment.Id,s.Artifact.Id,"invalid-selection",f.Current));
        Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync()); Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
    }
    [Theory]
    [InlineData("wrong-target")][InlineData("wrong-assessment-grant")][InlineData("external")][InlineData("no-collect")]
    public async Task Selection_denies_invalid_actor_authority(string cause)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var actor = cause switch { "wrong-target"=>f.Current with {TargetOrganizationId=Guid.NewGuid()},
            "wrong-assessment-grant"=>f.Current with {AssessmentId=Guid.NewGuid()}, "external"=>f.Current with {AccessPath=AccessPath.ExternalGrant},
            _=>f.Current with {Permissions=new HashSet<string>(f.Current.Permissions.Where(x=>x!=P.Collection.Collect))} };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.AdmitAssessmentArtifactAsync(f.Db,f.Target,s.Assessment.Id,s.Artifact.Id,"invalid-actor",actor));
        Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
    }
    [Fact]
    public async Task Existing_historical_requirement_cannot_be_repointed()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s=await Seed(f);
        f.Db.AssessmentArtifactRequirements.Add(new(){AssessmentId=s.Assessment.Id,ArtifactDefinitionId=s.Artifact.ArtifactDefinitionId!.Value,
            ArtifactDefinitionVersionId=Guid.NewGuid(),ArtimationDefinitionId=f.Recipe.ArtimationDefinitionId,ArtimationVersionId=Guid.NewGuid()});
        await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();var before=await f.Db.AssessmentArtifactRequirements.AsNoTracking().SingleAsync();
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>f.Service.AdmitAssessmentArtifactAsync(f.Db,f.Target,s.Assessment.Id,s.Artifact.Id,"historical",f.Current));
        Assert.Equal(before.ArtifactDefinitionVersionId,(await f.Db.AssessmentArtifactRequirements.SingleAsync()).ArtifactDefinitionVersionId);
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
    }
    [Fact]
    public async Task Governed_default_selection_is_audited_and_stale_foreign_connections_are_denied()
    {
        await using var f=await ArtimationManualAdmissionFixture.CreateAsync();var s=await Seed(f);
        var current=f.Current with {Permissions=new HashSet<string>(f.Current.Permissions.Concat(new[]{P.Automation.Edit,ArtyPermissions.Artifact.Upload}))};
        var initial=await f.Db.OrganizationArtifactConfigurations.SingleAsync(x=>x.ArtifactId==s.Artifact.Id);
        initial.IntegrationConnectionId=null;await f.Db.SaveChangesAsync();
        var service=new ArtifactAutomationExperienceTenantService(f.Db);
        var selected=await service.SetCollectionConnectionAsync(f.Target,s.Artifact.Id,s.Config.ConcurrencyToken,f.Connection.ConnectionId,f.Source.Authority,current);
        Assert.Equal(f.Connection.ConnectionId,selected.ConnectionId);
        Assert.Single(await f.Db.ArtimationAuditEvents.Where(x=>x.EventType=="artimation.artifact_collection.connection_selected").ToArrayAsync());
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.SetCollectionConnectionAsync(f.Target,s.Artifact.Id,Guid.NewGuid(),f.Connection.ConnectionId,f.Source.Authority,current));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.SetCollectionConnectionAsync(f.Target,s.Artifact.Id,selected.ConcurrencyToken,Guid.NewGuid(),f.Source.Authority,current));
    }
    [Theory]
    [InlineData("initialVariablesJson")][InlineData("recipeVersionId")][InlineData("connectionId")]
    public void Normal_collection_contract_rejects_runtime_configuration(string field)
    {
        var json=JsonSerializer.Serialize(new Dictionary<string,object>{{"idempotencyKey","selection-contract"},{"artifactIds",new[]{Guid.NewGuid()}},{field,"forbidden"}});
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<Arty.Api.Endpoints.AssessmentArtimationCollectionEndpoints.SelectionRequest>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
    private sealed record State(Assessment Assessment,Artifact Artifact,OrganizationArtifactConfiguration Config);
    private static async Task<State> Seed(ArtimationManualAdmissionFixture f, bool finalized = false)
    {
        var mapping=await f.Db.ArtifactDefinitionFrameworkMappings.SingleAsync(x=>x.ArtifactDefinitionVersionId==f.Artifact.VersionId);
        var assessment=new Assessment{Name="Selection Assessment",IsFinalized=finalized,FrameworkId=mapping.FrameworkId,FrameworkVersionId=mapping.FrameworkVersionId};
        var artifact=new Artifact{Name="Mapped automatic Artifact",ArtifactType="identity.conditional_access",CollectionMethod="Automatic",
            OwnerOrganizationId=f.Target,OwnershipKind="Organization",ArtifactDefinitionId=f.Artifact.ArtifactDefinitionId,ArtifactDefinitionVersionId=f.Artifact.VersionId};
        var config=new OrganizationArtifactConfiguration{ArtifactId=artifact.Id,TargetOrganizationId=f.Target,CreatedByUserId=f.Current.UserId,
            AutomationConfigurationJson=JsonSerializer.Serialize(new {artifactAutomationUi=new{recipeId=f.Recipe.ArtimationDefinitionId,wizardStep=0}})};
        f.Db.AddRange(assessment,artifact,config,new AssessmentFrameworkNode{AssessmentId=assessment.Id,FrameworkVersionId=mapping.FrameworkVersionId,
            LogicalNodeId=mapping.LogicalNodeId!.Value,NodeKey="selection-objective",Code="MANUAL.1",Title="Selection objective",CanonicalType="Objective",IsAssessable=true},
            new OrganizationArtifactObjectiveMapping{ArtifactId=artifact.Id,TargetOrganizationId=f.Target,FrameworkId=mapping.FrameworkId,
                FrameworkVersionId=mapping.FrameworkVersionId,FrameworkNodeId=Guid.NewGuid(),LogicalNodeId=mapping.LogicalNodeId.Value});
        await f.Db.SaveChangesAsync();
        var publisher=f.Current with {Permissions=new HashSet<string>(f.Current.Permissions.Concat(new[]{P.Automation.Edit,P.Automation.Publish,
            ArtyPermissions.Artifact.Upload,ArtifactDefinitionPermissions.Manage,ArtifactDefinitionPermissions.Publish}))};
        var receipt=await new ArtifactAutomationExperienceTenantService(f.Db).PublishBindingAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,
            config.ConcurrencyToken,f.Recipe.ArtimationVersionId,publisher);
        config.IntegrationConnectionId=f.Connection.ConnectionId;await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();
        return new(assessment,artifact,config);
    }
}