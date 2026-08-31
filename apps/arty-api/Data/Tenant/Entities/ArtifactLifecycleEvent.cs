namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactLifecycleEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid? AssessmentId { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid? ArtifactVersionId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public string? PreviousState { get; set; }

    public string? NewState { get; set; }

    public string? Reason { get; set; }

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