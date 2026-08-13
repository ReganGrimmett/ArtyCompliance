namespace Arty.Api.Data.Tenant.Entities;

public class FrameworkAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FrameworkId { get; set; }

    public Guid? FrameworkVersionId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public Guid UserId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? DetailsJson { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}