using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class AssessmentExecutionTenantService
{
    private sealed record AssessmentNodeEvidenceProjection(
        int RequirementCount,
        int CollectedEvidenceCount);

    private sealed record AssessmentNodeRequirementBinding(
        Guid AssessmentFrameworkNodeId,
        Guid AssessmentArtifactRequirementId);

    private sealed record AssessmentObjectiveArtifactLink(
        Guid AssessmentFrameworkNodeId,
        Guid ArtifactId,
        Guid? PinnedArtifactVersionId,
        Guid? CurrentFinalizedVersionId,
        Guid? CurrentVersionId);

    private static async Task<Dictionary<Guid, AssessmentNodeEvidenceProjection>>
        LoadObjectiveEvidenceProjectionAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            ICollection<AssessmentFrameworkNode> assessmentNodes,
            CancellationToken cancellationToken)
    {
        var requirements =
            await db.Set<AssessmentArtifactRequirement>()
                .AsNoTracking()
                .Where(requirement => requirement.AssessmentId == assessmentId)
                .Select(requirement => new
                {
                    requirement.Id,
                    requirement.ArtifactId,
                    requirement.ArtifactDefinitionVersionId
                })
                .ToArrayAsync(cancellationToken);

        if (requirements.Length == 0)
        {
            return new Dictionary<Guid, AssessmentNodeEvidenceProjection>();
        }

        var requirementIds = requirements.Select(requirement => requirement.Id).ToArray();
        var assessmentNodeIds = assessmentNodes.Select(node => node.Id).ToHashSet();
        var bindings =
            (await (
                from binding in db.Set<AssessmentArtifactRequirementControlBinding>().AsNoTracking()
                join requirement in db.Set<AssessmentArtifactRequirement>().AsNoTracking()
                    on binding.AssessmentArtifactRequirementId equals requirement.Id
                where binding.AssessmentId == assessmentId &&
                    requirement.AssessmentId == assessmentId &&
                    requirementIds.Contains(binding.AssessmentArtifactRequirementId) &&
                    binding.ArtifactDefinitionVersionId == requirement.ArtifactDefinitionVersionId
                select new AssessmentNodeRequirementBinding(
                    binding.AssessmentFrameworkNodeId,
                    binding.AssessmentArtifactRequirementId))
                .ToArrayAsync(cancellationToken))
            .Where(binding => assessmentNodeIds.Contains(binding.AssessmentFrameworkNodeId))
            .ToList();

        // Retain historical definition relationships until all older Assessment
        // requirements have been materialized into canonical Objective bindings.
        var legacyBindings =
            await db.Set<AssessmentArtifactRelationship>()
                .AsNoTracking()
                .Where(relationship =>
                    relationship.AssessmentId == assessmentId &&
                    relationship.LogicalNodeId.HasValue &&
                    requirementIds.Contains(relationship.AssessmentArtifactRequirementId))
                .Select(relationship => new
                {
                    LogicalNodeId = relationship.LogicalNodeId!.Value,
                    relationship.AssessmentArtifactRequirementId
                })
                .ToArrayAsync(cancellationToken);

        var nodeIdsByLogicalId =
            assessmentNodes
                .GroupBy(node => node.LogicalNodeId)
                .ToDictionary(group => group.Key, group => group.Select(node => node.Id).ToArray());

        foreach (var legacy in legacyBindings)
        {
            if (!nodeIdsByLogicalId.TryGetValue(legacy.LogicalNodeId, out var nodeIds))
            {
                continue;
            }

            foreach (var nodeId in nodeIds)
            {
                if (!bindings.Any(binding =>
                    binding.AssessmentFrameworkNodeId == nodeId &&
                    binding.AssessmentArtifactRequirementId == legacy.AssessmentArtifactRequirementId))
                {
                    bindings.Add(new AssessmentNodeRequirementBinding(
                        nodeId,
                        legacy.AssessmentArtifactRequirementId));
                }
            }
        }

        if (bindings.Count == 0)
        {
            return new Dictionary<Guid, AssessmentNodeEvidenceProjection>();
        }

        var artifactLinks =
            await (
                from objectiveAssociation in db.Set<AssessmentObjectiveArtifactAssociation>().AsNoTracking()
                join association in db.Set<AssessmentArtifactAssociation>().AsNoTracking()
                    on objectiveAssociation.AssessmentArtifactAssociationId equals association.Id
                join artifact in db.Artifacts.AsNoTracking()
                    on association.ArtifactId equals artifact.Id
                where objectiveAssociation.AssessmentId == assessmentId &&
                    association.AssessmentId == assessmentId &&
                    association.IsActive &&
                    association.ArtifactOwnerOrganizationId == organizationId &&
                    (!artifact.OwnerOrganizationId.HasValue || artifact.OwnerOrganizationId == organizationId) &&
                    !artifact.IsDeleted &&
                    !artifact.IsArchived
                select new AssessmentObjectiveArtifactLink(
                    objectiveAssociation.AssessmentFrameworkNodeId,
                    artifact.Id,
                    association.ArtifactVersionId,
                    artifact.CurrentFinalizedVersionId,
                    artifact.CurrentVersionId))
            .ToArrayAsync(cancellationToken);

        var effectiveVersionIds =
            artifactLinks
                .Select(link =>
                    link.PinnedArtifactVersionId ??
                    link.CurrentFinalizedVersionId ??
                    link.CurrentVersionId)
                .Where(versionId => versionId.HasValue)
                .Select(versionId => versionId!.Value)
                .Distinct()
                .ToArray();

        var releasedVersionIds = effectiveVersionIds.Length == 0
            ? new HashSet<Guid>()
            : (await db.ArtifactVersions
                .AsNoTracking()
                .Where(version =>
                    effectiveVersionIds.Contains(version.Id) &&
                    version.StorageState == ArtifactStorageStates.Released)
                .Select(version => version.Id)
                .ToArrayAsync(cancellationToken))
                .ToHashSet();

        var collectedArtifactsByNode =
            artifactLinks
                .Where(link =>
                {
                    var versionId =
                        link.PinnedArtifactVersionId ??
                        link.CurrentFinalizedVersionId ??
                        link.CurrentVersionId;

                    return versionId.HasValue && releasedVersionIds.Contains(versionId.Value);
                })
                .GroupBy(link => link.AssessmentFrameworkNodeId)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(link => link.ArtifactId).ToHashSet());

        var artifactIdByRequirementId =
            requirements.ToDictionary(requirement => requirement.Id, requirement => requirement.ArtifactId);

        return bindings
            .GroupBy(binding => binding.AssessmentFrameworkNodeId)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var nodeRequirementIds =
                        group.Select(binding => binding.AssessmentArtifactRequirementId)
                            .Distinct()
                            .ToArray();

                    collectedArtifactsByNode.TryGetValue(group.Key, out var collectedArtifactIds);
                    var collectedCount = collectedArtifactIds is null
                        ? 0
                        : nodeRequirementIds.Count(requirementId =>
                            artifactIdByRequirementId.TryGetValue(requirementId, out var artifactId) &&
                            artifactId.HasValue &&
                            collectedArtifactIds.Contains(artifactId.Value));

                    return new AssessmentNodeEvidenceProjection(
                        nodeRequirementIds.Length,
                        collectedCount);
                });
    }
}
