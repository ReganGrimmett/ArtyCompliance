namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed class CalendarSchedulingSettings
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId { get; set; }

    /*
     * Null is deliberate: no configured daily ceiling.
     * Arty must not invent organization capacity.
     */
    public int? MaximumAssessmentsPerDay
    {
        get;
        set;
    }

    public string TimeZoneId { get; set; } =
        "UTC";

    public bool BlockResourceConflicts { get; set; } =
        true;

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class CalendarSchedulingAuditEvent
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string EntityType { get; set; } =
        string.Empty;

    public Guid EntityId { get; set; }

    public Guid? AssessmentId { get; set; }

    public Guid? CalendarItemId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string? DetailJson { get; set; }

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}