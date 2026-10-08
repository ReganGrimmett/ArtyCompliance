using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtifactAutomationExperienceTests
{
    [Fact]
    public async Task Artifact_publication_pins_exact_versions_replays_and_preserves_historical_contract()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = PublicationContext(target);
        var artifact = Artifact(target); artifact.ArtifactType = "evidence"; db.Add(artifact); await db.SaveChangesAsync();
        await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var recipe = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.ArtimationDefinitionId, 3), current);
        var token = artifact.ConcurrencyToken;
        var first = await service.PublishBindingAsync(target, artifact.Id, token, checkpoint.ConcurrencyToken!.Value, recipe.ArtimationVersionId, current);
        Assert.Equal(first, await service.PublishBindingAsync(target, artifact.Id, token, checkpoint.ConcurrencyToken.Value, recipe.ArtimationVersionId, current));
        var original = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.FrameworkMappings).SingleAsync();
        var originalJson = JsonSerializer.Serialize(new { original.Id, original.Fingerprint, original.ArtimationVersionId, original.ExpectedEvidenceMetadataJson });
        Assert.Equal(recipe.ArtimationVersionId, original.ArtimationVersionId); Assert.NotEqual(token, first.ArtifactConcurrencyToken);
        var definition = await db.ArtifactDefinitions.SingleAsync(); Assert.Equal("Published", definition.Status);
        Assert.Null(artifact.CurrentVersionId); Assert.Empty(await db.ArtimationJobs.ToArrayAsync());
        var secondRecipe = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id, recipe.ArtimationDefinitionId);
        var second = await service.PublishBindingAsync(target, artifact.Id, first.ArtifactConcurrencyToken, first.Checkpoint.ConcurrencyToken!.Value, secondRecipe.ArtimationVersionId, current);
        Assert.Equal(first.ArtifactDefinitionId, second.ArtifactDefinitionId); Assert.NotEqual(first.ArtifactDefinitionVersionId, second.ArtifactDefinitionVersionId);
        Assert.Equal(2, await db.ArtifactDefinitionVersions.CountAsync());
        db.ChangeTracker.Clear(); var retained = await db.ArtifactDefinitionVersions.AsNoTracking().SingleAsync(x => x.Id == original.Id);
        Assert.Equal(originalJson, JsonSerializer.Serialize(new { retained.Id, retained.Fingerprint, retained.ArtimationVersionId, retained.ExpectedEvidenceMetadataJson }));
        Assert.Single(await db.Set<ArtifactDefinitionApplicabilityRule>().Where(x => x.ArtifactDefinitionVersionId == second.ArtifactDefinitionVersionId).ToArrayAsync());
        Assert.Equal(secondRecipe.ArtimationVersionId, (await db.OrganizationArtifactConfigurations.SingleAsync()).ArtimationVersionId);
        Assert.Equal(2, await db.ArtimationAuditEvents.CountAsync(x => x.EventType == "artimation.artifact_binding.published"));
        var origin = Assert.Single(await db.Set<ArtifactArtimationOrigin>().ToArrayAsync());
        Assert.Equal(artifact.Id, origin.ArtifactId); Assert.Equal(target, origin.TargetOrganizationId); Assert.Equal(first.ArtifactDefinitionId, origin.ArtifactDefinitionId);
    }
    [Fact]
    public async Task Republishing_same_recipe_refreshes_changed_objective_mapping_snapshot_and_then_replays()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = PublicationContext(target);
        var artifact = Artifact(target); artifact.ArtifactType = "evidence"; db.Add(artifact); await db.SaveChangesAsync();
        await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var recipe = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.ArtimationDefinitionId, 3), current);
        var first = await service.PublishBindingAsync(target, artifact.Id, artifact.ConcurrencyToken,
            checkpoint.ConcurrencyToken!.Value, recipe.ArtimationVersionId, current);

        await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var refreshed = await service.PublishBindingAsync(target, artifact.Id, first.ArtifactConcurrencyToken,
            first.Checkpoint.ConcurrencyToken!.Value, recipe.ArtimationVersionId, current);

        Assert.Equal(first.ArtifactDefinitionId, refreshed.ArtifactDefinitionId);
        Assert.NotEqual(first.ArtifactDefinitionVersionId, refreshed.ArtifactDefinitionVersionId);
        Assert.Equal(2, await db.ArtifactDefinitionVersions.CountAsync());
        var currentVersion = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.FrameworkMappings)
            .SingleAsync(x => x.Id == refreshed.ArtifactDefinitionVersionId);
        Assert.Equal(2, currentVersion.FrameworkMappings.Count);
        Assert.Equal(refreshed, await service.PublishBindingAsync(target, artifact.Id, refreshed.ArtifactConcurrencyToken,
            refreshed.Checkpoint.ConcurrencyToken!.Value, recipe.ArtimationVersionId, current));
        Assert.Equal(2, await db.ArtimationAuditEvents.CountAsync(x => x.EventType == "artimation.artifact_binding.published"));
    }

    [Theory]
    [InlineData("publish")][InlineData("manage")][InlineData("definition-publish")][InlineData("actor")][InlineData("target")][InlineData("assessment")]
    public async Task Publication_requires_all_existing_authority_before_mutation(string cause)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); artifact.ArtifactType = "evidence"; db.Add(artifact); await db.SaveChangesAsync();
        var current = PublicationContext(target);
        current = cause switch { "actor" => current with { ActorOrganizationId = Guid.NewGuid() }, "target" => current with { TargetOrganizationId = Guid.NewGuid() },
            "assessment" => current with { AssessmentId = Guid.NewGuid() }, _ => current };
        var denied = cause switch { "publish" => P.Automation.Publish, "manage" => ArtifactDefinitionPermissions.Manage,
            "definition-publish" => ArtifactDefinitionPermissions.Publish, _ => "" };
        current = current with { Permissions = current.Permissions.Where(x => x != denied).ToHashSet() };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ArtifactAutomationExperienceTenantService(db)
            .PublishBindingAsync(target, artifact.Id, artifact.ConcurrencyToken, Guid.NewGuid(), Guid.NewGuid(), current));
        Assert.Empty(await db.ArtifactDefinitions.ToArrayAsync()); Assert.Null(artifact.ArtifactDefinitionId);
    }
    [Theory]
    [InlineData("foreign-recipe")][InlineData("foreign-artifact")][InlineData("retired")][InlineData("artifact-token")][InlineData("configuration-token")]
    [InlineData("unpublished")][InlineData("pending-review")][InlineData("missing-mapping")][InlineData("invalid-mapping")]
    public async Task Invalid_publication_cannot_create_a_canonical_definition_or_execution(string cause)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = PublicationContext(target); var artifact = Artifact(target); artifact.ArtifactType = "evidence";
        db.Add(artifact); await db.SaveChangesAsync(); var mapping = await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var version = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(version.ArtimationDefinitionId, 3), current);
        var recipe = await db.ArtimationDefinitions.SingleAsync();
        var requestedVersion = version.ArtimationVersionId;
        if (cause == "foreign-recipe") requestedVersion = (await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, Guid.NewGuid(), current.UserId, Guid.NewGuid())).ArtimationVersionId;
        if (cause == "foreign-artifact") artifact.OwnerOrganizationId = Guid.NewGuid();
        if (cause == "retired") recipe.Status = "Retired";
        if (cause == "unpublished") recipe.CurrentPublishedVersionNumber = null;
        if (cause == "pending-review") artifact.PublicationState = OrganizationArtifactPublicationStates.PendingApproval;
        if (cause == "missing-mapping") db.Remove(mapping);
        if (cause == "invalid-mapping") mapping.FrameworkVersionId = Guid.NewGuid();
        await db.SaveChangesAsync();
        var operation = () => service.PublishBindingAsync(target, artifact.Id, cause == "artifact-token" ? Guid.NewGuid() : artifact.ConcurrencyToken,
            cause == "configuration-token" ? Guid.NewGuid() : checkpoint.ConcurrencyToken!.Value, requestedVersion, current);
        if (cause == "foreign-artifact") await Assert.ThrowsAsync<ArtimationNotFoundException>(operation);
        else if (cause == "invalid-mapping") await Assert.ThrowsAsync<ArtifactDefinitionOperationValidationException>(operation);
        else await Assert.ThrowsAsync<ArtimationPolicyException>(operation);
        Assert.Empty(await db.ArtifactDefinitions.ToArrayAsync()); Assert.Empty(await db.ArtifactDefinitionVersions.ToArrayAsync()); Assert.Null(artifact.ArtifactDefinitionId);
        Assert.Null((await db.OrganizationArtifactConfigurations.SingleAsync()).ArtimationVersionId); Assert.Empty(await db.ArtimationJobs.ToArrayAsync());
    }
    [Fact]
    public async Task Artifact_activation_selects_the_owned_Recipe_current_published_version_server_side()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = PublicationContext(target);
        var artifact = Artifact(target); artifact.ArtifactType = "evidence"; db.Add(artifact); await db.SaveChangesAsync();
        await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var recipe = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.ArtimationDefinitionId, 3), current);

        var receipt = await service.PublishCurrentBindingAsync(target, artifact.Id, artifact.ConcurrencyToken,
            checkpoint.ConcurrencyToken!.Value, current);

        Assert.Equal(recipe.ArtimationDefinitionId, receipt.RecipeId);
        Assert.Equal(recipe.ArtimationVersionId, receipt.RecipeVersionId);
        Assert.Equal(recipe.ArtimationVersionId, (await db.OrganizationArtifactConfigurations.SingleAsync()).ArtimationVersionId);
    }

    [Fact]
    public async Task Artifact_activation_refuses_to_silently_bind_an_older_version_when_the_owned_Recipe_has_a_draft()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = PublicationContext(target);
        var artifact = Artifact(target); artifact.ArtifactType = "evidence"; db.Add(artifact); await db.SaveChangesAsync();
        await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var recipe = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id);
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.ArtimationDefinitionId, 3), current);
        var root = await db.ArtimationDefinitions.SingleAsync(x => x.Id == recipe.ArtimationDefinitionId);
        var actor = new ArtimationActorContext(current.UserId, target, target, "DirectMember", null, null);
        await new ArtimationRecipeTenantService(db).SaveDraftAsync(new(root.Id, root.ConcurrencyToken,
            new("Changed automation", null, 2, "Windows", "microsoft.graph",
                """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""",
                ["Commercial"], ["graph.microsoft.com"]), actor));

        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.PublishCurrentBindingAsync(target, artifact.Id,
            artifact.ConcurrencyToken, checkpoint.ConcurrencyToken!.Value, current));

        Assert.Equal("artimation.artifact_binding.recipe_publication_required", error.Code);
        Assert.Null((await db.OrganizationArtifactConfigurations.SingleAsync()).ArtimationVersionId);
        Assert.Empty(await db.ArtifactDefinitions.ToArrayAsync());
    }
    [Fact]
    public async Task Pending_review_blocks_recipe_creation_and_checkpoint_edits()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target);
        artifact.PublicationState = OrganizationArtifactPublicationStates.PendingApproval; db.Add(artifact); await db.SaveChangesAsync();
        var service = new ArtifactAutomationExperienceTenantService(db);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.CreateRecipeAsync(target, artifact.Id, artifact.ConcurrencyToken, null, Context(target)));
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(null, 0), Context(target)));
        Assert.Empty(await db.ArtimationDefinitions.ToArrayAsync()); Assert.Empty(await db.OrganizationArtifactConfigurations.ToArrayAsync());
    }
    [Theory]
    [InlineData(false)][InlineData(true)]
    public async Task Binding_preserves_explicit_prior_applicability_and_fails_closed_when_its_rule_is_missing(bool missingRule)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var current = PublicationContext(target); var artifact = Artifact(target); artifact.ArtifactType = "evidence";
        db.Add(artifact); await db.SaveChangesAsync(); var mapping = await ArtifactAutomationPublicationFixture.MapObjectiveAsync(db, artifact);
        var recipe = await ArtifactAutomationPublicationFixture.PublishRecipeAsync(db, target, current.UserId, artifact.Id);
        var technology = new InScopeTechnologyDefinition { StableKey = "governed-scope", Name = "Governed scope", TargetOrganizationId = target, OwnerOrganizationId = target };
        db.Add(technology); await db.SaveChangesAsync();
        var actor = new Arty.Api.Data.Tenant.Definitions.DefinitionActorContext(current.UserId, target, "DirectMember", null, null);
        var lifecycle = new ArtifactDefinitionTenantService(db);
        var original = await lifecycle.CreateAsync(new(target, "prior.artifact.contract", "Customer", target, actor));
        var draft = new ArtifactDefinitionDraft("Prior evidence contract", null, "evidence", "Optional", "Automatic", "Preserve collection guidance",
            """{"acceptedFormats":["json"],"freshnessDays":7}""", null, null, recipe.ArtimationDefinitionId, recipe.ArtimationVersionId,
            DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddYears(1),
            [new(mapping.FrameworkId, mapping.FrameworkVersionId, mapping.LogicalNodeId, "Node")],
            [new("Objective", mapping.FrameworkId, "Pinned", mapping.FrameworkVersionId, mapping.LogicalNodeId)],
            new("Restricted", [technology.Id], "Unrestricted", []));
        var saved = await lifecycle.SaveDraftAsync(new(original.Id, original.ConcurrencyToken, draft, actor));
        var prior = await lifecycle.PublishAsync(new(original.Id, saved.ConcurrencyToken, actor, target));
        artifact.ArtifactDefinitionId = original.Id; artifact.ArtifactDefinitionVersionId = prior.VersionId; await db.SaveChangesAsync();
        var service = new ArtifactAutomationExperienceTenantService(db);
        var checkpoint = await service.SaveAsync(target, artifact.Id, artifact.ConcurrencyToken, null, new(recipe.ArtimationDefinitionId, 3), current);
        var rule = await db.Set<ArtifactDefinitionApplicabilityRule>().SingleAsync(x => x.ArtifactDefinitionVersionId == prior.VersionId);
        if (missingRule) { db.Remove(rule); await db.SaveChangesAsync(); }
        if (missingRule)
        {
            await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.PublishBindingAsync(target, artifact.Id, artifact.ConcurrencyToken,
                checkpoint.ConcurrencyToken!.Value, recipe.ArtimationVersionId, current));
            Assert.Single(await db.ArtifactDefinitions.ToArrayAsync()); Assert.Equal(prior.VersionId, artifact.ArtifactDefinitionVersionId); return;
        }
        var published = await service.PublishBindingAsync(target, artifact.Id, artifact.ConcurrencyToken, checkpoint.ConcurrencyToken!.Value, recipe.ArtimationVersionId, current);
        var copy = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.Relationships).SingleAsync(x => x.Id == published.ArtifactDefinitionVersionId);
        Assert.Equal(draft.ExpectedEvidenceMetadataJson, copy.ExpectedEvidenceMetadataJson); Assert.Equal(draft.RequirementLevel, copy.RequirementLevel);
        Assert.Equal(draft.CollectionInstructions, copy.CollectionInstructions); Assert.Equal(draft.EffectiveToUtc, copy.EffectiveToUtc);
        Assert.Equal(mapping.FrameworkVersionId, Assert.Single(copy.Relationships).TargetVersionId);
        var copiedRule = await db.Set<ArtifactDefinitionApplicabilityRule>().SingleAsync(x => x.ArtifactDefinitionVersionId == copy.Id);
        Assert.Equal("Restricted", copiedRule.TechnologyMode); Assert.Equal("Unrestricted", copiedRule.ServiceAgreementMode);
        Assert.Equal(technology.Id, (await db.Set<ArtifactDefinitionTechnologyApplicability>().SingleAsync(x => x.ArtifactDefinitionVersionId == copy.Id)).InScopeTechnologyDefinitionId);
        Assert.Equal(prior.Fingerprint, (await db.ArtifactDefinitionVersions.AsNoTracking().SingleAsync(x => x.Id == prior.VersionId)).Fingerprint);
    }
    private static ActiveSecurityContext PublicationContext(Guid target) => Context(target) with { Permissions = Context(target).Permissions.Concat(
        [P.Automation.Publish, ArtifactDefinitionPermissions.Manage, ArtifactDefinitionPermissions.Publish]).ToHashSet() };
}
internal static class ArtifactAutomationPublicationFixture
{
    internal static async Task<OrganizationArtifactObjectiveMapping> MapObjectiveAsync(TenantDbContext db, Artifact artifact, CancellationToken ct = default)
    {
        var framework = new FrameworkDefinition { Code = "ARTIFACT-" + Guid.NewGuid().ToString("N"), Name = "Artifact publication acceptance",
            Layer = Arty.Application.Frameworks.FrameworkLayers.OrganizationConfiguration, OriginOrganizationId = artifact.OwnerOrganizationId!.Value, CreatedByUserId = Guid.NewGuid() };
        var version = new FrameworkVersion { FrameworkId = framework.Id, VersionLabel = "1.0", Revision = "1", Status = "Published", CreatedByUserId = framework.CreatedByUserId, PublishedAtUtc = DateTime.UtcNow };
        framework.CurrentPublishedVersionId = version.Id;
        var node = new FrameworkNode { FrameworkVersionId = version.Id, LogicalNodeId = Guid.NewGuid(), Key = "objective.1", CanonicalType = "Objective",
            DisplayType = "Objective", Code = "TEST.1", Title = "Mapped objective", IsAssessable = true, SortOrder = 1 };
        var mapping = new OrganizationArtifactObjectiveMapping { ArtifactId = artifact.Id, TargetOrganizationId = artifact.OwnerOrganizationId!.Value,
            FrameworkId = framework.Id, FrameworkVersionId = version.Id, FrameworkNodeId = node.Id, LogicalNodeId = node.LogicalNodeId };
        db.AddRange(framework, version, node, mapping); await db.SaveChangesAsync(ct); return mapping;
    }
    internal static async Task<PublishedArtimationRecipeDescriptor> PublishRecipeAsync(TenantDbContext db, Guid target, Guid user, Guid artifactId, Guid? id = null)
    {
        var actor = new ArtimationActorContext(user, target, target, "DirectMember", null, null); var service = new ArtimationRecipeTenantService(db);
        var state = id.HasValue ? await db.ArtimationDefinitions.SingleAsync(x => x.Id == id) : null;
        var created = state is null ? await service.CreateAsync(new("artifact." + artifactId.ToString("N"), "Organization", target, target, actor)) :
            new ArtimationDefinitionState(state.Id, state.Key, state.SourceType, state.OwnerOrganizationId, state.Status, state.CurrentPublishedVersionNumber, state.DraftBaseVersionNumber, state.ConcurrencyToken);
        var saved = await service.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, new("Acceptance Recipe", null, 2, "Windows", "microsoft.graph",
            """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""", ["Commercial"], ["graph.microsoft.com"]), actor));
        return await service.PublishAsync(new(created.Id, saved.ConcurrencyToken, actor));
    }
}
