using Arty.Api.Data.Tenant.RichText;
using Arty.Application.RichText;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class
    OrganizationArtifactTenantService
{
    private async Task
        ValidateOrganizationArtifactRichTextCommentAnchorsAsync(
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

        await ValidateOrganizationArtifactRichTextCommentFieldAsync(
            targetOrganizationId,
            artifactId,
            "Description",
            richText.Description,
            cancellationToken);

        await ValidateOrganizationArtifactRichTextCommentFieldAsync(
            targetOrganizationId,
            artifactId,
            "CollectionInstructions",
            richText.CollectionInstructions,
            cancellationToken);

        await ValidateOrganizationArtifactRichTextCommentFieldAsync(
            targetOrganizationId,
            artifactId,
            "ReviewerGuidance",
            richText.ReviewerGuidance,
            cancellationToken);
    }

    private async Task
        ValidateOrganizationArtifactRichTextCommentFieldAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            string fieldKey,
            GovernedRichTextValue? value,
            CancellationToken cancellationToken)
    {
        if (value is null)
        {
            return;
        }

        var threadIds =
            GovernedRichTextRules
                .ExtractCommentThreadIds(
                    value.SchemaVersion,
                    value.ContentJson);

        try
        {
            await
                GovernedRichTextPersistedCommentAnchorValidator
                    .ValidateAsync(
                        _db,
                        targetOrganizationId,
                        "ArtifactNarrative",
                        artifactId,
                        assessmentId:
                            null,
                        fieldKey,
                        threadIds,
                        cancellationToken);
        }
        catch (GovernedRichTextPersistedCommentAnchorValidationException)
        {
            throw Validation(
                "artifact.rich_text.comment_anchor_invalid",
                $"Artifact {fieldKey} contains a comment reference that is unavailable in this Artifact scope.");
        }
    }
}
