namespace Arty.Api.Data.Entities;

public sealed class SecurityAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string EventType { get; set; } =
        string.Empty;

    public string Outcome { get; set; } =
        string.Empty;

    public string? UserId { get; set; }

    public Guid? TargetOrganizationId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string? AccessPath { get; set; }

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string? Permission { get; set; }

    public string? Reason { get; set; }

    public string? CorrelationId { get; set; }

    public string? RequestMethod { get; set; }

    public string? RequestPath { get; set; }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}
