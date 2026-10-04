using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationRecipeTenantService
{
    private async Task<IReadOnlyList<ArtimationRecipeReferenceImage>> ValidateReferenceImagesAsync(
        ArtimationDefinition definition, ArtimationCompiledRecipe compiled, CancellationToken cancellationToken)
    {
        var references = ArtimationRecipeReferenceImageRules.Parse(compiled.NormalizedRecipeJson, compiled.Plan);
        foreach (var reference in references)
        {
            var image = await _db.ArtimationReferenceImages.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == reference.ImageVersionId && value.OwnerOrganizationId == definition.OwnerOrganizationId &&
                value.RecipeDefinitionId == definition.Id && value.NodeId == reference.NodeId && value.State == "Ready",
                cancellationToken);
            if (image is null) throw ReferenceImageUnavailable();
            var version = ArtimationReferenceImageTenantService.Version(image);
            if (reference.Sha256 != version.Sha256Hex || reference.Fingerprint != version.Fingerprint)
                throw ReferenceImageUnavailable();
        }
        return references;
    }
    private void AddReferenceImageBindings(ArtimationVersion version, IReadOnlyList<ArtimationRecipeReferenceImage> references)
    {
        _db.ArtimationRecipeReferenceImageBindings.AddRange(references.Select(reference => new ArtimationRecipeReferenceImageBinding
        {
            RecipeVersionId = version.Id, ImageVersionId = reference.ImageVersionId,
            NodeId = reference.NodeId, ImageFingerprint = reference.Fingerprint
        }));
    }
    private static ArtimationPolicyException ReferenceImageUnavailable() =>
        new("artimation.recipe.reference_image.unavailable", "Reference image must be a verified immutable version owned by this Recipe and node.");
}