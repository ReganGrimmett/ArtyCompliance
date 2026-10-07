using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationEvidenceMaterializationTenantServiceTests
{
    [Fact]
    public async Task Official_collection_releases_and_associates_evidence_when_administrator_disables_security_hold()
    {
        await using var fixture = await CreateFixtureAsync();
        fixture.Db.Set<ArtifactEvidenceGovernanceSettings>().Add(new()
        {
            Id = ArtifactEvidenceGovernanceSettings.SingletonId,
            RequireArtifactQaApproval = false,
            HoldArtimationEvidenceForSecurityClearance = false,
            DefaultRetentionDays = 30,
            UpdatedByUserId = fixture.Actor.UserId,
            UpdatedAtUtc = DateTime.UtcNow,
            ConcurrencyToken = Guid.NewGuid()
        });
        await fixture.Db.SaveChangesAsync();

        var service = fixture.CreateService();
        var prepared = await service.PrepareAsync(fixture.PrepareCommand());
        var completed = await CompleteSingleOutputAsync(fixture, service, prepared, "immediate-release-etag");

        Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined, completed.State);
        var version = await fixture.Db.ArtifactVersions.SingleAsync();
        var file = await fixture.Db.ArtifactFiles.SingleAsync();
        var scan = await fixture.Db.ArtifactMalwareScans.SingleAsync();
        Assert.Equal(ArtifactStorageStates.Released, version.StorageState);
        Assert.Equal(ArtifactStorageStates.Released, file.StorageState);
        Assert.Equal(ArtifactMalwareScanStates.Pending, scan.Status);
        Assert.False(scan.ReleaseGateRequired);
        Assert.Equal(fixture.Assessment.Id, completed.AssessmentId);
        Assert.Equal(fixture.Requirement.Id, completed.AssessmentArtifactRequirementId);
        var requirement = await fixture.Db.AssessmentArtifactRequirements.SingleAsync();
        Assert.Equal(version.ArtifactId, requirement.ArtifactId);
        Assert.Equal(AssessmentArtifactRequirementStatuses.Pending, requirement.Status);
        Assert.Equal(version.Id, (await fixture.Db.Set<ArtifactEvidenceRetentionPolicy>().SingleAsync()).ArtifactVersionId);
        var transition = await fixture.Db.ArtifactStorageStateTransitions.SingleAsync();
        Assert.Equal("artimation_admin_immediate_release", transition.ReasonCode);
        Assert.Equal(ArtifactStorageStates.Released, transition.ToState);

        var settings = await fixture.Db.Set<ArtifactEvidenceGovernanceSettings>().SingleAsync();
        settings.HoldArtimationEvidenceForSecurityClearance = true;
        settings.ConcurrencyToken = Guid.NewGuid();
        await fixture.Db.SaveChangesAsync();
        Assert.False((await fixture.Db.ArtifactMalwareScans.SingleAsync()).ReleaseGateRequired);
        Assert.Equal(ArtifactStorageStates.Released, (await fixture.Db.ArtifactVersions.SingleAsync()).StorageState);
    }
}
