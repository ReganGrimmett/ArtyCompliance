using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationEvidenceMaterializationTenantServiceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Artifact_origin_preparation_returns_primary_to_exact_Artifact_without_fabricating_Assessment(bool assessment)
    {
        await using var f = await CreateFixtureAsync(artifactOrigin: true, organizationOnly: !assessment);
        var origin = await f.Db.Set<ArtifactArtimationOrigin>().SingleAsync();
        var result = await f.CreateService().PrepareStagedAsync(f.PrepareCommand(), default);
        Assert.Equal(origin.ArtifactId, result.OriginArtifactId);
        Assert.Equal(origin.ArtifactId, Assert.Single(result.Outputs).ArtifactId);
        Assert.Equal(assessment ? f.Assessment.Id : (Guid?)null, result.AssessmentId);
        Assert.Equal(assessment ? f.Requirement.Id : (Guid?)null, result.AssessmentArtifactRequirementId);
        Assert.Equal(assessment ? 1 : 0, result.Mappings.Count);
        Assert.Empty(await f.Db.ArtifactUploadSessions.ToArrayAsync());
        Assert.Equal(result.MaterializationId, (await f.CreateService().PrepareStagedAsync(f.PrepareCommand(), default)).MaterializationId);
        var record = await f.Db.ArtimationEvidenceMaterializations.SingleAsync(); record.OriginArtifactId = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
    }
    [Fact]
    public async Task Artifact_origin_cannot_use_unverified_upload_preparation()
    {
        await using var f = await CreateFixtureAsync(artifactOrigin: true, organizationOnly: true);
        var denied = await Assert.ThrowsAsync<Arty.Api.Data.Tenant.Artimation.ArtimationEvidenceTenantException>(() => f.CreateService().PrepareAsync(f.PrepareCommand()));
        Assert.Equal("artimation.evidence.verified_receipt_required", denied.Code);
        Assert.Empty(await f.Db.ArtimationEvidenceMaterializations.ToArrayAsync());
        Assert.Equal(0, f.Storage.BeginCount);
    }

    [Fact]
    public async Task Organization_origin_with_existing_Assessment_anchor_remains_the_exact_origin_without_Assessment_propagation()
    {
        await using var f = await CreateFixtureAsync(artifactOrigin: true, organizationOnly: true);
        var artifact = await f.Db.Artifacts.SingleAsync();
        artifact.AssessmentId = f.Assessment.Id;
        await f.Db.SaveChangesAsync();

        var prepared = await f.CreateService().PrepareStagedAsync(f.PrepareCommand(), default);
        var output = Assert.Single(prepared.Outputs);

        Assert.Equal(artifact.Id, prepared.OriginArtifactId);
        Assert.Equal(artifact.Id, output.ArtifactId);
        Assert.Null(prepared.AssessmentId);
        Assert.Empty(prepared.Mappings);
        Assert.True(ArtimationEvidenceMaterializationTenantService.IsArtifactScopeValid(
            artifact, output.IsPrimary, prepared.OriginArtifactId, prepared.AssessmentId));
        Assert.False(ArtimationEvidenceMaterializationTenantService.IsArtifactScopeValid(
            artifact, false, prepared.OriginArtifactId, prepared.AssessmentId));
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("archived")]
    [InlineData("deleted")]
    [InlineData("manual")]
    [InlineData("foreign-assessment")]
    public async Task Artifact_origin_preparation_denies_invalid_resource_without_creating_outputs(string cause)
    {
        await using var f = await CreateFixtureAsync(artifactOrigin: true, organizationOnly: true);
        var artifact = await f.Db.Artifacts.SingleAsync();
        if (cause == "foreign") artifact.OwnerOrganizationId = Guid.NewGuid();
        if (cause == "archived") artifact.IsArchived = true;
        if (cause == "deleted") artifact.IsDeleted = true;
        if (cause == "manual") artifact.CollectionMethod = "Manual";
        if (cause == "foreign-assessment") artifact.AssessmentId = Guid.NewGuid();
        await f.Db.SaveChangesAsync();
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.CreateService().PrepareStagedAsync(f.PrepareCommand(), default));
        Assert.Equal("artimation.artifact_origin.invalid", denied.Code);
        Assert.Empty(await f.Db.ArtimationEvidenceMaterializations.ToArrayAsync());
        Assert.Empty(await f.Db.ArtimationEvidenceOutputs.ToArrayAsync());
    }
    [Fact]
    public async Task Organization_execution_without_immutable_origin_remains_ineligible_for_evidence()
    {
        await using var f = await CreateFixtureAsync(organizationOnly: true);
        var denied = await Assert.ThrowsAsync<Arty.Api.Data.Tenant.Artimation.ArtimationEvidenceTenantException>(() => f.CreateService().PrepareStagedAsync(f.PrepareCommand(), default));
        Assert.Equal("artimation.evidence.assessment_required", denied.Code);
        Assert.Empty(await f.Db.ArtimationEvidenceMaterializations.ToArrayAsync());
    }
    [Fact]
    public async Task Artifact_origin_run_read_is_opt_in_and_optional_evidence_preserves_scope_denial()
    {
        await using var f = await CreateFixtureAsync(artifactOrigin: true, organizationOnly: true);
        var origin = await f.Db.Set<ArtifactArtimationOrigin>().SingleAsync();
        var actor = new ArtimationActorContext(f.Actor.UserId!.Value, f.TargetOrganizationId, f.TargetOrganizationId, "DirectMember", null, null);
        var jobs = new ArtimationJobTenantService();
        Assert.Null((await jobs.GetAsync(f.Db, f.TargetOrganizationId, f.Job.Id, actor)).OriginArtifactId);
        Assert.Equal(origin.ArtifactId, (await jobs.GetAsync(f.Db, f.TargetOrganizationId, f.Job.Id, actor, includeArtifactOrigin: true)).OriginArtifactId);
        var service = f.CreateService();
        Assert.Null(await service.GetOptionalByJobAsync(f.TargetOrganizationId, f.Job.Id));
        await Assert.ThrowsAsync<ArtimationEvidenceTenantException>(() => service.GetOptionalByJobAsync(Guid.NewGuid(), f.Job.Id));
        await Assert.ThrowsAsync<ArtimationEvidenceTenantException>(() => service.GetOptionalByJobAsync(f.TargetOrganizationId, f.Job.Id, assessmentScopeId: Guid.NewGuid()));
        var prepared = await service.PrepareStagedAsync(f.PrepareCommand(), default);
        Assert.Equal(prepared.MaterializationId, (await service.GetOptionalByJobAsync(f.TargetOrganizationId, f.Job.Id))!.MaterializationId);
    }}
