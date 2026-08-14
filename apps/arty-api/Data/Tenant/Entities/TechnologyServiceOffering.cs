namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyServiceOffering
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TechnologyDefinitionVersionId { get; set; }

    public string CloudEnvironment { get; set; } =
        string.Empty;

    public string ServiceModel { get; set; } =
        string.Empty;

    public string OfferingName { get; set; } =
        string.Empty;

    public string Availability { get; set; } =
        "Unknown";

    public string MetadataJson { get; set; } =
        "{}";

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}