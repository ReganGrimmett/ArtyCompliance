using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public static class ArtifactIngestionScopeQuery
{
    public static async Task<Artifact?> FindAsync(
        TenantDbContext db,
        Guid organizationId,
        Guid? assessmentId,
        Guid artifactId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            organizationId == Guid.Empty ||
            artifactId == Guid.Empty ||
            (
                assessmentId.HasValue &&
                assessmentId.Value == Guid.Empty
            ))
        {
            return null;
        }

        var artifact =
            await db.Artifacts
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            artifactId &&
                        !x.IsDeleted &&
                        !x.IsArchived,
                    cancellationToken);

        if (
            artifact is null ||
            !string.Equals(
                artifact.OwnershipKind,
                ArtifactOwnershipKinds.Organization,
                StringComparison.Ordinal)
        )
        {
            return null;
        }

        /*
         * Organization Library operations require explicit
         * canonical Organization ownership. Legacy ownerless
         * records never receive broad library access.
         */
        if (!assessmentId.HasValue)
        {
            return
                artifact.OwnerOrganizationId ==
                    organizationId
                    ? artifact
                    : null;
        }

        /*
         * During migration, an Assessment-scoped legacy row may
         * not yet have OwnerOrganizationId backfilled. A conflicting
         * owner is denied; an ownerless row still requires exact
         * legacy Assessment scope or a canonical association.
         */
        if (
            artifact.OwnerOrganizationId.HasValue &&
            artifact.OwnerOrganizationId.Value !=
                organizationId
        )
        {
            return null;
        }

        var requestedAssessmentId =
            assessmentId.Value;

        if (
            artifact.AssessmentId ==
                requestedAssessmentId
        )
        {
            return artifact;
        }

        var associated =
            await db.AssessmentArtifactAssociations
                .AnyAsync(
                    association =>
                        association.AssessmentId ==
                            requestedAssessmentId &&
                        association.ArtifactId ==
                            artifactId &&
                        association
                            .ArtifactOwnerOrganizationId ==
                            organizationId &&
                        association.IsActive,
                    cancellationToken);

        return
            associated
                ? artifact
                : null;
    }
}
