using Arty.Application.OperatingCalendar;

namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed class ComplianceCalendarItem
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid? AssessmentId { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string KindKey { get; set; } =
        CalendarItemKinds.Custom;

    public string Status { get; set; } =
        CalendarItemStatuses.Scheduled;

    public string PriorityKey { get; set; } =
        CalendarPriorityKeys.Normal;

    public string SourceType { get; set; } =
        CalendarSourceTypes.None;

    public Guid? SourceId { get; set; }

    public Guid? SourceVersionId { get; set; }

    public string? SourceStableKey { get; set; }

    public DateTime? StartAtUtc { get; set; }

    public DateTime? DueAtUtc { get; set; }

    public bool IsAllDay { get; set; }

    public string TimeZoneId { get; set; } =
        "UTC";

    /*
     * RFC 5545 RRULE body, e.g.
     * FREQ=MONTHLY;INTERVAL=1.
     * Occurrence materialization is intentionally
     * separate from the durable series definition.
     */
    public string? RecurrenceRule { get; set; }

    public DateTime? RecurrenceAnchorUtc { get; set; }

    public Guid? OwnerUserId { get; set; }

    public string? OwnerRoleKey { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid? CompletedByUserId { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public Guid? CancelledByUserId { get; set; }

    public bool IsArchived { get; set; }

    public Guid? ArchivedByUserId { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceCalendarReminder
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid CalendarItemId { get; set; }

    /*
     * Positive number of minutes before the due/start
     * instant. Delivery is handled by a later worker.
     */
    public int OffsetMinutes { get; set; }

    public string ChannelKey { get; set; } =
        CalendarReminderChannels.InApp;

    public Guid? RecipientUserId { get; set; }

    public bool IsEnabled { get; set; } =
        true;

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class ComplianceCalendarHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid CalendarItemId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string SnapshotJson { get; set; } =
        "{}";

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