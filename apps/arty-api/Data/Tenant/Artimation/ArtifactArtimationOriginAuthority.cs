using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;
internal static class ArtifactArtimationOriginAuthority
{
    internal static async Task<Guid?> RequireAsync(TenantDbContext db, Guid target, Guid definition,
        Guid? assessment, CancellationToken ct, bool fence = false)
    {
        var origin = await db.Set<ArtifactArtimationOrigin>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.ArtifactDefinitionId == definition, ct);
        if (origin is not null && fence && db.Database.IsRelational())
        {
            if (db.Database.CurrentTransaction is null) throw Invalid();
            // Hold the originating resource through the caller's atomic tenant admission commit.
            await db.Database.ExecuteSqlRawAsync("SELECT 1 FROM artifacts WHERE \"Id\" = {0} FOR SHARE", [origin.ArtifactId], ct);
        }
        if (origin is null) return null; // Historical shared Definition executions retain their Assessment contract.
        // A legacy Assessment anchor is not an authority grant for an organization-owned Artifact.
        // Organization-only collection has no Assessment propagation; explicit Assessment executions retain their scope fence.
        if (origin.TargetOrganizationId != target || !await db.Artifacts.AsNoTracking().AnyAsync(x => x.Id == origin.ArtifactId &&
            x.OwnerOrganizationId == target && x.OwnershipKind == "Organization" && !x.IsDeleted && !x.IsArchived &&
            x.CollectionMethod == "Automatic" && (assessment.HasValue
                ? !x.AssessmentId.HasValue || x.AssessmentId == assessment
                : !x.AssessmentId.HasValue || db.Assessments.Any(a => a.Id == x.AssessmentId)), ct)) throw Invalid();
        if (!await db.ArtifactDefinitions.AsNoTracking().AnyAsync(x => x.Id == definition && x.SourceType == "Customer" &&
            x.SourceOrganizationId == target && x.Key == "artifact." + origin.ArtifactId.ToString("N") + ".automation", ct)) throw Invalid();
        if (assessment.HasValue && await db.AssessmentArtifactRequirements.AsNoTracking().AnyAsync(x => x.AssessmentId == assessment &&
            x.ArtifactDefinitionId == definition && x.ArtifactId.HasValue && x.ArtifactId != origin.ArtifactId, ct)) throw Invalid();
        return origin.ArtifactId;
    }
    private static ArtimationPolicyException Invalid() => new("artimation.artifact_origin.invalid",
        "The immutable originating Artifact is unavailable or no longer authorized for collection.");
}
