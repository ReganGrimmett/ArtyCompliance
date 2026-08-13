namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactDefinitionAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string EventType { get; set; } =
        string.Empty;

    public Guid? ArtifactDefinitionId { get; set; }

    public Guid? ArtifactDefinitionVersionId
    {
        get;
        set;
    }

    public Guid? AssessmentId { get; set; }

    public Guid? UserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    /*
     * Event-specific non-secret metadata.
     * Full evidence or custom field values are not
     * copied into this audit stream.
     */
    public string MetadataJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}