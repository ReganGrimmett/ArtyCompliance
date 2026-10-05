namespace Arty.Api.Data.Tenant.Entities;

// Current Assessment scope uses the same tenant-owned catalog as Organization Artifacts.
// Label snapshots preserve historical readability when the catalog changes.
public sealed class AssessmentArtifactScopeSelection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TargetOrganizationId { get; set; }
    public Guid AssessmentId { get; set; }
    public Guid ArtifactApplicabilityDefinitionId { get; set; }
    public Guid ArtifactApplicabilityValueId { get; set; }
    public string DefinitionNameSnapshot { get; set; } = string.Empty;
    public string ValueNameSnapshot { get; set; } = string.Empty;
}