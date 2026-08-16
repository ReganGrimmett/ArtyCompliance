using Arty.Api.Data.Tenant.Artifacts;
using Microsoft.EntityFrameworkCore;

using Arty.Application.Artifacts;
namespace Arty.Api.Data.Tenant.Evidence;

public static class ArtifactEvidenceStorageStateResolver
{
    public static async Task<string> ResolveAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        Guid assessmentId,
        Guid artifactId,
        Guid artifactVersionId,
        string persistedStorageState,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId ==
                Guid.Empty ||
            assessmentId ==
                Guid.Empty ||
            artifactId ==
                Guid.Empty ||
            artifactVersionId ==
                Guid.Empty ||
            string.IsNullOrWhiteSpace(
                persistedStorageState)
        )
        {
            throw new InvalidOperationException(
                "Effective evidence storage-state resolution requires exact persisted scope.");
        }

        /*
         * Purge states are monotonic after evidence
         * finalization. We deliberately do not order by Guid
         * or depend on a mutable ArtifactVersion property.
         *
         * Purged dominates PurgePending. This also supports
         * the logical purge of a reused target:
         *
         * Released -> Purged
         */
        var states =
            await db
                .ArtifactStorageStateTransitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.OrganizationId ==
                            targetOrganizationId &&
                        x.AssessmentId ==
                            assessmentId &&
                        x.ArtifactId ==
                            artifactId &&
                        x.ArtifactVersionId ==
                            artifactVersionId &&
                        (
                            x.ToState ==
                                ArtifactStorageStates
                                    .PurgePending ||
                            x.ToState ==
                                ArtifactStorageStates
                                    .Purged
                        ))
                .Select(
                    x => x.ToState)
                .Distinct()
                .ToListAsync(
                    cancellationToken);

        if (
            states.Contains(
                ArtifactStorageStates.Purged,
                StringComparer.Ordinal)
        )
        {
            return ArtifactStorageStates.Purged;
        }

        if (
            states.Contains(
                ArtifactStorageStates.PurgePending,
                StringComparer.Ordinal)
        )
        {
            return ArtifactStorageStates
                .PurgePending;
        }

        return persistedStorageState;
    }
}
