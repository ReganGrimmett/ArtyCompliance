using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task Artifact_dashboard_PostgreSQL_summary_reads_actual_materialized_primary_version_without_claiming_acceptance() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using var provider = f.Open();
            var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), registered.Storage);
            var materialized = (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!;
            await using var db = f.Open(); var service = new ArtifactAutomationExperienceTenantService(db);
            var source = ArtifactPublicationContext(f.Source);
            var current = source with { Permissions = source.Permissions.Concat(new[] { ArtyPermissions.Artimation.Runs.View, ArtyPermissions.Artimation.Evidence.View }).ToHashSet() };
            var runtime = await service.RuntimeAsync(f.Source.Target, f.Source.OutputOriginArtifactId, current, skip: 1, ct: ct);
            Assert.Empty(runtime.Runs.Items); Assert.Equal(1, runtime.Runs.TotalCount); Assert.Equal(0, runtime.ActiveRunCount);
            Assert.Equal(materialized.JobId, runtime.LastSuccessfulRun!.Id);
            var primary = materialized.Outputs.Single(x => x.IsPrimary); var evidence = runtime.LatestEvidence!;
            Assert.Equal(f.Source.OutputOriginArtifactId, evidence.ArtifactId); Assert.Equal(primary.ArtifactVersionId, evidence.ArtifactVersionId);
            Assert.Equal(materialized.JobId, evidence.JobId); Assert.Equal("Quarantined", evidence.StorageState); Assert.Equal("Draft", evidence.LifecycleState);
            Assert.Equal(primary.CompletedAtUtc, evidence.CollectedAtUtc);
            var denied = current with { Permissions = current.Permissions.Where(x => x != ArtyPermissions.Artimation.Evidence.View).ToHashSet() };
            Assert.Null((await service.RuntimeAsync(f.Source.Target, f.Source.OutputOriginArtifactId, denied, ct: ct)).LatestEvidence);
            var pin = await db.ArtimationJobs.AsNoTracking().Where(x => x.Id == materialized.JobId).Select(x => x.ExecutionBinding.ArtimationVersionId).SingleAsync(ct);
            var recipe = await db.ArtimationVersions.AsNoTracking().SingleAsync(x => x.Id == pin, ct);
            var config = await db.OrganizationArtifactConfigurations.SingleOrDefaultAsync(x => x.ArtifactId == f.Source.OutputOriginArtifactId, ct);
            if (config is null) { config = new() { ArtifactId = f.Source.OutputOriginArtifactId, TargetOrganizationId = f.Source.Target }; db.Add(config); }
            config.ArtimationDefinitionId = recipe.ArtimationDefinitionId; config.ArtimationVersionId = recipe.Id;
            await db.SaveChangesAsync(ct);
            var inventory = Assert.Single((await service.InventoryAsync(f.Source.Target, current, ct: ct)).Items.Where(x => x.ArtifactId == f.Source.OutputOriginArtifactId));
            Assert.Equal(recipe.Id, inventory.RecipeVersionId); Assert.Equal(recipe.Name, inventory.RecipeName);
            Assert.Equal(materialized.JobId, inventory.LatestRun!.Id); Assert.Equal(primary.ArtifactVersionId, inventory.LatestEvidence!.ArtifactVersionId);
            Assert.Equal("Quarantined", inventory.LatestEvidence.StorageState);
            Assert.Null(Assert.Single((await service.InventoryAsync(f.Source.Target, denied, ct: ct)).Items.Where(x => x.ArtifactId == f.Source.OutputOriginArtifactId)).LatestEvidence);
                        var operational=new ArtimationOperationalWorkspaceService(db);
            var observation=await operational.RunStateAsync(f.Source.Target,materialized.JobId,current,ct:ct);
            Assert.Equal(f.Source.OutputOriginArtifactId,observation.Summary.OriginArtifactId);Assert.Equal(recipe.Id,observation.Summary.RecipeVersionId);Assert.Equal(materialized.State,observation.Summary.EvidenceState);
            Assert.Equal(materialized.OutputCount,observation.Summary.OutputCount);Assert.Equal(materialized.CompletedOutputCount,observation.Summary.CompletedOutputCount);
            Assert.True(observation.Attempts.TotalCount>0);Assert.True(observation.Nodes.TotalCount>0);
            Assert.Equal(f.Runner.Lease.RunnerInstanceId,observation.Summary.RunnerInstanceId);
            Assert.DoesNotContain("LeaseToken",System.Text.Json.JsonSerializer.Serialize(observation));
            Assert.Null((await operational.RunStateAsync(f.Source.Target,materialized.JobId,denied,ct:ct)).Summary.EvidenceState);
Assert.False(db.Database.HasPendingModelChanges());
        }, assessment: false, byos: false, artifactOrigin: true, operationTimeoutSeconds: 210, tenantQuotaBytes: 128);
}