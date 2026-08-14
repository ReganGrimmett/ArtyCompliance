namespace Arty.Api.Data.Tenant.Entities;

public class TechnologyRegistryAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid? TechnologyDefinitionId { get; set; }

    public Guid? TechnologyDefinitionVersionId { get; set; }

    public Guid? AssessmentTechnologyId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public Guid? UserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string MetadataJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}