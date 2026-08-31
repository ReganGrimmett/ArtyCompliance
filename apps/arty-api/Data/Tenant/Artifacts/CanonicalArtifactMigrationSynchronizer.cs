using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record CanonicalArtifactMigrationResult(
    int ArtifactsUpdated,
    int VersionsUpdated,
    int FilesCreated,
    int AssociationsCreated,
    int ArtimationArtifactsClassified);

public static class CanonicalArtifactMigrationSynchronizer
{
    private const string OrganizationOwnership =
        "Organization";

    private const string LegacySourceType =
        "Legacy";

    private const string ManualCollectionMethod =
        "Manual";

    private const string ArtimationSourceType =
        "Artimation";

    private const string ArtimationCollectionMethod =
        "Artimation";

    public static async Task<CanonicalArtifactMigrationResult>
        SynchronizeAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (targetOrganizationId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "A valid target Organization is required for canonical Artifact migration.");
        }

        var artifacts =
            await db.Artifacts
                .Include(
                    x => x.Versions)
                .ToListAsync(
                    cancellationToken);

        var existingFileVersionIds =
            (
                await db.ArtifactFiles
                    .AsNoTracking()
                    .Select(
                        x => x.ArtifactVersionId)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken)
            )
            .ToHashSet();

        var existingAssociationKeys =
            (
                await db.AssessmentArtifactAssociations
                    .AsNoTracking()
                    .Where(
                        x => x.IsActive)
                    .Select(
                        x =>
                            new
                            {
                                x.AssessmentId,
                                x.ArtifactId,
                                x.ArtifactOwnerOrganizationId
                            })
                    .ToArrayAsync(
                        cancellationToken)
            )
            .Select(
                x =>
                    (
                        x.AssessmentId,
                        x.ArtifactId,
                        x.ArtifactOwnerOrganizationId
                    ))
            .ToHashSet();

        var artimationArtifactIds =
            (
                await db
                    .Set<ArtimationEvidenceOutput>()
                    .AsNoTracking()
                    .Select(
                        x => x.ArtifactId)
                    .Distinct()
                    .ToArrayAsync(
                        cancellationToken)
            )
            .ToHashSet();

        var artifactsUpdated =
            0;

        var versionsUpdated =
            0;

        var filesCreated =
            0;

        var associationsCreated =
            0;

        var artimationArtifactsClassified =
            0;

        foreach (var artifact in artifacts)
        {
            var artifactChanged =
                false;

            if (
                string.IsNullOrWhiteSpace(
                    artifact.OwnershipKind))
            {
                artifact.OwnershipKind =
                    OrganizationOwnership;

                artifactChanged =
                    true;
            }

            if (
                string.Equals(
                    artifact.OwnershipKind,
                    OrganizationOwnership,
                    StringComparison.Ordinal)
            )
            {
                if (
                    !artifact.OwnerOrganizationId
                        .HasValue
                )
                {
                    artifact.OwnerOrganizationId =
                        targetOrganizationId;

                    artifactChanged =
                        true;
                }
                else if (
                    artifact.OwnerOrganizationId.Value !=
                        targetOrganizationId
                )
                {
                    throw new InvalidOperationException(
                        $"Organization-owned Artifact '{artifact.Id}' is attributed to Organization '{artifact.OwnerOrganizationId}' inside tenant '{targetOrganizationId}'.");
                }
            }
            else if (
                !artifact.OwnerOrganizationId
                    .HasValue
            )
            {
                throw new InvalidOperationException(
                    $"Artifact '{artifact.Id}' has ownership kind '{artifact.OwnershipKind}' without an owning Organization.");
            }

            if (artifact.AuthorityEpoch <= 0)
            {
                artifact.AuthorityEpoch =
                    1;

                artifactChanged =
                    true;
            }

            if (
                artimationArtifactIds.Contains(
                    artifact.Id) &&
                string.Equals(
                    artifact.SourceType,
                    LegacySourceType,
                    StringComparison.Ordinal) &&
                string.Equals(
                    artifact.CollectionMethod,
                    ManualCollectionMethod,
                    StringComparison.Ordinal)
            )
            {
                artifact.SourceType =
                    ArtimationSourceType;

                artifact.CollectionMethod =
                    ArtimationCollectionMethod;

                artifact.SourceSystem ??=
                    "Artimation";

                artifactChanged =
                    true;

                artimationArtifactsClassified++;
            }

            foreach (var version in artifact.Versions)
            {
                if (version.AuthorityEpoch <= 0)
                {
                    version.AuthorityEpoch =
                        1;

                    versionsUpdated++;
                }

                if (
                    existingFileVersionIds.Contains(
                        version.Id) ||
                    string.IsNullOrWhiteSpace(
                        version.StorageObjectKey)
                )
                {
                    continue;
                }

                db.ArtifactFiles.Add(
                    new ArtifactFile
                    {
                        ArtifactVersionId =
                            version.Id,

                        Ordinal =
                            1,

                        FileName =
                            version.FileName,

                        StorageObjectKey =
                            version.StorageObjectKey,

                        ObjectVersion =
                            version.ObjectVersion,

                        ContentType =
                            string.IsNullOrWhiteSpace(
                                version.ContentType)
                                ? "application/octet-stream"
                                : version.ContentType,

                        FileSizeBytes =
                            version.FileSizeBytes,

                        Sha256Hash =
                            version.Sha256Hash,

                        StorageState =
                            version.StorageState,

                        CreatedAtUtc =
                            version.CreatedAtUtc
                    });

                existingFileVersionIds.Add(
                    version.Id);

                filesCreated++;
            }

            if (
                artifact.AssessmentId.HasValue &&
                artifact.OwnerOrganizationId.HasValue
            )
            {
                var key =
                    (
                        artifact.AssessmentId.Value,
                        artifact.Id,
                        artifact.OwnerOrganizationId.Value
                    );

                if (
                    !existingAssociationKeys.Contains(
                        key)
                )
                {
                    db.AssessmentArtifactAssociations.Add(
                        new AssessmentArtifactAssociation
                        {
                            AssessmentId =
                                artifact.AssessmentId.Value,

                            ArtifactId =
                                artifact.Id,

                            ArtifactVersionId =
                                artifact.CurrentFinalizedVersionId ??
                                artifact.CurrentVersionId,

                            ArtifactOwnerOrganizationId =
                                artifact.OwnerOrganizationId.Value,

                            ArtifactSourceDataInstanceId =
                                artifact.SourceDataInstanceId,

                            OwnershipKindSnapshot =
                                artifact.OwnershipKind,

                            ArtifactNameSnapshot =
                                artifact.Name,

                            RelationshipType =
                                "AssessmentEvidence",

                            IsActive =
                                true,

                            LinkReason =
                                "Canonical migration of legacy Assessment Artifact.",

                            /*
                             * Historical Artifact rows did not
                             * persist a canonical user GUID on
                             * the Artifact itself. Preserve any
                             * parseable version creator; otherwise
                             * Guid.Empty explicitly denotes the
                             * system migration actor.
                             */
                            LinkedByUserId =
                                ResolveLegacyUserId(
                                    artifact),

                            ActorOrganizationId =
                                targetOrganizationId,

                            AccessPath =
                                null,

                            LinkedAtUtc =
                                artifact.CreatedAtUtc,

                            ConcurrencyToken =
                                Guid.NewGuid()
                        });

                    existingAssociationKeys.Add(
                        key);

                    associationsCreated++;
                }
            }

            if (artifactChanged)
            {
                artifact.ConcurrencyToken =
                    Guid.NewGuid();

                artifact.UpdatedAtUtc ??=
                    DateTime.UtcNow;

                artifactsUpdated++;
            }
        }

        if (
            artifactsUpdated > 0 ||
            versionsUpdated > 0 ||
            filesCreated > 0 ||
            associationsCreated > 0
        )
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }

        return new CanonicalArtifactMigrationResult(
            artifactsUpdated,
            versionsUpdated,
            filesCreated,
            associationsCreated,
            artimationArtifactsClassified);
    }

    private static Guid ResolveLegacyUserId(
        Artifact artifact)
    {
        foreach (
            var version
            in artifact.Versions
                .OrderBy(
                    x => x.VersionNumber)
                .ThenBy(
                    x => x.CreatedAtUtc)
        )
        {
            if (
                Guid.TryParse(
                    version.CreatedBy,
                    out var userId) &&
                userId != Guid.Empty
            )
            {
                return userId;
            }
        }

        return Guid.Empty;
    }
}