using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class ArtifactApplicabilityTenantService
{
    public async Task<
        IReadOnlyDictionary<
            Guid,
            IReadOnlyList<
                ApplicableAssessmentControlSnapshot>>>
        GetApplicableAssessmentControlsAsync(
            Guid assessmentId,
            IReadOnlyCollection<Guid>
                artifactDefinitionVersionIds,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            artifactDefinitionVersionIds);

        var versionIds =
            artifactDefinitionVersionIds
                .Where(x => x != Guid.Empty)
                .Distinct()
                .ToArray();

        var result =
            versionIds.ToDictionary(
                x => x,
                _ =>
                    (IReadOnlyList<
                        ApplicableAssessmentControlSnapshot>)
                    Array.Empty<
                        ApplicableAssessmentControlSnapshot>());

        if (
            assessmentId == Guid.Empty ||
            versionIds.Length == 0)
        {
            return result;
        }

        var assessment =
            await _db.Assessments
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken);

        if (
            assessment is null ||
            !assessment.FrameworkId.HasValue ||
            !assessment.FrameworkVersionId.HasValue)
        {
            return result;
        }

        var frameworkId =
            assessment.FrameworkId.Value;

        var frameworkVersionId =
            assessment.FrameworkVersionId.Value;

        var mappings =
            await _db
                .Set<
                    ArtifactDefinitionFrameworkMapping>()
                .AsNoTracking()
                .Where(
                    x =>
                        versionIds.Contains(
                            x.ArtifactDefinitionVersionId) &&
                        x.FrameworkId ==
                            frameworkId &&
                        x.FrameworkVersionId ==
                            frameworkVersionId &&
                        x.MappingScope ==
                            ArtifactDefinitionMappingScopes.Node &&
                        x.LogicalNodeId.HasValue)
                .Select(
                    x => new
                    {
                        x.ArtifactDefinitionVersionId,
                        LogicalNodeId =
                            x.LogicalNodeId!.Value
                    })
                .ToListAsync(
                    cancellationToken);

        if (mappings.Count == 0)
        {
            return result;
        }

        var logicalNodeIds =
            mappings
                .Select(x => x.LogicalNodeId)
                .Distinct()
                .ToArray();

        var assessmentNodes =
            await _db.AssessmentFrameworkNodes
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        logicalNodeIds.Contains(
                            x.LogicalNodeId) &&
                        x.IsAssessable &&
                        (
                            x.CanonicalType ==
                                FrameworkNodeTypes.Control ||
                            x.CanonicalType ==
                                FrameworkNodeTypes.Requirement
                        ))
                .ToListAsync(
                    cancellationToken);

        var nodesByLogicalId =
            assessmentNodes
                .GroupBy(x => x.LogicalNodeId)
                .Where(x => x.Count() == 1)
                .ToDictionary(
                    x => x.Key,
                    x => x.Single());

        var rules =
            await _db
                .Set<
                    ArtifactDefinitionApplicabilityRule>()
                .AsNoTracking()
                .Where(
                    x =>
                        versionIds.Contains(
                            x.ArtifactDefinitionVersionId))
                .ToListAsync(
                    cancellationToken);

        var rulesByVersion =
            rules.ToDictionary(
                x =>
                    x.ArtifactDefinitionVersionId);

        var technologyRows =
            await _db
                .Set<
                    ArtifactDefinitionTechnologyApplicability>()
                .AsNoTracking()
                .Where(
                    x =>
                        versionIds.Contains(
                            x.ArtifactDefinitionVersionId))
                .Select(
                    x => new
                    {
                        x.ArtifactDefinitionVersionId,
                        x.InScopeTechnologyDefinitionId
                    })
                .ToListAsync(
                    cancellationToken);

        var technologiesByVersion =
            technologyRows
                .GroupBy(
                    x =>
                        x.ArtifactDefinitionVersionId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                        x.Select(
                                y =>
                                    y.InScopeTechnologyDefinitionId)
                            .Distinct()
                            .ToArray());

        var serviceAgreementRows =
            await _db
                .Set<
                    ArtifactDefinitionServiceAgreementApplicability>()
                .AsNoTracking()
                .Where(
                    x =>
                        versionIds.Contains(
                            x.ArtifactDefinitionVersionId))
                .Select(
                    x => new
                    {
                        x.ArtifactDefinitionVersionId,
                        x.ServiceAgreementDefinitionId
                    })
                .ToListAsync(
                    cancellationToken);

        var serviceAgreementsByVersion =
            serviceAgreementRows
                .GroupBy(
                    x =>
                        x.ArtifactDefinitionVersionId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                        x.Select(
                                y =>
                                    y.ServiceAgreementDefinitionId)
                            .Distinct()
                            .ToArray());

        var baselineTechnologyIds =
            await _db
                .Set<AssessmentInScopeTechnology>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.IsInScope)
                .Select(
                    x =>
                        x.InScopeTechnologyDefinitionId)
                .Distinct()
                .ToListAsync(
                    cancellationToken);

        var assessmentServiceAgreementIds =
            await _db
                .Set<AssessmentServiceAgreement>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .Select(
                    x =>
                        x.ServiceAgreementDefinitionId)
                .Distinct()
                .ToListAsync(
                    cancellationToken);

        var mappedAssessmentNodeIds =
            assessmentNodes
                .Select(x => x.Id)
                .Distinct()
                .ToArray();

        var overrideRules =
            mappedAssessmentNodeIds.Length == 0
                ? new List<
                    AssessmentRequirementTechnologyScopeRule>()
                : await _db
                    .Set<
                        AssessmentRequirementTechnologyScopeRule>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            mappedAssessmentNodeIds.Contains(
                                x.AssessmentFrameworkNodeId))
                    .ToListAsync(
                        cancellationToken);

        var overriddenNodeIds =
            overrideRules
                .Select(
                    x =>
                        x.AssessmentFrameworkNodeId)
                .ToHashSet();

        var overrideRows =
            overriddenNodeIds.Count == 0
                ? new List<
                    AssessmentRequirementTechnologyScope>()
                : await _db
                    .Set<
                        AssessmentRequirementTechnologyScope>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            x.AssessmentId ==
                                assessmentId &&
                            overriddenNodeIds.Contains(
                                x.AssessmentFrameworkNodeId) &&
                            x.IsInScope)
                    .ToListAsync(
                        cancellationToken);

        var overrideTechnologiesByNode =
            overrideRows
                .GroupBy(
                    x =>
                        x.AssessmentFrameworkNodeId)
                .ToDictionary(
                    x => x.Key,
                    x =>
                        x.Select(
                                y =>
                                    y.InScopeTechnologyDefinitionId)
                            .Distinct()
                            .ToArray());

        foreach (var versionId in versionIds)
        {
            if (!rulesByVersion.TryGetValue(
                    versionId,
                    out var rule))
            {
                /*
                 * Pre-Step-174 versions without an explicit
                 * applicability rule fail closed. The
                 * controlled migration/backfill is handled
                 * separately.
                 */
                continue;
            }

            var versionMappings =
                mappings
                    .Where(
                        x =>
                            x.ArtifactDefinitionVersionId ==
                                versionId)
                    .ToArray();

            if (versionMappings.Length == 0)
            {
                continue;
            }

            technologiesByVersion.TryGetValue(
                versionId,
                out var allowedTechnologyIds);

            serviceAgreementsByVersion.TryGetValue(
                versionId,
                out var allowedServiceAgreementIds);

            allowedTechnologyIds ??=
                Array.Empty<Guid>();

            allowedServiceAgreementIds ??=
                Array.Empty<Guid>();

            var applicable =
                new List<
                    ApplicableAssessmentControlSnapshot>();

            var invalidMapping =
                false;

            foreach (var mapping in versionMappings)
            {
                if (!nodesByLogicalId.TryGetValue(
                        mapping.LogicalNodeId,
                        out var node))
                {
                    /*
                     * A published mapping that cannot resolve
                     * to exactly one assessable assessment
                     * Control/Requirement is invalid for this
                     * assessment and fails the entire version
                     * closed.
                     */
                    invalidMapping =
                        true;

                    break;
                }

                var hasOverride =
                    overriddenNodeIds.Contains(
                        node.Id);

                IReadOnlyCollection<Guid>
                    requirementTechnologyIds =
                        Array.Empty<Guid>();

                if (
                    hasOverride &&
                    overrideTechnologiesByNode
                        .TryGetValue(
                            node.Id,
                            out var overrideIds))
                {
                    requirementTechnologyIds =
                        overrideIds;
                }

                var effectiveTechnologyIds =
                    ArtifactApplicabilityRules
                        .ResolveEffectiveTechnologyScope(
                            baselineTechnologyIds,
                            hasOverride,
                            requirementTechnologyIds);

                var evaluation =
                    ArtifactApplicabilityRules.Evaluate(
                        new ArtifactApplicabilityEvaluationInput(
                            rule.TechnologyMode,
                            allowedTechnologyIds,
                            effectiveTechnologyIds,
                            rule.ServiceAgreementMode,
                            allowedServiceAgreementIds,
                            assessmentServiceAgreementIds));

                if (!evaluation.IsApplicable)
                {
                    continue;
                }

                applicable.Add(
                    new ApplicableAssessmentControlSnapshot(
                        node.Id,
                        node.FrameworkVersionId,
                        node.LogicalNodeId,
                        node.NodeKey,
                        node.Code,
                        node.Title));
            }

            if (invalidMapping)
            {
                continue;
            }

            result[versionId] =
                applicable
                    .GroupBy(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .Select(x => x.First())
                    .OrderBy(x => x.NodeKey)
                    .ThenBy(x => x.Code)
                    .ToArray();
        }

        return result;
    }

    public async Task<
        IReadOnlyList<
            ApplicableAssessmentControlSnapshot>>
        GetApplicableAssessmentControlsAsync(
            Guid assessmentId,
            Guid artifactDefinitionVersionId,
            CancellationToken cancellationToken = default)
    {
        var result =
            await GetApplicableAssessmentControlsAsync(
                assessmentId,
                new[]
                {
                    artifactDefinitionVersionId
                },
                cancellationToken);

        return result.TryGetValue(
                artifactDefinitionVersionId,
                out var controls)
            ? controls
            : Array.Empty<
                ApplicableAssessmentControlSnapshot>();
    }
}