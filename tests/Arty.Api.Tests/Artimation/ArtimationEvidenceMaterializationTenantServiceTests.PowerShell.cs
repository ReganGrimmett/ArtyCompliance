using System.Text;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Windows;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationEvidenceMaterializationTenantServiceTests
{
    // Composes the real published process with tenant materialization. Job admission
    // is seeded by the existing fixture; authenticated transport is a separate gate.
    internal static async Task AssertPublishedCsvMaterializationAsync(
        TenantDbContext db,
        ArtimationActorContext actor,
        WindowsPowerShellTestExecutionRequest preview,
        ArtimationScriptPublishedSourceState published,
        IWindowsRunner runner,
        byte[] expectedCsv)
    {
        await using var fixture = await CreateFixtureAsync(
            existingDb: db, existingActor: new DefinitionActorContext(
                actor.UserId, actor.ActorOrganizationId, actor.AccessPath, actor.Designation, actor.AccessGrantId),
            scriptRequest: preview);
        var binding = fixture.Job.ExecutionBinding;
        var request = new WindowsPowerShellExecutionRequest(
            binding.ExecutionId, binding.ActorOrganizationId, binding.TargetOrganizationId,
            binding.AssessmentId, binding.ArtimationDefinitionId, binding.ArtimationVersionId,
            fixture.Attempt.RunnerInstanceId, preview.TargetMachineId,
            binding.ConnectionId, binding.ConnectionVersionId, binding.ConnectionFingerprint,
            published.Version.ScriptDefinitionId, published.Version.ScriptVersionId,
            published.Version.PublicationFingerprint,
            Convert.ToBase64String(Encoding.UTF8.GetBytes(published.Content)),
            published.Version.ContentSha256, published.Version.RuntimeEngine, preview.Parameters,
            published.Version.Outputs, published.Version.RequiredModules,
            published.Version.RequiredRunnerCapabilities, preview.EnvironmentVariables,
            preview.AllowedHosts, preview.TimeoutSeconds);
        var result = await runner.ExecutePowerShellAsync(request);
        Assert.True(result.Succeeded, result.ErrorMessage);
        var payload = Assert.Single(ArtimationEvidenceRules.FromPowerShellRunner(result, request));
        Assert.Equal(expectedCsv, payload.Content);

        var service = fixture.CreateService();
        var prepared = await service.PrepareAsync(
            fixture.PrepareCommand() with { Outputs = [payload.Descriptor] });
        var output = Assert.Single(prepared.Outputs);
        fixture.Storage.UploadBytes(output.UploadSessionId!.Value, fixture.TargetOrganizationId, payload.Content);
        var recorded = await service.RecordPartAsync(new(
            fixture.TargetOrganizationId, prepared.MaterializationId, output.OutputId, 1,
            payload.Content.LongLength, payload.Descriptor.Sha256Hex, "csv-etag", fixture.Actor));
        var completed = await service.CompleteOutputAsync(new(
            fixture.TargetOrganizationId, prepared.MaterializationId, output.OutputId,
            recorded.UploadConcurrencyToken!.Value, fixture.Actor));

        Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined, completed.State);
        Assert.Equal(fixture.Assessment.Id, completed.AssessmentId);
        Assert.Equal(fixture.Requirement.Id, completed.AssessmentArtifactRequirementId);
        Assert.Single(completed.Mappings);
        var completedOutput = Assert.Single(completed.Outputs);
        var version = await db.ArtifactVersions.SingleAsync(x => x.Id == completedOutput.ArtifactVersionId);
        Assert.Equal(payload.Descriptor.Sha256Hex, version.Sha256Hash);
        Assert.Equal(ArtifactStorageStates.Quarantined, version.StorageState);
        Assert.Equal(payload.Descriptor.ObservedAtUtc, version.EvidenceObservedAtUtc);
        var scan = await db.ArtifactMalwareScans.SingleAsync(x => x.ArtifactVersionId == version.Id);
        Assert.Equal(ArtifactMalwareScanStates.Pending, scan.Status);
        var requirement = await db.AssessmentArtifactRequirements.AsNoTracking().SingleAsync(value => value.Id == fixture.Requirement.Id);
        Assert.Equal(completedOutput.ArtifactId, requirement.ArtifactId);
        Assert.Equal(AssessmentArtifactRequirementStatuses.Pending, requirement.Status);

        // Another target must never select this job, even with its IDs and manifest.
        await Assert.ThrowsAsync<ArtimationEvidenceTenantException>(() => service.PrepareAsync(
            fixture.PrepareCommand() with { TargetOrganizationId = Guid.NewGuid(), Outputs = [payload.Descriptor] }));
        Assert.Single(await db.ArtimationEvidenceMaterializations.ToArrayAsync());
    }
}
