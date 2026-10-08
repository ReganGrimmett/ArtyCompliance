using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;
public sealed record ArtifactAutomationPublicationReceipt(ArtifactAutomationExperience Checkpoint, Guid ArtifactConcurrencyToken,
    Guid ArtifactDefinitionId, Guid ArtifactDefinitionVersionId, Guid RecipeId, Guid RecipeVersionId);
public sealed partial class ArtifactAutomationExperienceTenantService
{
    public async Task<ArtifactAutomationPublicationReceipt> PublishCurrentBindingAsync(Guid target, Guid id, Guid artifactToken,
        Guid expectedToken, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, true);
        ArtimationAutomationWorkspaceService.RequireMutation(current, target, P.Automation.Publish);
        var config = await db.OrganizationArtifactConfigurations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ArtifactId == id && x.TargetOrganizationId == target, ct) ?? throw Invalid();
        var checkpoint = ReadDraft(config.AutomationConfigurationJson);
        if (!checkpoint.RecipeId.HasValue || !await IsArtifactRecipeAsync(target, id, checkpoint.RecipeId.Value, true, ct)) throw Invalid();
        var root = await db.ArtimationDefinitions.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == checkpoint.RecipeId.Value && x.OwnerOrganizationId == target && x.SourceType == "Organization" && x.Status != "Retired", ct)
            ?? throw Invalid();
        if (!string.IsNullOrWhiteSpace(root.DraftRecipeJson) || !root.CurrentPublishedVersionNumber.HasValue)
            throw new ArtimationPolicyException("artimation.artifact_binding.recipe_publication_required",
                "Publish the saved Artifact automation before activating it.");
        var versionId = await db.ArtimationVersions.AsNoTracking()
            .Where(x => x.ArtimationDefinitionId == root.Id && x.VersionNumber == root.CurrentPublishedVersionNumber.Value)
            .Select(x => x.Id).SingleOrDefaultAsync(ct);
        if (versionId == Guid.Empty) throw Invalid();
        return await PublishBindingAsync(target, id, artifactToken, expectedToken, versionId, current, ct);
    }
    public async Task<ArtifactAutomationPublicationReceipt> PublishBindingAsync(Guid target, Guid id, Guid artifactToken,
        Guid expectedToken, Guid recipeVersionId, ActiveSecurityContext current, CancellationToken ct = default)
    {
        Require(current, target, true);
        ArtimationAutomationWorkspaceService.RequireMutation(current, target, P.Automation.Publish);
        if (recipeVersionId == Guid.Empty) throw Invalid();
        var artifact = await db.Artifacts.SingleOrDefaultAsync(x => x.Id == id && x.OwnerOrganizationId == target &&
            x.OwnershipKind == "Organization" && !x.IsDeleted && !x.IsArchived && x.CollectionMethod == "Automatic", ct)
            ?? throw new ArtimationNotFoundException("Automatic Artifact was not found in the authorized Target.");
        if (artifact.PublicationState == OrganizationArtifactPublicationStates.PendingApproval) throw Conflict();
        var config = await db.OrganizationArtifactConfigurations.SingleOrDefaultAsync(x => x.ArtifactId == id && x.TargetOrganizationId == target, ct) ?? throw Invalid();
        var checkpoint = ReadDraft(config.AutomationConfigurationJson);
        if (!checkpoint.RecipeId.HasValue || !await IsArtifactRecipeAsync(target, id, checkpoint.RecipeId.Value, true, ct)) throw Invalid();
        var recipe = await db.ArtimationVersions.AsNoTracking().Include(x => x.Definition).SingleOrDefaultAsync(x => x.Id == recipeVersionId &&
            x.ArtimationDefinitionId == checkpoint.RecipeId && x.Definition.OwnerOrganizationId == target && x.Definition.SourceType == "Organization" &&
            (x.Definition.Status == "Published" || x.Definition.Status == "Draft") && x.VersionNumber > 0 &&
            x.Definition.CurrentPublishedVersionNumber >= x.VersionNumber, ct) ?? throw Invalid();
        if (string.IsNullOrWhiteSpace(recipe.ExecutablePlanJson) || string.IsNullOrWhiteSpace(recipe.ExecutablePlanFingerprint)) throw Invalid();
        var key = "artifact." + id.ToString("N") + ".automation";
        // A dedicated canonical Definition prevents changing another Artifact's shared template.
        var root = await db.ArtifactDefinitions.SingleOrDefaultAsync(x => x.Key == key && x.SourceType == "Customer" && x.SourceOrganizationId == target, ct);
        if (root is { Status: "Retired" }) throw Invalid();
        var origin = root is null ? null : await db.Set<ArtifactArtimationOrigin>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.ArtifactDefinitionId == root.Id, ct);
        if (root is not null && (origin is null || origin.ArtifactId != id || origin.TargetOrganizationId != target))
            throw new ArtimationPolicyException("artimation.artifact_origin.invalid", "The existing canonical Definition has no matching immutable Artifact origin.");
        var mappings = await db.OrganizationArtifactObjectiveMappings.AsNoTracking().Where(x => x.ArtifactId == id && x.TargetOrganizationId == target)
            .OrderBy(x => x.FrameworkVersionId).ThenBy(x => x.LogicalNodeId).Select(x => new ArtifactDefinitionFrameworkMappingInput(
                x.FrameworkId, x.FrameworkVersionId, x.LogicalNodeId, ArtifactDefinitionMappingScopes.Node)).ToArrayAsync(ct);
        if (mappings.Length == 0) throw new ArtimationPolicyException("artimation.artifact_binding.mapping_required", "Map the Artifact to an authorized framework objective before publishing its automation.");
        if (root is not null && artifact.ArtifactDefinitionId == root.Id && artifact.ArtifactDefinitionVersionId.HasValue &&
            config.ArtimationDefinitionId == recipe.ArtimationDefinitionId && config.ArtimationVersionId == recipe.Id &&
            await db.ArtifactDefinitionVersions.AsNoTracking().AnyAsync(x => x.Id == artifact.ArtifactDefinitionVersionId &&
                x.ArtifactDefinitionId == root.Id && x.ArtimationDefinitionId == recipe.ArtimationDefinitionId && x.ArtimationVersionId == recipe.Id, ct))
        {
            var publishedMappings = await db.Set<ArtifactDefinitionFrameworkMapping>().AsNoTracking()
                .Where(x => x.ArtifactDefinitionVersionId == artifact.ArtifactDefinitionVersionId.Value)
                .Select(x => new { x.FrameworkId, x.FrameworkVersionId, x.LogicalNodeId, x.MappingScope }).ToArrayAsync(ct);
            if (publishedMappings.Length == mappings.Length && publishedMappings.All(published => mappings.Any(current =>
                current.FrameworkId == published.FrameworkId && current.FrameworkVersionId == published.FrameworkVersionId &&
                current.LogicalNodeId == published.LogicalNodeId && current.MappingScope == published.MappingScope)))
                return Receipt(artifact, config, checkpoint, recipe.Id);
        }
        if (artifact.ConcurrencyToken != artifactToken || config.ConcurrencyToken != expectedToken) throw Conflict();
        // Preserve the existing canonical Definition's evidence, relationship and applicability contract.
        if (artifact.ArtifactDefinitionId.HasValue != artifact.ArtifactDefinitionVersionId.HasValue) throw Invalid();
        ArtifactDefinitionDraft? previous = null;
        if (artifact.ArtifactDefinitionId.HasValue && artifact.ArtifactDefinitionVersionId.HasValue)
        {
            var published = await db.ArtifactDefinitionVersions.AsNoTracking().Include(x => x.Relationships).SingleOrDefaultAsync(x => x.Id == artifact.ArtifactDefinitionVersionId && x.ArtifactDefinitionId == artifact.ArtifactDefinitionId, ct);
            if (published is null) throw Invalid();
            var rule = await db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
                .SingleOrDefaultAsync(x => x.ArtifactDefinitionVersionId == published.Id, ct) ?? throw Invalid();
            var technologies = await db.Set<ArtifactDefinitionTechnologyApplicability>().AsNoTracking()
                .Where(x => x.ArtifactDefinitionVersionId == published.Id).Select(x => x.InScopeTechnologyDefinitionId).ToArrayAsync(ct);
            var agreements = await db.Set<ArtifactDefinitionServiceAgreementApplicability>().AsNoTracking()
                .Where(x => x.ArtifactDefinitionVersionId == published.Id).Select(x => x.ServiceAgreementDefinitionId).ToArrayAsync(ct);
            previous = new(published.Name, published.Description, published.ArtifactType, published.RequirementLevel,
                published.CollectionMethod, published.CollectionInstructions, published.ExpectedEvidenceMetadataJson,
                published.CustomFieldSchemaRegistryId, published.CustomFieldSchemaVersionNumber,
                published.ArtimationDefinitionId, published.ArtimationVersionId, published.EffectiveFromUtc, published.EffectiveToUtc,
                mappings, published.Relationships.Select(x => new ArtifactDefinitionRelationshipInput(
                    x.RelationshipType, x.TargetId, x.ReferenceMode, x.TargetVersionId, x.LogicalNodeId)).ToArray(),
                new(rule.TechnologyMode, technologies, rule.ServiceAgreementMode, agreements));
        }
        var draft = previous is null ? new ArtifactDefinitionDraft(artifact.Name, artifact.Description, artifact.ArtifactType, "Required", "Automatic",
            config.CollectionInstructions, "{}", null, null, recipe.ArtimationDefinitionId, recipe.Id, null, null, mappings, [], ArtifactApplicabilityDraft.Unrestricted()) :
            previous with { Name = artifact.Name, Description = artifact.Description, ArtifactType = artifact.ArtifactType, CollectionMethod = "Automatic",
                CollectionInstructions = config.CollectionInstructions ?? previous.CollectionInstructions, ArtimationDefinitionId = recipe.ArtimationDefinitionId, ArtimationVersionId = recipe.Id, FrameworkMappings = mappings };
        var actor = new DefinitionActorContext(current.UserId, current.ActorOrganizationId, current.AccessPath.ToString(), null, current.AccessGrantId);
        var shape = ArtifactDefinitionValidator.Validate(draft);
        if (!shape.IsValid) throw new ArtifactDefinitionOperationValidationException(shape.Errors);
        try { await new ArtifactApplicabilityTenantService(db).ValidatePublicationDraftAsync(target, draft, actor, ct); }
        catch (ArtifactApplicabilityValidationException error) { throw new ArtifactDefinitionOperationValidationException(
            [new(error.Code, "$.applicability", error.Message)]); }
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        var lifecycle = new ArtifactDefinitionTenantService(db);
        var state = root is null ? await lifecycle.CreateAsync(new(target, key, "Customer", target, actor), ct) :
            new ArtifactDefinitionRegistryState(root.Id, root.Key, root.SourceType, root.SourceOrganizationId, root.Status, root.CurrentPublishedVersionNumber, root.DraftBaseVersionNumber, root.ConcurrencyToken);
        state = await lifecycle.SaveDraftAsync(new(state.Id, state.ConcurrencyToken, draft, actor), ct);
        var publication = await lifecycle.PublishAsync(new(state.Id, state.ConcurrencyToken, actor, target), ct);
        if (root is null) db.Set<ArtifactArtimationOrigin>().Add(new() { ArtifactDefinitionId = publication.ArtifactDefinitionId,
            ArtifactId = id, TargetOrganizationId = target, CreatedByUserId = current.UserId,
            ActorOrganizationId = current.ActorOrganizationId!.Value, CreatedAtUtc = DateTime.UtcNow });
        artifact.ArtifactDefinitionId = publication.ArtifactDefinitionId;
        artifact.ArtifactDefinitionVersionId = publication.VersionId;
        artifact.ConcurrencyToken = Guid.NewGuid(); artifact.UpdatedAtUtc = DateTime.UtcNow;
        artifact.PublicationState = OrganizationArtifactPublicationStates.Draft;
        config.ArtimationDefinitionId = recipe.ArtimationDefinitionId; config.ArtimationVersionId = recipe.Id;
        config.ConcurrencyToken = Guid.NewGuid(); config.UpdatedAtUtc = DateTime.UtcNow;
        db.ArtimationAuditEvents.Add(new() { EventType = "artimation.artifact_binding.published", ArtimationDefinitionId = recipe.ArtimationDefinitionId,
            ArtimationVersionId = recipe.Id, UserId = current.UserId, ActorOrganizationId = current.ActorOrganizationId!.Value,
            TargetOrganizationId = target, AccessPath = current.AccessPath.ToString(), MetadataJson = JsonSerializer.Serialize(new {
                artifactId = id, publication.ArtifactDefinitionId, artifactDefinitionVersionId = publication.VersionId, recipeVersionId = recipe.Id }, Json), OccurredAtUtc = DateTime.UtcNow });
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw Conflict(); }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Receipt(artifact, config, checkpoint, recipe.Id);
    }
    private static ArtifactAutomationPublicationReceipt Receipt(Artifact artifact, OrganizationArtifactConfiguration config, ArtifactAutomationUiDraft checkpoint, Guid recipeVersion) =>
        new(new(config.TargetOrganizationId, artifact.Id, config.ConcurrencyToken, checkpoint), artifact.ConcurrencyToken,
            artifact.ArtifactDefinitionId!.Value, artifact.ArtifactDefinitionVersionId!.Value, checkpoint.RecipeId!.Value, recipeVersion);
}
