namespace Arty.Api.Data.Tenant.Entities;

public sealed class OrganizationArtifactApplicabilitySelection
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    /*
     * Explicit tenant-boundary marker.
     *
     * This must match the Organization Artifact owner and the
     * applicability definition/value target Organization.
     */
    public Guid TargetOrganizationId { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid ArtifactApplicabilityDefinitionId { get; set; }

    public Guid ArtifactApplicabilityValueId { get; set; }

    /*
     * Snapshots preserve historical readability if display labels
     * are later renamed or the configuration is archived.
     *
     * Stable keys themselves are immutable.
     */
    public string DefinitionStableKeySnapshot { get; set; } =
        string.Empty;

    public string DefinitionNameSnapshot { get; set; } =
        string.Empty;

    public string SelectionModeSnapshot { get; set; } =
        string.Empty;

    public string ValueStableKeySnapshot { get; set; } =
        string.Empty;

    public string ValueNameSnapshot { get; set; } =
        string.Empty;

    public Guid AddedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime AddedAtUtc { get; set; } =
        DateTime.UtcNow;
}
