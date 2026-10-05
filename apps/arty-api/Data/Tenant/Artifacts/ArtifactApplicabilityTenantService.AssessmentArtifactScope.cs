using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;
public sealed record AssessmentArtifactScopeInput(Guid DefinitionId, IReadOnlyList<Guid> ValueIds);
public sealed record AssessmentArtifactScopeValue(Guid DefinitionId, Guid ValueId, string DefinitionName, string ValueName, bool Available);
public sealed record AssessmentArtifactScopeResult(Guid TargetOrganizationId, Guid AssessmentId, Guid ConcurrencyToken, IReadOnlyList<ArtifactApplicabilityDefinitionResult> Definitions, IReadOnlyList<AssessmentArtifactScopeValue> Selections);
public sealed record ReplaceAssessmentArtifactScopeCommand(Guid TargetOrganizationId, Guid AssessmentId, Guid ExpectedConcurrencyToken, IReadOnlyList<AssessmentArtifactScopeInput> Selections, DefinitionActorContext Actor);

public sealed partial class ArtifactApplicabilityTenantService
{
    public async Task<AssessmentArtifactScopeResult> ReadArtifactScopeAsync(Guid target, Guid assessmentId, CancellationToken ct = default)
    {
        EnsureTarget(target);
        var assessment = await _db.Assessments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assessmentId, ct)
            ?? throw Validation("assessment.scope.not_found", "Assessment was not found.");
        var catalog = await new ArtifactApplicabilityConfigurationTenantService(_db).ListAsync(target, false, false, ct);
        var rows = await _db.Set<AssessmentArtifactScopeSelection>().AsNoTracking().Where(x => x.AssessmentId == assessmentId && x.TargetOrganizationId == target).ToArrayAsync(ct);
        return new(target, assessmentId, assessment.ConcurrencyToken, catalog,
            rows.Select(x => new AssessmentArtifactScopeValue(x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId,
                x.DefinitionNameSnapshot, x.ValueNameSnapshot,
                catalog.Any(d => d.Id == x.ArtifactApplicabilityDefinitionId && d.Values.Any(v => v.Id == x.ArtifactApplicabilityValueId && v.IsActive && !v.IsArchived)))).ToArray());
    }

    public async Task<AssessmentApplicabilityMutationResult> ReplaceArtifactScopeAsync(ReplaceAssessmentArtifactScopeCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command); EnsureTarget(command.TargetOrganizationId); ValidateActor(command.Actor);
        var assessment = await GetMutableAssessmentAsync(command.AssessmentId, command.ExpectedConcurrencyToken, ct);
        var selections = command.Selections ?? Array.Empty<AssessmentArtifactScopeInput>();
        if (selections.Count > 25 || selections.Sum(x => x.ValueIds?.Count ?? 0) > 100)
            throw Validation("assessment.scope.limit", "Assessment scope supports up to 25 categories and 100 selected values.");
        EnsureUniqueIds(selections.Select(x => x.DefinitionId), "Scope categories must be unique and valid.");
        var catalog = await new ArtifactApplicabilityConfigurationTenantService(_db).ListAsync(command.TargetOrganizationId, false, false, ct);
        var desired = new List<AssessmentArtifactScopeSelection>();
        foreach (var selection in selections)
        {
            var definition = catalog.SingleOrDefault(x => x.Id == selection.DefinitionId)
                ?? throw Validation("assessment.scope.category_unavailable", "Scope category is unavailable in this Organization's Artifact Settings.");
            var ids = selection.ValueIds ?? Array.Empty<Guid>();
            EnsureUniqueIds(ids, "Scope values must be unique and valid.");
            // Assessment scope may encompass multiple environments even when an individual Artifact permits a single value.
            foreach (var id in ids)
            {
                var value = definition.Values.SingleOrDefault(x => x.Id == id && x.TargetOrganizationId == command.TargetOrganizationId && x.IsActive && !x.IsArchived)
                    ?? throw Validation("assessment.scope.value_unavailable", "Select only active values belonging to the selected Artifact Settings category and Organization.");
                desired.Add(new() { TargetOrganizationId = command.TargetOrganizationId, AssessmentId = assessment.Id,
                    ArtifactApplicabilityDefinitionId = definition.Id, ArtifactApplicabilityValueId = value.Id,
                    DefinitionNameSnapshot = definition.Name, ValueNameSnapshot = value.Name });
            }
        }
        var current = await _db.Set<AssessmentArtifactScopeSelection>().Where(x => x.AssessmentId == assessment.Id && x.TargetOrganizationId == command.TargetOrganizationId).ToArrayAsync(ct);
        if (current.Select(x => (x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId)).ToHashSet()
            .SetEquals(desired.Select(x => (x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId)))) return Result(assessment);
        _db.RemoveRange(current); _db.AddRange(desired);
        var now = DateTime.UtcNow; AdvanceAssessment(assessment, RequireActorUserId(command.Actor), now);
        AddAssessmentRevision(assessment, command.TargetOrganizationId, command.Actor, "ArtifactCatalogScopeReplaced", new {
            Before = current.Select(x => new { x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId, x.DefinitionNameSnapshot, x.ValueNameSnapshot }),
            After = desired.Select(x => new { x.ArtifactApplicabilityDefinitionId, x.ArtifactApplicabilityValueId, x.DefinitionNameSnapshot, x.ValueNameSnapshot }) }, now);
        await SaveAsync(ct); return Result(assessment);
    }
}