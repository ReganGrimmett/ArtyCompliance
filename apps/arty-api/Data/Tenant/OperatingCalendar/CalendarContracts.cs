namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed record CreateCalendarItemRequest(
    Guid? AssessmentId,
    string Title,
    string? Description,
    string KindKey,
    string PriorityKey,
    string SourceType,
    Guid? SourceId,
    Guid? SourceVersionId,
    string? SourceStableKey,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc,
    bool IsAllDay,
    string TimeZoneId,
    string? RecurrenceRule,
    DateTime? RecurrenceAnchorUtc,
    Guid? OwnerUserId,
    string? OwnerRoleKey);

public sealed record UpdateCalendarItemRequest(
    Guid ExpectedConcurrencyToken,
    string Title,
    string? Description,
    string PriorityKey,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc,
    bool IsAllDay,
    string TimeZoneId,
    string? RecurrenceRule,
    DateTime? RecurrenceAnchorUtc,
    Guid? OwnerUserId,
    string? OwnerRoleKey);

public sealed record TransitionCalendarItemRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record ArchiveCalendarItemRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreateCalendarReminderRequest(
    Guid ExpectedItemConcurrencyToken,
    int OffsetMinutes,
    string ChannelKey,
    Guid? RecipientUserId);

public sealed record DeleteCalendarReminderRequest(
    Guid ExpectedItemConcurrencyToken);

public sealed record CalendarItemResult(
    Guid ItemId,
    Guid? AssessmentId,
    string Title,
    string KindKey,
    string Status,
    string PriorityKey,
    string SourceType,
    Guid? SourceId,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc,
    bool IsArchived,
    Guid ConcurrencyToken);