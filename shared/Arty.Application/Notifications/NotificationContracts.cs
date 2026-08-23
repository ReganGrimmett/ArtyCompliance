namespace Arty.Application.Notifications;

public enum NotificationSeverity
{
    Information = 0,
    Warning = 1,
    Critical = 2
}

public sealed record NotificationDto(
    Guid Id,
    string Title,
    string Message,
    NotificationSeverity Severity,
    bool IsRead,
    DateTime CreatedAtUtc);
