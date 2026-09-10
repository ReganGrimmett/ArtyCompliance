using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private static void
        EnsureOrganizationArtifactPublicationMutable(
            Artifact artifact)
    {
        if (
            string.Equals(
                artifact.PublicationState,
                OrganizationArtifactPublicationStates
                    .PendingApproval,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artifact.publication.review_lock",
                "This Artifact has a published version pending approval. Complete the review before editing the working draft.");
        }
    }

    private static void
        MarkOrganizationArtifactPublicationDraft(
            Artifact artifact)
    {
        artifact.PublicationState =
            OrganizationArtifactPublicationStates.Draft;
    }
}
