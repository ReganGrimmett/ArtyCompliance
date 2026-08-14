namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyDefinitionVersion
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TechnologyDefinitionId { get; set; }

    public int VersionNumber { get; set; }

    public string State { get; set; } =
        "Draft";

    public string Name { get; set; } =
        string.Empty;

    public string Vendor { get; set; } =
        string.Empty;

    public string Product { get; set; } =
        string.Empty;

    public string CategoryKey { get; set; } =
        string.Empty;

    public string TypeKey { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public Guid? CustomFieldSchemaId { get; set; }

    public Guid? CustomFieldSchemaVersionId { get; set; }

    public string CustomFieldsJson { get; set; } =
        "{}";

    public string Fingerprint { get; set; } =
        string.Empty;

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime? PublishedAtUtc { get; set; }

    public Guid? PublishedByUserId { get; set; }
}