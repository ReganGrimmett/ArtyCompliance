using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Frameworks.Reconciliation;
using Arty.Application.Artifacts;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    // Current organizational mappings resolve through validated semantic bridges.
    // Published definitions, Assessment snapshots and evidence pins are never rewritten.
    internal async Task<IReadOnlyDictionary<Guid, Guid[]>> ResolveAssessmentArtifactMappingsAsync(
        Guid target, Guid assessmentId, Guid? artifactId = null, CancellationToken ct = default)
    {
        var assessment = await _db.Assessments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assessmentId, ct)
            ?? throw NotFound("artifact.association.assessment_not_found", "Assessment was not found.");
        if (!assessment.FrameworkId.HasValue || !assessment.FrameworkVersionId.HasValue)
            return new Dictionary<Guid, Guid[]>();
        var versions = await FrameworkVersionSemanticResolver.ResolveMappingSourceVersionIdsAsync(_db,
            assessment.FrameworkId.Value, assessment.FrameworkVersionId.Value, ct);
        var mappings = _db.OrganizationArtifactObjectiveMappings.AsNoTracking().Where(x =>
            x.TargetOrganizationId == target && x.FrameworkId == assessment.FrameworkId &&
            versions.Contains(x.FrameworkVersionId) && (!artifactId.HasValue || x.ArtifactId == artifactId));
        var nodes = _db.AssessmentFrameworkNodes.AsNoTracking().Where(x => x.AssessmentId == assessmentId &&
            x.FrameworkVersionId == assessment.FrameworkVersionId && x.IsAssessable &&
            (x.CanonicalType == FrameworkNodeTypes.Objective || x.CanonicalType == FrameworkNodeTypes.SubObjective));
        var rows = await (from mapping in mappings
            join artifact in _db.Artifacts.AsNoTracking() on mapping.ArtifactId equals artifact.Id
            join node in nodes on mapping.LogicalNodeId equals node.LogicalNodeId
            where artifact.OwnerOrganizationId == target && artifact.OwnershipKind == OrganizationOwnershipKind &&
                !artifact.IsDeleted && !artifact.IsArchived
            select new { Artifact = artifact.Id, Node = node.Id, node.LogicalNodeId, artifact.ArtifactDefinitionVersionId })
            .Distinct().ToArrayAsync(ct);
        // Ambiguous logical resolution must not silently associate to multiple objectives.
        var ambiguous = rows.GroupBy(x => new { x.Artifact, x.LogicalNodeId })
            .Where(x => x.Select(y => y.Node).Distinct().Count() != 1).Select(x => x.Key.Artifact).ToHashSet();
        var pins = rows.Where(x => x.ArtifactDefinitionVersionId.HasValue).Select(x => x.ArtifactDefinitionVersionId!.Value).Distinct().ToArray();
        var rules = await _db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking()
            .Where(x => pins.Contains(x.ArtifactDefinitionVersionId)).ToDictionaryAsync(x => x.ArtifactDefinitionVersionId, ct);
        var technologies = await _db.Set<ArtifactDefinitionTechnologyApplicability>().AsNoTracking()
            .Where(x => pins.Contains(x.ArtifactDefinitionVersionId)).ToArrayAsync(ct);
        var agreements = await _db.Set<ArtifactDefinitionServiceAgreementApplicability>().AsNoTracking()
            .Where(x => pins.Contains(x.ArtifactDefinitionVersionId)).ToArrayAsync(ct);
        var scopeTechnologies = await _db.Set<AssessmentInScopeTechnology>().AsNoTracking()
            .Where(x => x.AssessmentId == assessmentId && x.IsInScope).Select(x => x.InScopeTechnologyDefinitionId).ToArrayAsync(ct);
        var scopeAgreements = await _db.Set<AssessmentServiceAgreement>().AsNoTracking()
            .Where(x => x.AssessmentId == assessmentId).Select(x => x.ServiceAgreementDefinitionId).ToArrayAsync(ct);
        var candidates = rows.Select(x => x.Artifact).Distinct().ToArray();
        var scopeMatches = await ResolveMatchingArtifactScopeAsync(target, assessmentId, candidates, ct);
        var result = new Dictionary<Guid, Guid[]>();
        foreach (var group in rows.GroupBy(x => x.Artifact))
        {
            if (ambiguous.Contains(group.Key)) continue;
            // OR within each category; AND across all configured Artifact categories.
            // An unconfigured Assessment never silently matches a restricted Artifact.
            if (!scopeMatches.Contains(group.Key)) continue;
            var pin = group.First().ArtifactDefinitionVersionId;
            if (pin.HasValue)
            {
                if (!rules.TryGetValue(pin.Value, out var rule)) continue;
                var evaluation = ArtifactApplicabilityRules.Evaluate(new(rule.TechnologyMode,
                    technologies.Where(x => x.ArtifactDefinitionVersionId == pin).Select(x => x.InScopeTechnologyDefinitionId).ToArray(),
                    scopeTechnologies, rule.ServiceAgreementMode,
                    agreements.Where(x => x.ArtifactDefinitionVersionId == pin).Select(x => x.ServiceAgreementDefinitionId).ToArray(), scopeAgreements));
                if (!evaluation.IsApplicable) continue;
            }
            result[group.Key] = group.Select(x => x.Node).Distinct().OrderBy(x => x).ToArray();
        }
        return result;
    }

    private async Task<HashSet<Guid>> ResolveMatchingArtifactScopeAsync(Guid target, Guid assessmentId, Guid[] candidates, CancellationToken ct)
    {
        var artifactScope = await _db.OrganizationArtifactApplicabilitySelections.AsNoTracking()
            .Where(x => candidates.Contains(x.ArtifactId) && x.TargetOrganizationId == target).ToArrayAsync(ct);
        var assessmentScope = await _db.Set<AssessmentArtifactScopeSelection>().AsNoTracking()
            .Where(x => x.AssessmentId == assessmentId && x.TargetOrganizationId == target).ToArrayAsync(ct);
        var activeCatalog = await new ArtifactApplicabilityConfigurationTenantService(_db).ListAsync(target, false, false, ct);
        var available = activeCatalog.SelectMany(d => d.Values.Where(v => v.IsActive && !v.IsArchived)
            .Select(v => (d.Id, v.Id))).ToHashSet();
        var selected = assessmentScope.Where(x => available.Contains((x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId)))
            .Select(x => (x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId)).ToHashSet();
        return candidates.Where(id => !artifactScope.Where(x => x.ArtifactId == id)
            .GroupBy(x => x.ArtifactApplicabilityDefinitionId)
            .Any(category => !category.Any(x => selected.Contains((x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId)))))
            .ToHashSet();
    }

    private async Task<Guid[]> ResolveAssessmentLinkNodesAsync(Guid target, Guid assessment, Guid artifact,
        Guid[] requestedNodes, CancellationToken ct)
    {
        if (!await _db.OrganizationArtifactObjectiveMappings.AsNoTracking()
                .AnyAsync(x => x.ArtifactId == artifact, ct))
        {
            if (!(await ResolveMatchingArtifactScopeAsync(target, assessment, [artifact], ct)).Contains(artifact))
                throw Validation("artifact.association.applicability_mismatch", "Artifact applicability does not match the Assessment scope.");
            return requestedNodes;
        }
        var applicable = await ResolveAssessmentArtifactMappingsAsync(target, assessment, artifact, ct);
        if (!applicable.TryGetValue(artifact, out var nodes) || nodes.Length == 0)
            throw Validation("artifact.association.applicability_mismatch",
                "This Artifact's framework mappings or applicability do not match the Assessment scope.");
        if (requestedNodes.Length != 0 && requestedNodes.Any(x => !nodes.Contains(x)))
            throw Validation("artifact.association.mapping_mismatch",
                "Select only Objectives supported by this Artifact's current mappings and Assessment scope.");
        return requestedNodes.Length == 0 ? nodes : requestedNodes;
    }
}