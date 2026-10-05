using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Security;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task Artifact_origin_PostgreSQL_pins_canonical_admission_and_scopes_runtime_without_affecting_legacy_history() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant(); var current = ArtifactPublicationContext(f);
        var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Origin admission", ArtifactType = "evidence", CollectionMethod = "Automatic" };
        db.Add(artifact); await db.SaveChangesAsync(ct); await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact, ct);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, null, new(f.RecipeId, 3), current, ct);
        var publication = await service.PublishBindingAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, checkpoint.ConcurrencyToken!.Value, f.RecipeVersionId, current, ct);
        var command = f.Command("artifact-origin-admission") with { ArtifactDefinitionId = publication.ArtifactDefinitionId, ArtifactDefinitionVersionId = publication.ArtifactDefinitionVersionId };
        var admission = await f.Service().AdmitManualAsync(db, f.Target, command, f.Current, ct);
        await f.Service().AdmitManualAsync(db, f.Target, f.Command("legacy-independent"), f.Current, ct);
        var readContext = current with { Permissions = current.Permissions.Append(ArtyPermissions.Artimation.Runs.View).ToHashSet() };
        var runtime = await service.RuntimeAsync(f.Target, artifact.Id, readContext, ct: ct);
        Assert.Equal(admission.Job.Id, Assert.Single(runtime.Runs.Items).Id); Assert.Equal(1, runtime.ActiveRunCount);
        Assert.Equal(2, await db.ArtimationJobs.CountAsync(ct)); Assert.Null(runtime.Runs.Items[0].EvidenceState);
        db.ChangeTracker.Clear(); var origin = await db.Set<ArtifactArtimationOrigin>().SingleAsync(ct);
        Assert.Equal(artifact.Id, origin.ArtifactId); origin.ArtifactId = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct)); db.ChangeTracker.Clear();
        var retained = await db.Artifacts.SingleAsync(x => x.Id == artifact.Id, ct); retained.IsArchived = true; await db.SaveChangesAsync(ct);
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Service().AdmitManualAsync(db, f.Target, command with { IdempotencyKey = "archived-origin-denied" }, f.Current, ct));
        Assert.Equal("artimation.artifact_origin.invalid", denied.Code);
        Assert.Equal(2, await db.ArtimationJobs.CountAsync(ct));
    });
    [Fact]
    public Task Artifact_origin_migration_round_trip_backfills_only_exact_published_audit_proof() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant(); var current = ArtifactPublicationContext(f);
        var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Origin migration", ArtifactType = "evidence", CollectionMethod = "Automatic" };
        var unbound = new Artifact { OwnerOrganizationId = f.Target, Name = "Unbound", ArtifactType = "evidence", CollectionMethod = "Automatic" };
        db.AddRange(artifact, unbound); await db.SaveChangesAsync(ct); await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact, ct);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var ui = await service.SaveAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, null, new(f.RecipeId, 3), current, ct);
        var published = await service.PublishBindingAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, ui.ConcurrencyToken!.Value, f.RecipeVersionId, current, ct);
        var hashes = await db.ArtifactDefinitionVersions.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Fingerprint).ToArrayAsync(ct);
        var wrong = f.Audit("artimation.artifact_binding.published"); wrong.UserId = current.UserId; wrong.ArtimationDefinitionId = f.RecipeId; wrong.ArtimationVersionId = f.RecipeVersionId;
        wrong.MetadataJson = JsonSerializer.Serialize(new { artifactId = unbound.Id, artifactDefinitionId = f.ArtifactId, artifactDefinitionVersionId = f.ArtifactVersionId, recipeVersionId = f.RecipeVersionId });
        var malformed = f.Audit("artimation.artifact_binding.published"); malformed.MetadataJson = "{\"artifactId\":\"malformed\",\"artifactDefinitionId\":null}";
        db.AddRange(wrong, malformed); await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
        var migrations = db.Database.GetMigrations().ToArray(); var index = Array.FindIndex(migrations, x => x.EndsWith("Step241KArtifactExecutionOrigin", StringComparison.Ordinal)); Assert.True(index > 0);
        await db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
        await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct);
        var origin = Assert.Single(await db.Set<ArtifactArtimationOrigin>().AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(artifact.Id, origin.ArtifactId); Assert.Equal(published.ArtifactDefinitionId, origin.ArtifactDefinitionId); Assert.Equal(current.UserId, origin.CreatedByUserId);
        Assert.Equal(hashes, await db.ArtifactDefinitionVersions.AsNoTracking().OrderBy(x => x.Id).Select(x => x.Fingerprint).ToArrayAsync(ct));
        Assert.Equal(published, await service.PublishBindingAsync(f.Target, artifact.Id, published.ArtifactConcurrencyToken, published.Checkpoint.ConcurrencyToken!.Value, f.RecipeVersionId, current, ct));
    });
}