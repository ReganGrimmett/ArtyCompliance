namespace Arty.Api.Data.Tenant.RichText;

public sealed class GovernedRichTextEditLease
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ResourceType { get; set; } =
        string.Empty;

    public Guid ResourceId { get; set; }

    public Guid LeaseToken { get; set; } =
        Guid.NewGuid();

    public Guid HolderUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string ClientInstanceId { get; set; } =
        string.Empty;

    public DateTime AcquiredAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LastHeartbeatAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime LeaseExpiresAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? ReleasedAtUtc { get; set; }

    public string? ReleaseReason { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class GovernedRichTextEditLeaseAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    public Guid? AssessmentId { get; set; }

    public string ResourceType { get; set; } =
        string.Empty;

    public Guid ResourceId { get; set; }

    public string EventType { get; set; } =
        string.Empty;

    public Guid LeaseToken { get; set; }

    public Guid UserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public string ClientInstanceId { get; set; } =
        string.Empty;

    public string DetailsJson { get; set; } =
        "{}";

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;
}
