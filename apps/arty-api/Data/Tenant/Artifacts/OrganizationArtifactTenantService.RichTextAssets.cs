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

        await ValidateOrganizationArtifactRichTextImageReferencesAsync(
            targetOrganizationId,
            artifactId,
            richText,
            cancellationToken);

        await ValidateOrganizationArtifactRichTextAttachmentReferencesAsync(
            targetOrganizationId,
            artifactId,
            richText,
            cancellationToken);
    }

    private async Task
        ValidateOrganizationArtifactRichTextImageReferencesAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            NormalizedOrganizationArtifactRichText
                richText,
            CancellationToken cancellationToken)
    {
        var assetIds =
            new HashSet<Guid>();

        AddImageAssetIds(
            richText.Description,
            assetIds);

        AddImageAssetIds(
            richText.CollectionInstructions,
            assetIds);

        AddImageAssetIds(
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

    private async Task
        ValidateOrganizationArtifactRichTextAttachmentReferencesAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            NormalizedOrganizationArtifactRichText
                richText,
            CancellationToken cancellationToken)
    {
        var attachmentIds =
            new HashSet<Guid>();

        AddAttachmentIds(
            richText.Description,
            attachmentIds);

        AddAttachmentIds(
            richText.CollectionInstructions,
            attachmentIds);

        AddAttachmentIds(
            richText.ReviewerGuidance,
            attachmentIds);

        if (attachmentIds.Count == 0)
        {
            return;
        }

        var validAttachmentIds =
            await _db
                .OrganizationArtifactRichTextAttachments
                .AsNoTracking()
                .Where(
                    attachment =>
                        attachmentIds.Contains(
                            attachment.Id) &&
                        attachment.OrganizationId ==
                            targetOrganizationId &&
                        attachment.ArtifactId ==
                            artifactId &&
                        attachment.Status ==
                            OrganizationArtifactRichTextAttachmentStatuses
                                .Released &&
                        attachment.SecurityState ==
                            OrganizationArtifactRichTextAttachmentSecurityStates
                                .Released &&
                        attachment.ScanStatus ==
                            ArtifactMalwareScanStates
                                .Clean &&
                        attachment.SignatureVerified &&
                        attachment.SignatureVerifiedAtUtc !=
                            null &&
                        attachment.ReleasedAtUtc !=
                            null)
                .Select(
                    attachment => attachment.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            validAttachmentIds.Length !=
                attachmentIds.Count)
        {
            throw new ArgumentException(
                "Artifact rich-text content references an attachment that is missing, belongs to another Artifact, or has not completed governed security release.");
        }
    }

    private static void AddImageAssetIds(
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

    private static void AddAttachmentIds(
        GovernedRichTextValue? value,
        ISet<Guid> destination)
    {
        if (value is null)
        {
            return;
        }

        foreach (
            var attachmentId
            in GovernedRichTextRules
                .ExtractAttachmentIds(
                    value.SchemaVersion,
                    value.ContentJson))
        {
            destination.Add(
                attachmentId);
        }
    }
}
