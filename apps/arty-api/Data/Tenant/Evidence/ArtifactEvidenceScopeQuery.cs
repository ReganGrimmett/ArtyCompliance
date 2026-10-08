using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Evidence;

internal static class ArtifactEvidenceScopeQuery
{
    internal static IQueryable<ArtifactVersion> InExactEvidenceScope(
        this IQueryable<ArtifactVersion> versions,
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid assessmentId,
        Guid artifactId,
        Guid artifactVersionId)
    {
        return versions.Where(version =>
            version.Id == artifactVersionId &&
            version.ArtifactId == artifactId &&
            (!version.Artifact.OwnerOrganizationId.HasValue ||
                version.Artifact.OwnerOrganizationId == targetOrganizationId) &&
            (
                version.Artifact.AssessmentId == assessmentId ||
                db.ArtifactMalwareScans.Any(scan =>
                    scan.OrganizationId == targetOrganizationId &&
                    scan.AssessmentId == assessmentId &&
                    scan.ArtifactId == artifactId &&
                    scan.ArtifactVersionId == artifactVersionId) ||
                db.AssessmentArtifactAssociations.Any(association =>
                    association.AssessmentId == assessmentId &&
                    association.ArtifactId == artifactId &&
                    association.ArtifactVersionId == artifactVersionId &&
                    association.ArtifactOwnerOrganizationId == targetOrganizationId &&
                    association.IsActive)));
    }
}
