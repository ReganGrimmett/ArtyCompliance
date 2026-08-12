namespace Arty.Api.Data.Tenant.Entities;

public class AssessmentRevision
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public int VersionNumber { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public string SnapshotJson { get; set; } =
        string.Empty;

    public string? Reason { get; set; }

    public Guid ChangedByUserId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;

    public Assessment Assessment { get; set; } =
        null!;
}