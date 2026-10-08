using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed partial class Fixture
    {
        internal Guid OutputOriginArtifactId { get; private set; }
        internal async Task PublishOutputOriginAsync(CancellationToken ct)
        {
            await using var db = OpenTenant(); var current = ArtifactPublicationContext(this);
            var artifact = new Artifact { OwnerOrganizationId = Target, Name = "Captured Artifact origin", ArtifactType = "evidence", CollectionMethod = "Automatic" };
            db.Add(artifact); await db.SaveChangesAsync(ct); await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact, ct);
            var service = new ArtifactAutomationExperienceTenantService(db);
            var ui = await service.SaveAsync(Target, artifact.Id, artifact.ConcurrencyToken, null, new(RecipeId, 3), current, ct);
            var published = await service.PublishBindingAsync(Target, artifact.Id, artifact.ConcurrencyToken, ui.ConcurrencyToken!.Value, RecipeVersionId, current, ct);
            OutputOriginArtifactId = artifact.Id; ArtifactId = published.ArtifactDefinitionId; ArtifactVersionId = published.ArtifactDefinitionVersionId;
        }
    }
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task Artifact_origin_PostgreSQL_verified_outputs_refresh_exact_Artifact_preserve_history_and_quarantine(bool assessment, bool byos) =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using var provider = f.Open(); var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), registered.Storage);
            Assert.Equal(0, await consumer.SweepTargetAsync(f.Source.Target, 10, 90, ct));
            var first = (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!;
            Assert.Equal(f.Source.OutputOriginArtifactId, first.OriginArtifactId);
            Assert.Equal(f.Source.OutputOriginArtifactId, first.Outputs.Single(x => x.IsPrimary).ArtifactId);
            Assert.Equal(assessment ? f.Source.EvidenceAssessmentId : null, first.AssessmentId);
            Assert.Equal(assessment ? 1 : 0, first.Mappings.Count);
            Assert.Equal(2, first.CompletedOutputCount); Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined, first.State);
            string frozen;
            await using (var db = f.Open())
            {
                frozen = await EvidenceVersionSnapshotAsync(db, first.Outputs.Select(x => x.ArtifactVersionId!.Value).ToArray(), ct);
                Assert.Null((await db.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct)).AssessmentId);
                Assert.Equal(assessment ? 2 : 0, await db.AssessmentArtifactAssociations.CountAsync(ct));
                Assert.Equal(assessment ? 2 : 0, await db.AssessmentObjectiveArtifactAssociations.CountAsync(ct));
                if (assessment) Assert.Equal(f.Source.OutputOriginArtifactId, (await db.AssessmentArtifactRequirements.SingleAsync(ct)).ArtifactId);
                Assert.Empty(await db.ArtifactUploadSessions.ToArrayAsync(ct));
            }
            await f.Runner.AdmitRefreshAsync("artifact-origin-refresh", ct);
            await f.Runner.Service.StartAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId, f.Runner.Lease.AttemptId, f.Runner.Envelope, ct);
            var next = await f.Runner.Service.AdmitNextAsync(f.Runner.Request, f.Source.Target, f.Runner.Lease.JobId, f.Runner.Lease.AttemptId, f.Runner.Envelope, ct);
            await CompleteCapturedJobAsync(f, Assert.Single(next.Actions), staging, ct);
            var refreshed = (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!;
            Assert.Equal(2, refreshed.CollectionVersionNumber);
            foreach (var output in refreshed.Outputs)
            {
                var previous = first.Outputs.Single(x => x.OutputKey == output.OutputKey);
                Assert.Equal(previous.ArtifactId, output.ArtifactId); Assert.NotEqual(previous.ArtifactVersionId, output.ArtifactVersionId);
            }
            Assert.Equal(refreshed.MaterializationId, (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!.MaterializationId);
            await using (var db = f.Open())
            {
                Assert.Equal(frozen, await EvidenceVersionSnapshotAsync(db, first.Outputs.Select(x => x.ArtifactVersionId!.Value).ToArray(), ct));
                Assert.Equal(4, await db.ArtifactVersions.CountAsync(ct)); Assert.Equal(4, await db.ArtifactMalwareScans.CountAsync(ct));
                Assert.Equal(2, await db.Artifacts.CountAsync(x => x.Id != f.Artifact.Id, ct));
                Assert.All(await db.ArtifactVersions.ToArrayAsync(ct), v => Assert.Equal(ArtifactStorageStates.Quarantined, v.StorageState));
                Assert.All(await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct), r => Assert.Equal(ArtifactStorageQuotaReservationStates.Materialized, r.State));
                Assert.Equal(4, await db.ArtifactStorageAdmissionSettlements.CountAsync(ct));
                Assert.Equal(refreshed.Outputs.Single(x => x.IsPrimary).ArtifactVersionId,
                    (await db.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct)).CurrentVersionId);
                var migrations = db.Database.GetMigrations().ToArray(); var index = Array.FindIndex(migrations, x => x.EndsWith("Step241KArtifactEvidenceScope", StringComparison.Ordinal));
                Assert.True(index > 0);
                if (first.OriginArtifactId.HasValue)
                {
                    var denied = await Assert.ThrowsAsync<PostgresException>(() => db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct));
                    Assert.Equal(PostgresErrorCodes.RaiseException, denied.SqlState);
                    Assert.Equal(2, await db.ArtimationEvidenceMaterializations.CountAsync(ct));
                    Assert.False(db.Database.HasPendingModelChanges());
                }
            }
            Assert.Equal(4, f.Provider.CompleteCalls); Assert.Equal(0, f.Provider.DeleteCalls + f.Provider.AbortCalls);
        }, multiple: true, assessment: assessment, byos: byos, artifactOrigin: true, operationTimeoutSeconds: 210, tenantQuotaBytes: 128);

    [Fact]
    public Task Artifact_origin_PostgreSQL_organization_collection_preserves_existing_Assessment_anchor_without_propagation() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await using (var db = f.Open())
            {
                var artifact = await db.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct);
                artifact.AssessmentId = f.Source.EvidenceAssessmentId;
                await db.SaveChangesAsync(ct);
            }

            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using var provider = f.Open();
            var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), registered.Storage);

            var materialized = (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!;
            Assert.Null(materialized.AssessmentId);
            Assert.Equal(f.Source.OutputOriginArtifactId, materialized.OriginArtifactId);
            Assert.Equal(2, materialized.CompletedOutputCount);
            Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined, materialized.State);

            await using var history = f.Open();
            var origin = await history.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct);
            Assert.Equal(f.Source.EvidenceAssessmentId, origin.AssessmentId);
            Assert.Equal(materialized.Outputs.Single(x => x.IsPrimary).ArtifactVersionId, origin.CurrentVersionId);
            Assert.Empty(await history.AssessmentArtifactAssociations.ToArrayAsync(ct));
            Assert.Empty(await history.AssessmentObjectiveArtifactAssociations.ToArrayAsync(ct));
        }, multiple: true, artifactOrigin: true, operationTimeoutSeconds: 210, tenantQuotaBytes: 128);

    [Fact]
    public Task Artifact_origin_PostgreSQL_selected_Assessment_accepts_existing_legacy_Assessment_anchor() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            Guid legacyAssessmentId;
            await using (var db = f.Open())
            {
                var legacy = new Assessment { Name = "Legacy Artifact anchor" };
                db.Assessments.Add(legacy);
                var artifact = await db.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct);
                artifact.AssessmentId = legacy.Id;
                await db.SaveChangesAsync(ct);
                legacyAssessmentId = legacy.Id;
            }

            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using var provider = f.Open();
            var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), registered.Storage);

            var materialized = (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!;
            Assert.Equal(f.Source.EvidenceAssessmentId, materialized.AssessmentId);
            Assert.Equal(f.Source.OutputOriginArtifactId, materialized.OriginArtifactId);
            Assert.Equal(2, materialized.CompletedOutputCount);
            Assert.Equal(ArtimationEvidenceMaterializationStates.Quarantined, materialized.State);

            await using var history = f.Open();
            var origin = await history.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct);
            Assert.Equal(legacyAssessmentId, origin.AssessmentId);
            Assert.True(await history.AssessmentArtifactAssociations.AnyAsync(x =>
                x.AssessmentId == f.Source.EvidenceAssessmentId && x.ArtifactId == origin.Id, ct));
        }, multiple: true, assessment: true, artifactOrigin: true, operationTimeoutSeconds: 210, tenantQuotaBytes: 128);

    [Theory]
    [InlineData("archived")]
    [InlineData("foreign")]
    public Task Artifact_origin_PostgreSQL_rechecks_resource_authority_after_success_without_consuming_storage(string cause) =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using (var db = f.Open())
            {
                var artifact = await db.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct);
                if (cause == "archived") artifact.IsArchived = true; else artifact.OwnerOrganizationId = f.Source.ForeignTarget;
                await db.SaveChangesAsync(ct);
            }
            await using var provider = f.Open(); var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(f.Source.RuntimeTenants,
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), registered.Storage);
            var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct));
            Assert.Equal("artimation.artifact_origin.invalid", denied.Code);
            await using var history = f.Open(); Assert.Empty(await history.ArtifactVersions.ToArrayAsync(ct)); Assert.Empty(await history.ArtimationEvidenceMaterializations.ToArrayAsync(ct));
            Assert.All(await history.ArtifactStorageAdmissionReservations.ToArrayAsync(ct), x => Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved, x.State));
            Assert.Equal(1, f.Provider.CompleteCalls);
        }, artifactOrigin: true);

    [Fact]
    public Task Artifact_origin_PostgreSQL_rolls_back_evidence_and_quota_when_stored_authority_expires_after_Save() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using (var central = await f.Source.ControlPlanes.OpenAsync(ct))
            {
                var grant = await central.Db.ThirdPartyAccessGrants.SingleAsync(x => x.Id == f.Source.AccessGrantId, ct);
                grant.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(2); await central.Db.SaveChangesAsync(ct);
            }
            await using var provider = f.Open(); var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var clock = new EvidenceMutableClock(); var gate = new ExpireEvidenceGrantAfterSave(clock);
            var consumer = new ArtimationInvocationEvidenceMaterializationService(new RunnerOperationTenants(f.Source, gate),
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, clock), f.Scopes(), f.Quota(), registered.Storage);
            await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct));
            Assert.True(gate.Expired);
            await using var db = f.Open(); Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct)); Assert.Empty(await db.ArtifactFiles.ToArrayAsync(ct));
            Assert.Empty(await db.ArtifactStorageAdmissionSettlements.ToArrayAsync(ct));
            Assert.Null((await db.Artifacts.SingleAsync(x => x.Id == f.Source.OutputOriginArtifactId, ct)).CurrentVersionId);
            Assert.All(await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct), x => Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved, x.State));
        }, artifactOrigin: true);
    [Fact]
    public Task Artifact_origin_PostgreSQL_recovers_interrupted_second_output_without_duplicate_primary_version() =>
        RunLiveOutputAsync(async (f, action, staging, ct) =>
        {
            await CompleteCapturedJobAsync(f, action, staging, ct);
            await using var provider = f.Open(); var registered = await f.Bindings(provider).OpenRegisteredAsync(f.Source.Target, f.StorageId, f.StorageHash, ct);
            var gate = new FailSecondEvidenceVersion();
            var consumer = new ArtimationInvocationEvidenceMaterializationService(new RunnerOperationTenants(f.Source, gate),
                new ArtimationStoredActorAuthority(f.Source.ControlPlanes, TimeProvider.System), f.Scopes(), f.Quota(), registered.Storage);
            await Assert.ThrowsAsync<InvalidOperationException>(() => consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct));
            Guid primaryVersion;
            await using (var db = f.Open())
            {
                var version = await db.ArtifactVersions.SingleAsync(ct); primaryVersion = version.Id;
                Assert.Equal(f.Source.OutputOriginArtifactId, version.ArtifactId);
                Assert.Single(await db.ArtifactStorageAdmissionSettlements.ToArrayAsync(ct));
            }
            var resumed = (await consumer.MaterializeAsync(f.Source.Target, f.Runner.Lease.JobId, ct))!;
            Assert.Equal(2, resumed.CompletedOutputCount); Assert.Equal(primaryVersion, resumed.Outputs.Single(x => x.IsPrimary).ArtifactVersionId);
            await using var history = f.Open(); Assert.Equal(2, await history.ArtifactVersions.CountAsync(ct)); Assert.Equal(2, await history.ArtifactStorageAdmissionSettlements.CountAsync(ct));
            Assert.Empty(await history.AssessmentArtifactAssociations.ToArrayAsync(ct));
            Assert.Equal(2, f.Provider.CompleteCalls);
        }, artifactOrigin: true, multiple: true);

    [Fact]
    public Task Artifact_origin_PostgreSQL_evidence_scope_migration_round_trip_preserves_unused_existing_history() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        var hashes = await db.ArtifactDefinitionVersions.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Fingerprint).ToArrayAsync(ct);
        var migrations = db.Database.GetMigrations().ToArray(); var index = Array.FindIndex(migrations, x => x.EndsWith("Step241KArtifactEvidenceScope", StringComparison.Ordinal));
        Assert.True(index > 0);
        await db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
        await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct);
        Assert.Equal(hashes, await db.ArtifactDefinitionVersions.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Fingerprint).ToArrayAsync(ct));
        Assert.False(db.Database.HasPendingModelChanges()); Assert.Empty(await db.ArtimationEvidenceMaterializations.ToArrayAsync(ct));
        var assembly = db.GetService<IMigrationsAssembly>(); var definition = assembly.CreateMigration(assembly.Migrations[migrations[index]], db.Database.ProviderName!);
        Assert.Equal(6, definition.UpOperations.Count);
        Assert.All(definition.UpOperations.OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.AlterColumnOperation>(), op => Assert.Equal("artimation_evidence_materializations", op.Table));
    });}
