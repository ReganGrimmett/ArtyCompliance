using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationEvidenceMaterializationTenantServiceTests
{
    [Theory]
    [InlineData("prepare")]
    [InlineData("authorize")]
    [InlineData("record")]
    [InlineData("complete")]
    public async Task RawMaterializationConstructorCannotMutatePreparedEvidenceWithoutUploadFactory(string mutation)
    {
        await using var f = await CreateFixtureAsync(); var trusted = f.CreateService();
        var prepared = await trusted.PrepareAsync(f.PrepareCommand()); var output = Assert.Single(prepared.Outputs);
        var recorded = await trusted.RecordPartAsync(new(f.TargetOrganizationId, prepared.MaterializationId, output.OutputId,
            1, output.ExpectedBytes, output.ExpectedSha256, "initial-part", f.Actor));
        var before = ArtimationFingerprint.ComputeObject(await trusted.GetByJobAsync(f.TargetOrganizationId, f.Job.Id));
        var providerCalls = f.Uploads.ProviderCalls;
        var raw = new ArtimationEvidenceMaterializationTenantService(f.Db, f.Storage);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(async () =>
        {
            switch (mutation)
            {
                case "prepare": await raw.PrepareAsync(f.PrepareCommand()); break;
                case "authorize": await raw.AuthorizePartAsync(new(f.TargetOrganizationId, prepared.MaterializationId, output.OutputId, 1, f.Actor)); break;
                case "record": await raw.RecordPartAsync(new(f.TargetOrganizationId, prepared.MaterializationId, output.OutputId,
                    1, output.ExpectedBytes, output.ExpectedSha256, "initial-part", f.Actor)); break;
                case "complete": await raw.CompleteOutputAsync(new(f.TargetOrganizationId, prepared.MaterializationId, output.OutputId,
                    recorded.UploadConcurrencyToken!.Value, f.Actor)); break;
                default: throw new ArgumentOutOfRangeException(nameof(mutation));
            }
        });
        Assert.Equal(before, ArtimationFingerprint.ComputeObject(await trusted.GetByJobAsync(f.TargetOrganizationId, f.Job.Id)));
        Assert.Equal(providerCalls, f.Uploads.ProviderCalls); Assert.Equal(0, f.Storage.CompleteCount);
        Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactFiles.ToArrayAsync());
        Assert.Empty(await f.Db.ArtifactStorageAdmissionSettlements.ToArrayAsync());
        Assert.Equal("Reserved", (await f.Db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task HistoricalEvidenceReadWithoutUploadFactoryRetainsExactTargetBoundaryAndMetadata()
    {
        await using var f = await CreateFixtureAsync(); var service = f.CreateService();
        var prepared = await service.PrepareAsync(f.PrepareCommand()); var calls = f.Uploads.ProviderCalls;
        var reader = new ArtimationEvidenceMaterializationTenantService(f.Db, f.Storage);
        Assert.Equal(ArtimationFingerprint.ComputeObject(prepared),
            ArtimationFingerprint.ComputeObject(await reader.GetByJobAsync(f.TargetOrganizationId, f.Job.Id)));
        var foreign = await Assert.ThrowsAsync<ArtimationEvidenceTenantException>(() => reader.GetByJobAsync(Guid.NewGuid(), f.Job.Id));
        Assert.Equal(404, foreign.StatusCode); Assert.Equal("artimation.evidence.not_found", foreign.Code);
        Assert.Equal(calls, f.Uploads.ProviderCalls); Assert.Single(await f.Db.ArtifactStorageAdmissionReservations.ToArrayAsync());
        Assert.Empty(await f.Db.ArtifactStorageAdmissionSettlements.ToArrayAsync());
    }

    [Fact]
    public async Task UncertainEvidenceCompletionKeepsChargedCompletingOwnerAndRequiresFreshTokenBeforeQuarantine()
    {
        await using var f = await CreateFixtureAsync(); var service = f.CreateService();
        var prepared = await service.PrepareAsync(f.PrepareCommand()); var output = Assert.Single(prepared.Outputs);
        var recorded = await service.RecordPartAsync(new(f.TargetOrganizationId, prepared.MaterializationId, output.OutputId,
            1, output.ExpectedBytes, output.ExpectedSha256, "evidence-part", f.Actor));
        var stale = new CompleteArtimationEvidenceOutputCommand(f.TargetOrganizationId, prepared.MaterializationId,
            output.OutputId, recorded.UploadConcurrencyToken!.Value, f.Actor);
        f.Storage.FailComplete = true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => service.CompleteOutputAsync(stale));
        var interrupted = await service.GetByJobAsync(f.TargetOrganizationId, f.Job.Id); var current = Assert.Single(interrupted.Outputs);
        Assert.Equal(ArtimationEvidenceMaterializationStates.Uploading, interrupted.State); Assert.Null(current.ArtifactVersionId);
        Assert.NotEqual(stale.ExpectedUploadConcurrencyToken, current.UploadConcurrencyToken);
        Assert.Equal(ArtifactUploadSessionStates.Completing, (await f.Db.ArtifactUploadSessions.AsNoTracking().SingleAsync()).Status);
        Assert.Equal("Reserved", (await f.Db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync()).State);
        Assert.Empty(await f.Db.ArtifactStorageAdmissionSettlements.ToArrayAsync());
        Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactFiles.ToArrayAsync());
        f.Storage.FailComplete = false;
        await Assert.ThrowsAsync<ArtifactUploadConcurrencyException>(() => service.CompleteOutputAsync(stale));
        Assert.Equal(1, f.Storage.CompleteCount);
        var complete = await service.CompleteOutputAsync(stale with { ExpectedUploadConcurrencyToken = current.UploadConcurrencyToken!.Value });
        Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined, complete.State);
        var version = Assert.Single(await f.Db.ArtifactVersions.ToArrayAsync()); var file = Assert.Single(await f.Db.ArtifactFiles.ToArrayAsync());
        var reservation = Assert.Single(await f.Db.ArtifactStorageAdmissionReservations.ToArrayAsync());
        Assert.Equal("Materialized", reservation.State); Assert.Equal(version.Id, reservation.ArtifactVersionId);
        Assert.Equal(version.Id, file.ArtifactVersionId); Assert.Equal(ArtifactStorageStates.Quarantined, version.StorageState);
        Assert.Equal(version.StorageState, file.StorageState); Assert.Equal(2, f.Storage.CompleteCount);
        Assert.Single(await f.Db.ArtifactStorageAdmissionSettlements.ToArrayAsync()); Assert.Single(await f.Db.ArtifactMalwareScans.ToArrayAsync());
        var requirement = await f.Db.AssessmentArtifactRequirements.AsNoTracking().SingleAsync();
        Assert.Equal(AssessmentArtifactRequirementStatuses.Pending, requirement.Status); Assert.Null(requirement.SatisfiedAtUtc);
    }

    [Fact]
    public async Task RecoveredFirstAssociationIsSavedBeforeRetryingTheNextOwnedQuotaAdmission()
    {
        await using var f = await CreateFixtureAsync(); var service = f.CreateService();
        var second = f.Descriptor with { OutputKey = "zzz-secondary", FileName = "secondary.json", IsPrimary = false };
        var command = f.PrepareCommand() with { Outputs = [f.Descriptor, second] };
        f.Storage.FailOnBeginCall = 2;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => service.PrepareAsync(command));
        var rows = await f.Db.ArtimationEvidenceOutputs.OrderBy(value => value.OutputKey).ToArrayAsync(); Assert.Equal(2, rows.Length);
        Assert.True(rows[0].UploadSessionId.HasValue); Assert.Null(rows[1].UploadSessionId);
        var originalOwner = rows[0].UploadSessionId!.Value;
        // Simulate an interrupted historical association write while preserving the
        // genuine already-admitted physical owner and immutable evidence manifest.
        rows[0].UploadSessionId = null; rows[0].ConcurrencyToken = Guid.NewGuid(); await f.Db.SaveChangesAsync();
        f.Storage.FailOnBeginCall = null;
        var recovered = await service.PrepareAsync(command); Assert.Equal(ArtimationEvidenceMaterializationStates.Uploading, recovered.State);
        Assert.Equal(2, recovered.Outputs.Count); Assert.All(recovered.Outputs, value => Assert.True(value.UploadSessionId.HasValue));
        Assert.Equal(originalOwner, recovered.Outputs.Single(value => value.OutputKey == f.Descriptor.OutputKey).UploadSessionId);
        Assert.Equal(3, f.Storage.BeginCount); Assert.Equal(3, f.Uploads.ProviderCalls);
        Assert.Equal(2, await f.Db.ArtifactUploadSessions.CountAsync()); Assert.Equal(2, await f.Db.ArtifactStorageAdmissionReservations.CountAsync());
        Assert.Single(await f.Db.ArtimationEvidenceMaterializations.ToArrayAsync()); Assert.Empty(await f.Db.ArtifactVersions.ToArrayAsync());
        Assert.False(f.Db.ChangeTracker.HasChanges());
        var owners = await f.Db.ArtifactUploadSessions.AsNoTracking().ToArrayAsync();
        Assert.All(owners, value => { Assert.Equal(f.Uploads.BindingId, value.StorageBindingId); Assert.Equal(f.Uploads.BindingFingerprint, value.StorageBindingFingerprint); });
    }
}