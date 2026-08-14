namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyConnectorCapability
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TechnologyDefinitionVersionId { get; set; }

    public string ConnectorKey { get; set; } =
        string.Empty;

    public string CapabilityKey { get; set; } =
        string.Empty;

    public string CapabilityType { get; set; } =
        string.Empty;

    public string Direction { get; set; } =
        "Read";

    public string? MinimumEdition { get; set; }

    public string MetadataJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}