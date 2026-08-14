namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyTaxonomyValue
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid? OwnerOrganizationId { get; set; }

    public string Scope { get; set; } =
        "Organization";

    public string Kind { get; set; } =
        string.Empty;

    public string Key { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public bool IsSystemBaseline { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? CreatedByUserId { get; set; }
}