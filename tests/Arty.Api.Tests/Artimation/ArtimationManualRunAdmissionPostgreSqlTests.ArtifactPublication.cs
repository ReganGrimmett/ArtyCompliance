using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task Artifact_publication_real_PostgreSQL_is_atomic_immutable_and_replay_safe() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant(); var current = ArtifactPublicationContext(f);
        var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Artifact publication", ArtifactType = "evidence", CollectionMethod = "Automatic",
            ArtifactDefinitionId = f.ArtifactId, ArtifactDefinitionVersionId = f.ArtifactVersionId };
        db.Add(artifact); await db.SaveChangesAsync(ct);
        await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact, ct);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var ui = await service.SaveAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, null, new(f.RecipeId, 3), current, ct);
        var original = await db.ArtifactDefinitionVersions.AsNoTracking().SingleAsync(x => x.Id == f.ArtifactVersionId, ct);
        var token = artifact.ConcurrencyToken;
        var receipt = await service.PublishBindingAsync(f.Target, artifact.Id, token, ui.ConcurrencyToken!.Value, f.RecipeVersionId, current, ct);
        Assert.Equal(receipt, await service.PublishBindingAsync(f.Target, artifact.Id, token, ui.ConcurrencyToken.Value, f.RecipeVersionId, current, ct));
        Assert.NotEqual(f.ArtifactId, receipt.ArtifactDefinitionId); Assert.NotEqual(f.ArtifactVersionId, receipt.ArtifactDefinitionVersionId);
        db.ChangeTracker.Clear(); var recovered = await db.Artifacts.AsNoTracking().SingleAsync(x => x.Id == artifact.Id, ct);
        Assert.Equal(receipt.ArtifactDefinitionId, recovered.ArtifactDefinitionId); Assert.Equal(receipt.ArtifactDefinitionVersionId, recovered.ArtifactDefinitionVersionId);
        Assert.Equal(original.Fingerprint, (await db.ArtifactDefinitionVersions.AsNoTracking().SingleAsync(x => x.Id == original.Id, ct)).Fingerprint);
        var bound = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.FrameworkMappings).SingleAsync(x => x.Id == receipt.ArtifactDefinitionVersionId, ct);
        Assert.Equal(f.RecipeVersionId, bound.ArtimationVersionId); Assert.Single(bound.FrameworkMappings);
        Assert.Single(await db.ArtimationAuditEvents.Where(x => x.EventType == "artimation.artifact_binding.published").ToArrayAsync(ct));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.PublishBindingAsync(f.ForeignTarget, artifact.Id, token, ui.ConcurrencyToken.Value, f.RecipeVersionId, current, ct));
        Assert.Empty(await db.ArtimationJobs.ToArrayAsync(ct));
    });
    [Fact]
    public Task Artifact_publication_final_checkpoint_failure_rolls_back_canonical_PostgreSQL_publication() => RunAsync(async (f, ct) =>
    {
        Guid artifactId; Guid token; Guid configToken; int before;
        var current = ArtifactPublicationContext(f);
        await using (var seed = f.OpenTenant())
        {
            var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Atomic rollback", ArtifactType = "evidence", CollectionMethod = "Automatic" };
            seed.Add(artifact); await seed.SaveChangesAsync(ct); await ArtifactAutomationPublicationFixture.MapObjectiveAsync(seed, artifact, ct);
            var checkpoint = await new ArtifactAutomationExperienceTenantService(seed).SaveAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, null, new(f.RecipeId, 3), current, ct);
            artifactId = artifact.Id; token = artifact.ConcurrencyToken; configToken = checkpoint.ConcurrencyToken!.Value;
            before = await seed.ArtifactDefinitions.CountAsync(ct);
        }
        await using (var db = f.OpenTenant(new ArtifactPublicationFailure(artifactId)))
        {
            await Assert.ThrowsAsync<ArtimationPolicyException>(() => new ArtifactAutomationExperienceTenantService(db)
                .PublishBindingAsync(f.Target, artifactId, token, configToken, f.RecipeVersionId, current, ct));
        }
        await using var verify = f.OpenTenant(); var retained = await verify.Artifacts.SingleAsync(x => x.Id == artifactId, ct);
        Assert.Null(retained.ArtifactDefinitionId); Assert.Equal(token, retained.ConcurrencyToken);
        Assert.Equal(before, await verify.ArtifactDefinitions.CountAsync(ct));
        Assert.False(await verify.ArtifactDefinitions.AnyAsync(x => x.Key == "artifact." + artifactId.ToString("N") + ".automation", ct));
        var config = await verify.OrganizationArtifactConfigurations.SingleAsync(x => x.ArtifactId == artifactId, ct);
        Assert.Null(config.ArtimationVersionId); Assert.Equal(configToken, config.ConcurrencyToken);
        Assert.Empty(await verify.Set<ArtifactArtimationOrigin>().Where(x => x.ArtifactId == artifactId).ToArrayAsync(ct));
        Assert.Empty(await verify.ArtimationAuditEvents.Where(x => x.EventType == "artimation.artifact_binding.published").ToArrayAsync(ct));
    });
    private static ActiveSecurityContext ArtifactPublicationContext(Fixture f) => ArtifactUiContext(f) with {
        Permissions = ArtifactUiContext(f).Permissions.Concat([ArtyPermissions.Artimation.Automation.Publish,
            ArtifactDefinitionPermissions.Manage, ArtifactDefinitionPermissions.Publish]).ToHashSet() };
    private sealed class ArtifactPublicationFailure(Guid artifactId) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Artifact>().Any(x => x.Entity.Id == artifactId && x.State == EntityState.Modified))
                throw new DbUpdateConcurrencyException("Synthetic final checkpoint conflict.");
            return ValueTask.FromResult(result);
        }
    }
}