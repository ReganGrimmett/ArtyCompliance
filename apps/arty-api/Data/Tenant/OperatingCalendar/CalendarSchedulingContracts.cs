namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed record CalendarSchedulingSettingsResult(
    Guid? SettingsId,
    Guid TargetOrganizationId,
    int? MaximumAssessmentsPerDay,
    string TimeZoneId,
    bool BlockResourceConflicts,
    Guid? ConcurrencyToken);

public sealed record UpdateCalendarSchedulingSettingsRequest(
    Guid? ExpectedConcurrencyToken,
    int? MaximumAssessmentsPerDay,
    string TimeZoneId,
    bool BlockResourceConflicts);

public sealed record PreviewAssessmentScheduleRequest(
    DateTime StartAtUtc,
    DateTime EndAtUtc);

public sealed record SetAssessmentScheduleRequest(
    Guid ExpectedAssessmentConcurrencyToken,
    Guid? ExpectedCalendarConcurrencyToken,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string TimeZoneId,
    bool IsAllDay,
    bool AllowConflictOverride,
    string? OverrideReason);

public sealed record CancelAssessmentScheduleRequest(
    Guid ExpectedAssessmentConcurrencyToken,
    Guid ExpectedCalendarConcurrencyToken,
    string Reason);

public sealed record CalendarResourceConflictResult(
    Guid UserId,
    Guid OtherAssessmentId,
    Guid OtherCalendarItemId,
    DateTime StartAtUtc,
    DateTime EndAtUtc);

public sealed record CalendarCapacityConflictResult(
    DateOnly LocalDate,
    int ExistingAssessmentCount,
    int MaximumAssessmentCount);

public sealed record AssessmentSchedulePreviewResult(
    Guid AssessmentId,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string CapacityTimeZoneId,
    IReadOnlyList<CalendarResourceConflictResult>
        ResourceConflicts,
    IReadOnlyList<CalendarCapacityConflictResult>
        CapacityConflicts,
    bool HasBlockingConflicts);

public sealed record AssessmentScheduleResult(
    Guid AssessmentId,
    Guid CalendarItemId,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string TimeZoneId,
    bool IsAllDay,
    string Status,
    IReadOnlyList<Guid> AssignedResourceUserIds,
    Guid AssessmentConcurrencyToken,
    Guid CalendarConcurrencyToken);