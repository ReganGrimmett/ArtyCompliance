namespace Arty.Api.Data.Tenant.Entities;

// Immutable provenance for a dedicated canonical Definition. Existing bindings already pin
// this Definition identity, including scheduled, bulk and continuation executions.
public sealed class ArtifactArtimationOrigin
{
    public Guid ArtifactDefinitionId { get; set; }
    public Guid ArtifactId { get; set; }
    public Guid TargetOrganizationId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public Guid CreatedByUserId { get; set; }
    public Guid ActorOrganizationId { get; set; }
}