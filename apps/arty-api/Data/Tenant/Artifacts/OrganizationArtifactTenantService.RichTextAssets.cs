using Arty.Application.Artifacts;
using Arty.Application.RichText;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class
    OrganizationArtifactTenantService
{
    private async Task
        ValidateOrganizationArtifactRichTextAssetsAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            NormalizedOrganizationArtifactRichText?
                richText,
            CancellationToken cancellationToken)
    {
        if (richText is null)
        {
            return;
        }

        var assetIds =
            new HashSet<Guid>();

        AddAssetIds(
            richText.Description,
            assetIds);

        AddAssetIds(
            richText.CollectionInstructions,
            assetIds);

        AddAssetIds(
            richText.ReviewerGuidance,
            assetIds);

        if (assetIds.Count == 0)
        {
            return;
        }

        var validAssetIds =
            await _db
                .OrganizationArtifactRichTextAssets
                .AsNoTracking()
                .Where(
                    asset =>
                        assetIds.Contains(
                            asset.Id) &&
                        asset.OrganizationId ==
                            targetOrganizationId &&
                        asset.ArtifactId ==
                            artifactId &&
                        asset.Status ==
                            OrganizationArtifactRichTextAssetStatuses
                                .Released &&
                        asset.SecurityState ==
                            OrganizationArtifactRichTextAssetSecurityStates
                                .Released &&
                        asset.ScanStatus ==
                            ArtifactMalwareScanStates
                                .Clean &&
                        asset.SignatureVerified &&
                        asset.SignatureVerifiedAtUtc !=
                            null)
                .Select(
                    asset => asset.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            validAssetIds.Length !=
                assetIds.Count)
        {
            throw new ArgumentException(
                "Artifact rich-text content references an image that is missing, belongs to another Artifact, or has not completed governed security release.");
        }
    }

    private static void AddAssetIds(
        GovernedRichTextValue? value,
        ISet<Guid> destination)
    {
        if (value is null)
        {
            return;
        }

        foreach (
            var assetId
            in GovernedRichTextRules
                .ExtractImageAssetIds(
                    value.SchemaVersion,
                    value.ContentJson))
        {
            destination.Add(
                assetId);
        }
    }
}
