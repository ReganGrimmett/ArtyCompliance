using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task Artifact_context_checkpoint_real_PostgreSQL_preserves_json_and_reconciles_inventory() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Contextual acceptance", CollectionMethod = "Automatic" };
        db.Artifacts.Add(artifact);
        db.OrganizationArtifactConfigurations.Add(new() { ArtifactId = artifact.Id, TargetOrganizationId = f.Target,
            AutomationConfigurationJson = "{\"preserved\":{\"flag\":true}}", CreatedByUserId = f.UserId, ActorOrganizationId = f.Target, AccessPath = "DirectMember" });
        await db.SaveChangesAsync(ct);
        var current = ArtifactUiContext(f);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var initial = await service.ReadAsync(f.Target, artifact.Id, current, ct);
        var created = await service.CreateRecipeAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, initial.ConcurrencyToken, current, ct);
        Assert.NotNull(created.Draft.RecipeId);
        var saved = await service.SaveAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, created.ConcurrencyToken, new(created.Draft.RecipeId, 2), current, ct);
        db.ChangeTracker.Clear();
        Assert.Equal(saved, await service.ReadAsync(f.Target, artifact.Id, current, ct));
        var config = await db.OrganizationArtifactConfigurations.SingleAsync(x => x.ArtifactId == artifact.Id, ct);
        Assert.Contains("\"preserved\"", config.AutomationConfigurationJson); Assert.Null(config.ArtimationVersionId);
        var page = await service.InventoryAsync(f.Target, current, query: "Contextual", ct: ct);
        Assert.Equal(1, page.TotalCount); Assert.Equal(artifact.Id, Assert.Single(page.Items).ArtifactId);
        Assert.Equal(artifact.Id, Assert.Single(await service.ContextsAsync(f.Target, created.Draft.RecipeId!.Value, true, current, ct)).ArtifactId);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.SaveAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, created.ConcurrencyToken, new(created.Draft.RecipeId, 3), current, ct));
        Assert.Equal(2, (await service.ReadAsync(f.Target, artifact.Id, current, ct)).Draft.WizardStep);
        Assert.Equal(saved, await service.CreateRecipeAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, initial.ConcurrencyToken, current, ct));
    });
    [Fact]
    public Task Artifact_context_invalid_creation_has_no_PostgreSQL_orphan_and_foreign_target_is_denied() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant(); var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Bound creation", CollectionMethod = "Automatic" };
        db.Artifacts.Add(artifact); await db.SaveChangesAsync(ct);
        var service = new ArtifactAutomationExperienceTenantService(db); var current = ArtifactUiContext(f);
        var before = await db.ArtimationDefinitions.CountAsync(ct);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.CreateRecipeAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, Guid.NewGuid(), current, ct));
        Assert.Equal(before, await db.ArtimationDefinitions.CountAsync(ct));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ReadAsync(f.ForeignTarget, artifact.Id, current, ct));
        var receipt = await service.CreateRecipeAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, null, current, ct);
        Assert.Equal(receipt, await service.CreateRecipeAsync(f.Target, artifact.Id, artifact.ConcurrencyToken, null, current, ct));
        Assert.Equal(before + 1, await db.ArtimationDefinitions.CountAsync(ct));
    });
    private static ActiveSecurityContext ArtifactUiContext(Fixture f) => new(f.UserId, f.Target, f.Target, null, AccessPath.DirectMember, null, null,
        new HashSet<string> { ArtyPermissions.Artimation.Automation.View, ArtyPermissions.Artimation.Automation.Edit, ArtyPermissions.Artifact.View, ArtyPermissions.Artifact.Upload });
}