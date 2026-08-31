using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Data.Tenant.Artifacts;

public static class ArtifactAssessmentScopeQuery
{
    public static IQueryable<Artifact> ForAssessment(
        this IQueryable<Artifact> query,
        TenantDbContext db,
        Guid assessmentId)
    {
        ArgumentNullException.ThrowIfNull(
            query);

        ArgumentNullException.ThrowIfNull(
            db);

        if (assessmentId == Guid.Empty)
        {
            return query.Where(
                _ => false);
        }

        return query.Where(
            artifact =>
                artifact.AssessmentId ==
                    assessmentId ||
                db.AssessmentArtifactAssociations
                    .Any(
                        association =>
                            association.AssessmentId ==
                                assessmentId &&
                            association.ArtifactId ==
                                artifact.Id &&
                            association.IsActive));
    }
}