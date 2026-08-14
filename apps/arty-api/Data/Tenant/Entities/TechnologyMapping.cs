namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyMapping
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TechnologyDefinitionVersionId { get; set; }

    public string MappingType { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    public Guid? TargetVersionId { get; set; }

    public Guid? LogicalNodeId { get; set; }

    public string ReferenceMode { get; set; } =
        "Live";

    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? CreatedByUserId { get; set; }
}