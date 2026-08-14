using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record ArtifactRelationshipResolution(
    Guid OriginalTargetId,
    Guid? OriginalTargetVersionId,
    Guid ResolvedTargetId,
    Guid? ResolvedTargetVersionId,
    bool WasReplacementResolved);

public sealed class ArtifactRelationshipResolutionException
    : Exception
{
    public ArtifactRelationshipResolutionException(
        string message)
        : base(message)
    {
    }
}

public sealed class ArtifactRelationshipResolver
{
    private const int MaximumReplacementDepth =
        32;

    private readonly TenantDbContext _db;

    public ArtifactRelationshipResolver(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<ArtifactRelationshipResolution>
        ResolveAsync(
            string relationshipType,
            Guid targetId,
            string referenceMode,
            Guid? targetVersionId,
            DateTime effectiveAtUtc,
            CancellationToken cancellationToken = default)
    {
        if (!ArtifactDefinitionRelationshipTypes.All.Contains(
                relationshipType))
        {
            throw new ArtifactRelationshipResolutionException(
                "Artifact relationship type is not supported.");
        }

        if (!ArtifactReferenceModes.All.Contains(
                referenceMode))
        {
            throw new ArtifactRelationshipResolutionException(
                "Artifact relationship reference mode is invalid.");
        }

        if (targetId == Guid.Empty)
        {
            throw new ArtifactRelationshipResolutionException(
                "Artifact relationship target ID is required.");
        }

        if (referenceMode ==
            ArtifactReferenceModes.Pinned)
        {
            if (!targetVersionId.HasValue)
            {
                throw new ArtifactRelationshipResolutionException(
                    "Pinned Artifact relationships require an exact target version.");
            }

            return
                new ArtifactRelationshipResolution(
                    targetId,
                    targetVersionId,
                    targetId,
                    targetVersionId,
                    false);
        }

        if (targetVersionId.HasValue)
        {
            throw new ArtifactRelationshipResolutionException(
                "Live Artifact relationships cannot contain a pinned target version.");
        }

        var originalTargetId =
            targetId;

        var currentTargetId =
            targetId;

        var visited =
            new HashSet<Guid>();

        for (
            var depth = 0;
            depth < MaximumReplacementDepth;
            depth++)
        {
            if (!visited.Add(
                    currentTargetId))
            {
                throw new ArtifactRelationshipResolutionException(
                    "Artifact relationship replacement cycle detected.");
            }

            var replacement =
                await _db.ArtifactRelationshipReplacements
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.RelationshipType ==
                                relationshipType &&
                            x.ReplacedTargetId ==
                                currentTargetId &&
                            x.EffectiveFromUtc <=
                                effectiveAtUtc)
                    .OrderByDescending(
                        x => x.EffectiveFromUtc)
                    .ThenByDescending(
                        x => x.CreatedAtUtc)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (replacement is null)
            {
                return
                    new ArtifactRelationshipResolution(
                        originalTargetId,
                        null,
                        currentTargetId,
                        null,
                        currentTargetId !=
                            originalTargetId);
            }

            currentTargetId =
                replacement.ReplacementTargetId;
        }

        throw new ArtifactRelationshipResolutionException(
            "Artifact relationship replacement chain exceeds the maximum supported depth.");
    }
}