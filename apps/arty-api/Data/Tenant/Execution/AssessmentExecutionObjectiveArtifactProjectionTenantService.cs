using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class AssessmentExecutionTenantService
{
    private sealed record ObjectiveArtifactRequirementRow(
        Guid RelationshipId,
        Guid RequirementId,
        Guid? ArtifactId,
        string RequirementName,
        string ArtifactType,
        string RelationshipType,
        string ReferenceMode,
        string RequirementStatus,
        string? Source,
        DateTime? SatisfiedAtUtc,
        DateTime? RequirementUpdatedAtUtc,
        DateTime MaterializedAtUtc);

    private sealed record ObjectiveArtifactAssociationRow(
        Guid ArtifactId,
        Guid? ArtifactVersionId,
        DateTime LinkedAtUtc,
        Guid AssociationId);

    private sealed record ObjectiveArtifactRow(
        Guid Id,
        string Name,
        string Status,
        Guid? CurrentVersionId,
        Guid? CurrentFinalizedVersionId,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc);

    private sealed record ObjectiveArtifactVersionRow(
        Guid Id,
        int VersionNumber,
        string? CreatedBy,
        DateTime CreatedAtUtc,
        string LifecycleState,
        string StorageState);

    private static async Task<IReadOnlyList<AssessmentObjectiveArtifactProjectionResult>>
        LoadObjectiveArtifactProjectionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            Guid logicalNodeId,
            CancellationToken cancellationToken)
    {
        var canonicalRows =
            await (
                from binding in db.Set<AssessmentArtifactRequirementControlBinding>().AsNoTracking()
                join requirement in db.Set<AssessmentArtifactRequirement>().AsNoTracking()
                    on binding.AssessmentArtifactRequirementId equals requirement.Id
                where binding.AssessmentId == assessmentId &&
                    binding.AssessmentFrameworkNodeId == assessmentNodeId &&
                    requirement.AssessmentId == assessmentId &&
                    binding.ArtifactDefinitionVersionId == requirement.ArtifactDefinitionVersionId
                select new ObjectiveArtifactRequirementRow(
                    binding.Id,
                    requirement.Id,
                    requirement.ArtifactId,
                    requirement.Name,
                    requirement.ArtifactType,
                    "AssessmentEvidence",
                    "CanonicalObjectiveBinding",
                    requirement.Status,
                    requirement.CollectionMethod,
                    requirement.SatisfiedAtUtc,
                    requirement.UpdatedAtUtc,
                    requirement.MaterializedAtUtc))
            .ToArrayAsync(cancellationToken);

        var legacyRows =
            await (
                from relationship in db.Set<AssessmentArtifactRelationship>().AsNoTracking()
                join requirement in db.Set<AssessmentArtifactRequirement>().AsNoTracking()
                    on relationship.AssessmentArtifactRequirementId equals requirement.Id
                where relationship.AssessmentId == assessmentId &&
                    relationship.LogicalNodeId == logicalNodeId &&
                    requirement.AssessmentId == assessmentId
                select new ObjectiveArtifactRequirementRow(
                    relationship.Id,
                    requirement.Id,
                    requirement.ArtifactId,
                    requirement.Name,
                    requirement.ArtifactType,
                    relationship.RelationshipType,
                    relationship.ReferenceMode,
                    requirement.Status,
                    requirement.CollectionMethod,
                    requirement.SatisfiedAtUtc,
                    requirement.UpdatedAtUtc,
                    requirement.MaterializedAtUtc))
            .ToArrayAsync(cancellationToken);

        var requirementRows =
            canonicalRows
                .Concat(legacyRows)
                .GroupBy(row => row.RequirementId)
                .Select(group => group.First())
                .OrderBy(row => row.RequirementName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.RequirementId)
                .ToArray();

        if (requirementRows.Length == 0)
        {
            return Array.Empty<AssessmentObjectiveArtifactProjectionResult>();
        }

        var artifactIds =
            requirementRows
                .Where(row => row.ArtifactId.HasValue)
                .Select(row => row.ArtifactId!.Value)
                .Distinct()
                .ToArray();

        var associationRows = artifactIds.Length == 0
            ? Array.Empty<ObjectiveArtifactAssociationRow>()
            : await (
                from objectiveAssociation in db.Set<AssessmentObjectiveArtifactAssociation>().AsNoTracking()
                join association in db.Set<AssessmentArtifactAssociation>().AsNoTracking()
                    on objectiveAssociation.AssessmentArtifactAssociationId equals association.Id
                where objectiveAssociation.AssessmentId == assessmentId &&
                    objectiveAssociation.AssessmentFrameworkNodeId == assessmentNodeId &&
                    association.AssessmentId == assessmentId &&
                    association.IsActive &&
                    association.ArtifactOwnerOrganizationId == organizationId &&
                    artifactIds.Contains(association.ArtifactId)
                select new ObjectiveArtifactAssociationRow(
                    association.ArtifactId,
                    association.ArtifactVersionId,
                    association.LinkedAtUtc,
                    association.Id))
            .ToArrayAsync(cancellationToken);

        var associationByArtifactId =
            associationRows
                .GroupBy(row => row.ArtifactId)
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .OrderByDescending(row => row.LinkedAtUtc)
                        .ThenByDescending(row => row.AssociationId)
                        .First());

        var associatedArtifactIds = associationByArtifactId.Keys.ToArray();
        var artifacts = associatedArtifactIds.Length == 0
            ? Array.Empty<ObjectiveArtifactRow>()
            : await db.Artifacts
                .AsNoTracking()
                .Where(artifact =>
                    associatedArtifactIds.Contains(artifact.Id) &&
                    (!artifact.OwnerOrganizationId.HasValue || artifact.OwnerOrganizationId == organizationId) &&
                    !artifact.IsDeleted &&
                    !artifact.IsArchived)
                .Select(artifact => new ObjectiveArtifactRow(
                    artifact.Id,
                    artifact.Name,
                    artifact.Status,
                    artifact.CurrentVersionId,
                    artifact.CurrentFinalizedVersionId,
                    artifact.CreatedAtUtc,
                    artifact.UpdatedAtUtc))
                .ToArrayAsync(cancellationToken);

        var artifactById = artifacts.ToDictionary(artifact => artifact.Id);
        var effectiveVersionIds =
            artifacts
                .Select(artifact =>
                {
                    var association = associationByArtifactId[artifact.Id];
                    return association.ArtifactVersionId ??
                        artifact.CurrentFinalizedVersionId ??
                        artifact.CurrentVersionId;
                })
                .Where(versionId => versionId.HasValue)
                .Select(versionId => versionId!.Value)
                .Distinct()
                .ToArray();

        var versions = effectiveVersionIds.Length == 0
            ? Array.Empty<ObjectiveArtifactVersionRow>()
            : await db.ArtifactVersions
                .AsNoTracking()
                .Where(version => effectiveVersionIds.Contains(version.Id))
                .Select(version => new ObjectiveArtifactVersionRow(
                    version.Id,
                    version.VersionNumber,
                    version.CreatedBy,
                    version.CreatedAtUtc,
                    version.LifecycleState,
                    version.StorageState))
                .ToArrayAsync(cancellationToken);

        var versionById = versions.ToDictionary(version => version.Id);

        return requirementRows
            .Select(row =>
            {
                ObjectiveArtifactRow? artifact = null;
                ObjectiveArtifactVersionRow? version = null;

                if (row.ArtifactId.HasValue && artifactById.TryGetValue(row.ArtifactId.Value, out var foundArtifact))
                {
                    artifact = foundArtifact;
                    var association = associationByArtifactId[foundArtifact.Id];
                    var versionId = association.ArtifactVersionId ??
                        foundArtifact.CurrentFinalizedVersionId ??
                        foundArtifact.CurrentVersionId;

                    if (versionId.HasValue)
                    {
                        versionById.TryGetValue(versionId.Value, out version);
                    }
                }

                var isCollected =
                    artifact is not null &&
                    version is not null &&
                    string.Equals(
                        version.StorageState,
                        ArtifactStorageStates.Released,
                        StringComparison.Ordinal);

                return new AssessmentObjectiveArtifactProjectionResult(
                    row.RelationshipId,
                    row.RequirementId,
                    row.ArtifactId,
                    artifact?.Name ?? row.RequirementName,
                    row.ArtifactType,
                    row.RelationshipType,
                    row.ReferenceMode,
                    isCollected,
                    version?.VersionNumber,
                    artifact?.Status ?? row.RequirementStatus,
                    row.Source,
                    version?.CreatedBy,
                    version?.CreatedAtUtc ?? row.SatisfiedAtUtc,
                    artifact?.UpdatedAtUtc ??
                        row.RequirementUpdatedAtUtc ??
                        artifact?.CreatedAtUtc ??
                        row.MaterializedAtUtc);
            })
            .ToArray();
    }
}
