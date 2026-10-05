using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtifactAutomationExperienceTests
{
    [Fact]
    public async Task Checkpoint_preserves_runtime_binding_and_configuration_and_recovers_after_new_service()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = Context(target);
        var artifact = Artifact(target); var recipe = Recipe(target); var definition = Guid.NewGuid(); var version = Guid.NewGuid();
        var config = new OrganizationArtifactConfiguration { ArtifactId = artifact.Id, TargetOrganizationId = target,
            ArtimationDefinitionId = definition, ArtimationVersionId = version, AutomationConfigurationJson = "{\"existingPolicy\":{\"timeout\":120}}" };
        db.AddRange(artifact, recipe, config); await db.SaveChangesAsync();
        var original = config.ConcurrencyToken;
        var saved = await new ArtifactAutomationExperienceTenantService(db).SaveAsync(target, artifact.Id, artifact.ConcurrencyToken,
            original, new(recipe.Id, 2), current);
        Assert.NotEqual(original, saved.ConcurrencyToken);
        Assert.Equal(definition, config.ArtimationDefinitionId); Assert.Equal(version, config.ArtimationVersionId);
        Assert.Equal(120, JsonNode.Parse(config.AutomationConfigurationJson)!["existingPolicy"]!["timeout"]!.GetValue<int>());
        var recovered = await new ArtifactAutomationExperienceTenantService(db).ReadAsync(target, artifact.Id, current);
        Assert.Equal(saved, recovered);
        Assert.Contains(await db.ArtimationAuditEvents.ToArrayAsync(), x => x.TargetOrganizationId == target && x.EventType == "artimation.artifact_ui.checkpointed");
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => new ArtifactAutomationExperienceTenantService(db)
            .SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, original, new(recipe.Id, 1), current));
    }
    [Fact]
    public async Task Initial_checkpoint_creates_only_presentation_configuration_without_execution_authority()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var recipe = Recipe(target);
        db.AddRange(artifact, recipe); await db.SaveChangesAsync(); var service = new ArtifactAutomationExperienceTenantService(db);
        var initial = await service.ReadAsync(target, artifact.Id, Context(target)); Assert.Null(initial.ConcurrencyToken); Assert.Null(initial.Draft.RecipeId);
        await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.Id, 0), Context(target));
        var config = await db.OrganizationArtifactConfigurations.SingleAsync(); Assert.Null(config.ArtimationVersionId);
        Assert.Null(config.IntegrationConnectionId); Assert.Null(config.ScheduleExpression); Assert.Empty(await db.ArtimationJobs.ToArrayAsync());
        Assert.Null(artifact.ArtifactDefinitionId);
    }
    [Theory]
    [InlineData("target")][InlineData("actor")][InlineData("assessment")][InlineData("edit")][InlineData("artifact")][InlineData("view")][InlineData("grant")]
    public async Task Invalid_mutation_authority_cannot_checkpoint(string cause)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var recipe = Recipe(target);
        db.AddRange(artifact, recipe); await db.SaveChangesAsync(); var current = Context(target);
        current = cause switch { "target" => current with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => current with { ActorOrganizationId = Guid.NewGuid() }, "assessment" => current with { AssessmentId = Guid.NewGuid() },
            "grant" => current with { AccessGrantId = Guid.NewGuid() }, _ => current };
        var permission = cause switch { "edit" => P.Automation.Edit, "artifact" => ArtyPermissions.Artifact.Upload, "view" => ArtyPermissions.Artifact.View, _ => "" };
        if (permission != "") current = current with { Permissions = current.Permissions.Where(x => x != permission).ToHashSet() };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ArtifactAutomationExperienceTenantService(db)
            .SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.Id, 0), current));
        Assert.Empty(await db.OrganizationArtifactConfigurations.ToArrayAsync());
    }
    [Theory]
    [InlineData("foreign-artifact")][InlineData("foreign-recipe")][InlineData("retired-recipe")][InlineData("archived")][InlineData("manual")][InlineData("step")][InlineData("artifact-token")]
    public async Task Invalid_reference_or_lifecycle_fails_before_persistence(string cause)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var recipe = Recipe(target);
        if (cause == "foreign-artifact") artifact.OwnerOrganizationId = Guid.NewGuid();
        if (cause == "foreign-recipe") recipe.OwnerOrganizationId = Guid.NewGuid();
        if (cause == "retired-recipe") recipe.Status = "Retired";
        if (cause == "archived") artifact.IsArchived = true;
        if (cause == "manual") artifact.CollectionMethod = "Manual";
        db.AddRange(artifact, recipe); await db.SaveChangesAsync();
        var operation = () => new ArtifactAutomationExperienceTenantService(db).SaveAsync(target, artifact.Id,
            cause == "artifact-token" ? Guid.NewGuid() : artifact.ConcurrencyToken, null, new(recipe.Id, cause == "step" ? 4 : 0), Context(target));
        if (cause is "foreign-artifact" or "manual") await Assert.ThrowsAsync<ArtimationNotFoundException>(operation);
        else await Assert.ThrowsAsync<ArtimationPolicyException>(operation);
        Assert.Empty(await db.OrganizationArtifactConfigurations.ToArrayAsync());
    }
    [Fact]
    public async Task Contextual_recipe_creation_requires_existing_artifact_and_replays_without_orphans()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); db.Add(artifact); await db.SaveChangesAsync();
        var service = new ArtifactAutomationExperienceTenantService(db);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.CreateRecipeAsync(target, Guid.NewGuid(), artifact.ConcurrencyToken, null, Context(target)));
        Assert.Empty(await db.ArtimationDefinitions.ToArrayAsync());
        var result = await service.CreateRecipeAsync(target, artifact.Id, artifact.ConcurrencyToken, null, Context(target));
        var replay = await service.CreateRecipeAsync(target, artifact.Id, artifact.ConcurrencyToken, null, Context(target));
        Assert.Equal(result, replay); var recipe = Assert.Single(await db.ArtimationDefinitions.ToArrayAsync());
        Assert.Equal(recipe.Id, result.Draft.RecipeId); Assert.Single(await db.OrganizationArtifactConfigurations.ToArrayAsync());
    }
    [Fact]
    public async Task Configured_inventory_and_legacy_redirects_return_only_real_current_Target_artifacts()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var recipe = Recipe(target);
        var foreign = Artifact(Guid.NewGuid()); var empty = Artifact(target); db.AddRange(artifact, recipe, foreign, empty); await db.SaveChangesAsync();
        var service = new ArtifactAutomationExperienceTenantService(db);
        await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.Id, 1), Context(target));
        db.Add(new OrganizationArtifactConfiguration { ArtifactId = foreign.Id, TargetOrganizationId = foreign.OwnerOrganizationId!.Value,
            AutomationConfigurationJson = "{\"artifactAutomationUi\":{\"recipeId\":\"" + recipe.Id + "\",\"wizardStep\":1}}" });
        await db.SaveChangesAsync();
        var inventory = await service.InventoryAsync(target, Context(target));
        Assert.Equal(1, inventory.TotalCount); Assert.Equal(artifact.Id, Assert.Single(inventory.Items).ArtifactId);
        Assert.Equal("Draft", inventory.Items[0].State); Assert.Null(inventory.Items[0].RecipeVersionId);
        Assert.Equal(artifact.Id, Assert.Single(await service.ContextsAsync(target, recipe.Id, true, Context(target))).ArtifactId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.InventoryAsync(Guid.NewGuid(), Context(target)));
    }
    [Fact]
    public async Task Invalid_creation_checkpoint_cannot_leave_an_orphan_recipe()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); db.Add(artifact); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => new ArtifactAutomationExperienceTenantService(db)
            .CreateRecipeAsync(target, artifact.Id, artifact.ConcurrencyToken, Guid.NewGuid(), Context(target)));
        Assert.Empty(await db.ArtimationDefinitions.ToArrayAsync());
    }
    [Fact]
    public async Task Null_or_unknown_nested_checkpoint_cannot_supply_runtime_authority()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); db.Add(artifact); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => new ArtifactAutomationExperienceTenantService(db)
            .SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, null!, Context(target)));
        Assert.Empty(await db.OrganizationArtifactConfigurations.ToArrayAsync());
        Assert.Throws<System.Text.Json.JsonException>(() => System.Text.Json.JsonSerializer.Deserialize<ArtifactAutomationUiDraft>(
            "{\"recipeId\":null,\"wizardStep\":0,\"targetOrganizationId\":\"00000000-0000-0000-0000-000000000001\"}", new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));
    }
    private static TenantDbContext Db() => new(new DbContextOptionsBuilder<TenantDbContext>().UseInMemoryDatabase("artifact-ui-" + Guid.NewGuid()).Options);
    private static ActiveSecurityContext Context(Guid target) => new(Guid.NewGuid(), target, target, null, AccessPath.DirectMember, null, null,
        new HashSet<string> { P.Automation.View, P.Automation.Edit, ArtyPermissions.Artifact.View, ArtyPermissions.Artifact.Upload });
    private static Artifact Artifact(Guid target) => new() { OwnerOrganizationId = target, CollectionMethod = "Automatic", Name = "Acceptance Artifact" };
    private static ArtimationDefinition Recipe(Guid target) => new() { OwnerOrganizationId = target, SourceType = "Organization", Key = "acceptance.recipe" };
}