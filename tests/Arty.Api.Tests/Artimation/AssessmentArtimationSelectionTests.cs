using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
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
        Assert.Equal(s.Config.ArtimationVersionId, requirement.ArtimationVersionId);
        Assert.Single(await f.Db.Set<AssessmentArtifactRequirementControlBinding>().ToArrayAsync());
        Assert.Single(await f.Db.AssessmentRevisions.Where(x => x.EventType == "ArtifactCollectionRequirementMaterialized").ToArrayAsync());
        Assert.Single(await f.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
        Assert.Null((await f.Db.Artifacts.SingleAsync(x=>x.Id==s.Artifact.Id)).CurrentVersionId);
    }
    [Fact]
    public async Task Ambiguous_approved_Connections_require_saved_default_and_never_auto_select()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var config = await f.Db.OrganizationArtifactConfigurations.SingleAsync(x => x.ArtifactId == s.Artifact.Id);
        config.IntegrationConnectionId = null; await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        var preview = await new AssessmentArtimationCollectionResolver(f.Db).ReadArtifactAsync(f.Target, s.Artifact.Id, f.Current);
        Assert.False(preview.Available); Assert.Contains("one approved Connection",preview.UnavailableReason);
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitConfiguredArtifactAsync(f.Db, f.Target, null, s.Artifact.Id, "ambiguous-default", f.Current));
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
    }    [Theory]
    [InlineData("manual")][InlineData("archived")][InlineData("deleted")][InlineData("finalized")]
    [InlineData("foreign-connection")][InlineData("disabled-connection")]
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
    public async Task Existing_open_requirement_advances_to_the_Artifacts_current_publication_with_an_audited_revision()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var first = await f.Service.AdmitAssessmentArtifactAsync(f.Db, f.Target, s.Assessment.Id, s.Artifact.Id, "pinned-publication-first", f.Current);
        var requirement = await f.Db.AssessmentArtifactRequirements.AsNoTracking().SingleAsync();
        var originalArtifactVersionId = requirement.ArtifactDefinitionVersionId;
        var originalRecipeVersionId = requirement.ArtimationVersionId;
        var satisfiedRequirement = await f.Db.AssessmentArtifactRequirements.SingleAsync();
        satisfiedRequirement.Status = AssessmentArtifactRequirementStatuses.Satisfied;
        satisfiedRequirement.SatisfiedAtUtc = DateTime.UtcNow;
        await f.Db.SaveChangesAsync();

        var recipes = new ArtimationRecipeTenantService(f.RecipeDb);
        var recipeRoot = await f.RecipeDb.ArtimationDefinitions.SingleAsync(x => x.Id == requirement.ArtimationDefinitionId);
        var changedDraft = f.RecipeDraft with { Description = "Updated governed identity collection" };
        var savedRecipe = await recipes.SaveDraftAsync(new(recipeRoot.Id, recipeRoot.ConcurrencyToken, changedDraft, f.RecipeActor));
        var publishedRecipe = await recipes.PublishAsync(new(recipeRoot.Id, savedRecipe.ConcurrencyToken, f.RecipeActor));
        var publisher = f.Current with { Permissions = new HashSet<string>(f.Current.Permissions.Concat(new[] { P.Automation.Edit,
            P.Automation.Publish, ArtyPermissions.Artifact.Upload, ArtifactDefinitionPermissions.Manage, ArtifactDefinitionPermissions.Publish })) };
        var artifact = await f.Db.Artifacts.SingleAsync(x => x.Id == s.Artifact.Id);
        var config = await f.Db.OrganizationArtifactConfigurations.SingleAsync(x => x.ArtifactId == s.Artifact.Id);
        var publication = await new ArtifactAutomationExperienceTenantService(f.Db).PublishBindingAsync(f.Target, artifact.Id,
            artifact.ConcurrencyToken, config.ConcurrencyToken, publishedRecipe.ArtimationVersionId, publisher);
        f.Db.ChangeTracker.Clear();

        var choices = await new AssessmentArtimationCollectionResolver(f.Db).ReadAsync(f.Target, s.Assessment.Id, f.Current);
        Assert.True(Assert.Single(choices.Items).Available);
        var second = await f.Service.AdmitAssessmentArtifactAsync(f.Db, f.Target, s.Assessment.Id, s.Artifact.Id, "pinned-publication-second", f.Current);

        Assert.NotEqual(first.Job.Id, second.Job.Id);
        var admissions = await f.Db.ArtimationRunAdmissions.AsNoTracking().OrderBy(x => x.CreatedAtUtc).ToArrayAsync();
        Assert.Equal(2, admissions.Length);
        Assert.Equal(originalArtifactVersionId, admissions[0].ArtifactDefinitionVersionId);
        Assert.Equal(originalRecipeVersionId, admissions[0].ArtimationVersionId);
        Assert.Equal(publication.ArtifactDefinitionVersionId, admissions[1].ArtifactDefinitionVersionId);
        Assert.Equal(publishedRecipe.ArtimationVersionId, admissions[1].ArtimationVersionId);
        var advanced = await f.Db.AssessmentArtifactRequirements.AsNoTracking().SingleAsync();
        Assert.Equal(publication.ArtifactDefinitionVersionId, advanced.ArtifactDefinitionVersionId);
        Assert.Equal(publishedRecipe.ArtimationVersionId, advanced.ArtimationVersionId);
        Assert.Equal(AssessmentArtifactRequirementStatuses.Pending, advanced.Status);
        Assert.Null(advanced.SatisfiedAtUtc);
        Assert.Single(await f.Db.AssessmentRevisions.Where(x => x.EventType == "ArtifactCollectionRequirementAdvanced").ToArrayAsync());
        Assert.Equal(2, await f.Db.Set<AssessmentArtifactRequirementControlBinding>().CountAsync());
    }
    [Fact]
    public async Task Requirement_version_cannot_change_without_an_audited_advance_revision()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s=await Seed(f);
        await f.Service.AdmitAssessmentArtifactAsync(f.Db,f.Target,s.Assessment.Id,s.Artifact.Id,"historical",f.Current);
        f.Db.ChangeTracker.Clear();
        var requirement=await f.Db.AssessmentArtifactRequirements.SingleAsync();
        requirement.ArtifactDefinitionVersionId=Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(()=>f.Db.SaveChangesAsync());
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
    [Fact]
    public async Task Artifact_collection_uses_saved_pins_without_assessment_mutation_and_recovers_changed_defaults()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var current = f.Current with { Permissions = f.Current.Permissions.Where(x => x != ArtyPermissions.Assessment.View).ToHashSet() };
        var preview = await new AssessmentArtimationCollectionResolver(f.Db).ReadArtifactAsync(f.Target, s.Artifact.Id, current);
        Assert.True(preview.Available); Assert.Equal(s.Artifact.Id, preview.ArtifactId);
        var run = await f.Service.AdmitConfiguredArtifactAsync(f.Db, f.Target, null, s.Artifact.Id, "artifact-saved-default", current);
        Assert.Null(run.Job.AssessmentId); Assert.Equal(s.Artifact.ArtifactDefinitionVersionId, (await f.Db.ArtimationRunAdmissions.SingleAsync()).ArtifactDefinitionVersionId);
        var config = await f.Db.OrganizationArtifactConfigurations.SingleAsync(x => x.ArtifactId == s.Artifact.Id);
        config.IntegrationConnectionId = null; config.ConcurrencyToken = Guid.NewGuid(); await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        var again = await f.Service.AdmitConfiguredArtifactAsync(f.Db, f.Target, null, s.Artifact.Id, "artifact-saved-default", current);
        Assert.True(again.WasReplay); Assert.Equal(run.Job.Id, again.Job.Id);
        Assert.Single(await f.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());
        Assert.Empty(await f.Db.AssessmentRevisions.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
    }
    [Theory]
    [InlineData("wrong-target")][InlineData("assessment-grant")][InlineData("external")][InlineData("no-collect")]
    public async Task Artifact_collection_denies_changed_actor_or_assessment_grant_authority(string cause)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var current = cause switch { "wrong-target" => f.Current with {TargetOrganizationId = Guid.NewGuid()},
            "assessment-grant" => f.Current with {AssessmentId = s.Assessment.Id}, "external" => f.Current with {AccessPath = AccessPath.ExternalGrant},
            _ => f.Current with {Permissions = f.Current.Permissions.Where(x => x != P.Collection.Collect).ToHashSet()} };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.AdmitConfiguredArtifactAsync(f.Db, f.Target, null, s.Artifact.Id, "artifact-denied", current));
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());
    }
    [Fact]
    public async Task Artifact_receipt_cannot_be_recovered_as_an_assessment_collection_or_different_artifact()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        await f.Service.AdmitConfiguredArtifactAsync(f.Db, f.Target, null, s.Artifact.Id, "artifact-origin-replay", f.Current);
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitAssessmentArtifactAsync(f.Db, f.Target, s.Assessment.Id, s.Artifact.Id, "artifact-origin-replay", f.Current));
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitConfiguredArtifactAsync(f.Db, f.Target, null, Guid.NewGuid(), "artifact-origin-replay", f.Current));
        Assert.Single(await f.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());
    }
    [Fact]
    public void Artifact_collection_body_accepts_an_optional_Assessment_selection()
    {
        var assessmentId = Guid.NewGuid();
        var json = JsonSerializer.Serialize(new { idempotencyKey = "artifact-contract", assessmentId });
        var request = JsonSerializer.Deserialize<Arty.Api.Endpoints.AssessmentArtimationCollectionEndpoints.ArtifactRequest>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(request); Assert.Equal("artifact-contract", request.IdempotencyKey); Assert.Equal(assessmentId, request.AssessmentId);
    }
    [Theory]
    [InlineData("initialVariablesJson")][InlineData("recipeVersionId")][InlineData("connectionId")]
    public void Artifact_collection_body_rejects_runtime_configuration(string field)
    {
        var json = JsonSerializer.Serialize(new Dictionary<string,object>{{"idempotencyKey","artifact-contract"},{field,"forbidden"}});
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Arty.Api.Endpoints.AssessmentArtimationCollectionEndpoints.ArtifactRequest>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
    [Fact]
    public async Task Artifact_collection_auto_selects_one_matching_Assessment_and_requires_a_choice_when_several_match()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var resolver = new AssessmentArtimationCollectionResolver(f.Db);
        var one = await resolver.ReadArtifactCollectionAsync(f.Target, s.Artifact.Id, f.Current);
        Assert.Equal(s.Assessment.Id, Assert.Single(one.Assessments).AssessmentId);
        Assert.Equal(s.Assessment.Id, await resolver.ResolveArtifactAssessmentAsync(f.Target, s.Artifact.Id, null, f.Current));

        var node = await f.Db.AssessmentFrameworkNodes.AsNoTracking().SingleAsync(x => x.AssessmentId == s.Assessment.Id);
        var second = new Assessment { Name = "Second matching Assessment", FrameworkId = s.Assessment.FrameworkId,
            FrameworkVersionId = s.Assessment.FrameworkVersionId };
        f.Db.AddRange(second, new AssessmentFrameworkNode { AssessmentId = second.Id, FrameworkVersionId = node.FrameworkVersionId,
            LogicalNodeId = node.LogicalNodeId, NodeKey = "second-objective", Code = "SECOND.1", Title = "Second objective",
            CanonicalType = node.CanonicalType, IsAssessable = true });
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();

        resolver = new AssessmentArtimationCollectionResolver(f.Db);
        var choices = await resolver.ReadArtifactCollectionAsync(f.Target, s.Artifact.Id, f.Current);
        Assert.Equal(2, choices.Assessments.Count); Assert.All(choices.Assessments, choice => Assert.True(choice.Available));
        var error = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            resolver.ResolveArtifactAssessmentAsync(f.Target, s.Artifact.Id, null, f.Current));
        Assert.Equal(409, error.StatusCode); Assert.Contains("Select the Assessment", error.Message);
        Assert.Equal(second.Id, await resolver.ResolveArtifactAssessmentAsync(f.Target, s.Artifact.Id, second.Id, f.Current));
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            resolver.ResolveArtifactAssessmentAsync(f.Target, s.Artifact.Id, Guid.NewGuid(), f.Current));
    }
    [Fact]
    public async Task Assessment_collection_status_uses_its_exact_pinned_version_not_the_organization_current_version()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(); var s = await Seed(f);
        var assessmentVersion = new ArtifactVersion { ArtifactId = s.Artifact.Id, VersionNumber = 2, FileName = "assessment-evidence.json",
            StorageObjectKey = "assessment/evidence.json", ContentType = "application/json", StorageState = "Released",
            EvidenceObservedAtUtc = DateTime.UtcNow.AddMinutes(-5) };
        var organizationVersion = new ArtifactVersion { ArtifactId = s.Artifact.Id, VersionNumber = 9, FileName = "organization-evidence.json",
            StorageObjectKey = "organization/evidence.json", ContentType = "application/json", StorageState = "Released",
            EvidenceObservedAtUtc = DateTime.UtcNow };
        var artifact = await f.Db.Artifacts.SingleAsync(x => x.Id == s.Artifact.Id);
        artifact.CurrentVersionId = organizationVersion.Id;
        s.Assessment.RequireArtifactQaApproval = true;
        f.Db.AddRange(assessmentVersion, organizationVersion, new ArtifactMalwareScan {
            OrganizationId = f.Target, AssessmentId = s.Assessment.Id, ArtifactId = s.Artifact.Id, ArtifactVersionId = assessmentVersion.Id,
            AttemptNumber = 1, Status = ArtifactMalwareScanStates.Pending, ReleaseGateRequired = false
        }, new AssessmentArtifactAssociation {
            AssessmentId = s.Assessment.Id, ArtifactId = s.Artifact.Id, ArtifactVersionId = assessmentVersion.Id,
            ArtifactOwnerOrganizationId = f.Target, ArtifactNameSnapshot = artifact.Name, LinkedByUserId = f.Current.UserId });
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();

        var resolver = new AssessmentArtimationCollectionResolver(f.Db);
        var choice = Assert.Single((await resolver.ReadAsync(f.Target, s.Assessment.Id, f.Current)).Items);
        Assert.NotNull(choice.LatestEvidence); Assert.Equal(assessmentVersion.Id, choice.LatestEvidence.ArtifactVersionId);
        Assert.Equal(2, choice.LatestEvidence.VersionNumber); Assert.Equal("assessment-evidence.json", choice.LatestEvidence.FileName);
        Assert.Equal("application/json", choice.LatestEvidence.ContentType);
        Assert.True(choice.LatestEvidence.DownloadAvailable); Assert.Null(choice.LatestEvidence.DownloadUnavailableReason);
        var viewer = f.Current with { Permissions = new HashSet<string> { ArtyPermissions.Artifact.View, ArtyPermissions.Assessment.View } };
        var readOnly = Assert.Single((await resolver.ReadEvidenceStatusesAsync(f.Target, s.Assessment.Id, viewer)).Items);
        Assert.Equal(s.Artifact.Id, readOnly.ArtifactId); Assert.Equal(assessmentVersion.Id, readOnly.LatestEvidence?.ArtifactVersionId);
        Assert.True(readOnly.LatestEvidence?.DownloadAvailable);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => resolver.ReadEvidenceStatusesAsync(f.Target, s.Assessment.Id,
            viewer with { Permissions = new HashSet<string> { ArtyPermissions.Artifact.View } }));
    }
    [Fact]
    public async Task Organization_Artifact_collection_ignores_legacy_Assessment_anchor_without_propagation()
    {
        await using var f=await ArtimationManualAdmissionFixture.CreateAsync();var s=await Seed(f);
        var artifact=await f.Db.Artifacts.SingleAsync(x=>x.Id==s.Artifact.Id);artifact.AssessmentId=s.Assessment.Id;
        await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();
        var current=f.Current with {Permissions=f.Current.Permissions.Where(x=>x!=ArtyPermissions.Assessment.View).ToHashSet()};
        var preview=await new AssessmentArtimationCollectionResolver(f.Db).ReadArtifactAsync(f.Target,s.Artifact.Id,current);
        Assert.True(preview.Available);
        var first=await f.Service.AdmitConfiguredArtifactAsync(f.Db,f.Target,null,s.Artifact.Id,"legacy-anchor",current);
        var replay=await f.Service.AdmitConfiguredArtifactAsync(f.Db,f.Target,null,s.Artifact.Id,"legacy-anchor",current);
        Assert.Null(first.Job.AssessmentId);Assert.Equal(first.Job.Id,replay.Job.Id);Assert.True(replay.WasReplay);
        Assert.Single(await f.Db.ArtimationJobs.ToArrayAsync());Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());
        Assert.Empty(await f.Db.AssessmentRevisions.ToArrayAsync());Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
        Assert.Equal(artifact.AssessmentId,(await f.Db.Artifacts.SingleAsync(x=>x.Id==s.Artifact.Id)).AssessmentId);
    }
    [Theory]
    [InlineData("no-assessment-view")][InlineData("wrong-assessment-grant")][InlineData("finalized")][InlineData("different-assessment")]
    public async Task Explicit_Assessment_collection_never_bypasses_authority_or_legacy_origin(string cause)
    {
        await using var f=await ArtimationManualAdmissionFixture.CreateAsync();var s=await Seed(f,cause=="finalized");
        var artifact=await f.Db.Artifacts.SingleAsync(x=>x.Id==s.Artifact.Id);
        artifact.AssessmentId=cause=="different-assessment"?Guid.NewGuid():s.Assessment.Id;
        await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();
        var current=cause switch {
            "no-assessment-view"=>f.Current with {Permissions=f.Current.Permissions.Where(x=>x!=ArtyPermissions.Assessment.View).ToHashSet()},
            "wrong-assessment-grant"=>f.Current with {AssessmentId=Guid.NewGuid()},_=>f.Current};
        if(cause is "no-assessment-view" or "wrong-assessment-grant")
            await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>f.Service.AdmitAssessmentArtifactAsync(f.Db,f.Target,s.Assessment.Id,s.Artifact.Id,"scope-denied",current));
        else
            await Assert.ThrowsAsync<ArtimationRunAdmissionException>(()=>f.Service.AdmitAssessmentArtifactAsync(f.Db,f.Target,s.Assessment.Id,s.Artifact.Id,"scope-denied",current));
        Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());Assert.Empty(await f.Db.AssessmentArtifactRequirements.ToArrayAsync());Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
    }
    [Fact]
    public async Task Multi_artifact_collection_session_is_ordered_idempotent_and_actor_bound()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var seeded = await Seed(f);
        var secondArtifactId = Guid.NewGuid();
        var service = new AssessmentArtimationCollectionSessionService(f.Db);
        var state = await service.BeginAsync(f.Target, seeded.Assessment.Id, "ordered-session",
            [secondArtifactId, seeded.Artifact.Id], f.Current);
        Assert.Equal("Preparing", state.State);
        Assert.Equal(2, state.Items.Count);
        Assert.Equal(new[] { seeded.Artifact.Id, secondArtifactId }.OrderBy(value => value),
            state.Items.OrderBy(value => value.Ordinal).Select(value => value.ArtifactId));

        var replay = await service.BeginAsync(f.Target, seeded.Assessment.Id, "ordered-session",
            [seeded.Artifact.Id, secondArtifactId], f.Current);
        Assert.Equal(state.Id, replay.Id);
        await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.BeginAsync(f.Target,
            seeded.Assessment.Id, "ordered-session", [seeded.Artifact.Id, Guid.NewGuid()], f.Current));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.BeginAsync(f.Target,
            seeded.Assessment.Id, "foreign-session", [seeded.Artifact.Id, secondArtifactId],
            f.Current with { ActorOrganizationId = Guid.NewGuid() }));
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
        var experienceService = new ArtifactAutomationExperienceTenantService(f.Db);
        var checkpoint = await experienceService.CreateRecipeAsync(f.Target, artifact.Id, artifact.ConcurrencyToken,
            config.ConcurrencyToken, publisher);
        var root = await f.Db.ArtimationDefinitions.SingleAsync(x => x.Id == checkpoint.Draft.RecipeId!.Value);
        var recipe = await new ArtimationRecipeTenantService(f.Db).PublishAsync(new(root.Id, root.ConcurrencyToken,
            new ArtimationActorContext(publisher.UserId, f.Target, f.Target, "DirectMember", null, null)));
        var receipt=await experienceService.PublishBindingAsync(f.Target,artifact.Id,artifact.ConcurrencyToken,
            checkpoint.ConcurrencyToken!.Value,recipe.ArtimationVersionId,publisher);
        config.IntegrationConnectionId=f.Connection.ConnectionId;await f.Db.SaveChangesAsync();f.Db.ChangeTracker.Clear();
        return new(assessment,artifact,config);
    }
}
