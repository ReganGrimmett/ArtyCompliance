namespace Arty.Api.Data.Tenant.Entities;

public class ArtifactStorageStateTransition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid ArtifactId { get; set; }

    public Guid ArtifactVersionId { get; set; }

    public Guid? ArtifactMalwareScanId { get; set; }

    public string FromState { get; set; } =
        string.Empty;

    public string ToState { get; set; } =
        string.Empty;

    public string ReasonCode { get; set; } =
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