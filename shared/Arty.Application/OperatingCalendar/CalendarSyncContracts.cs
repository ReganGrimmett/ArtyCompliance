namespace Arty.Application.OperatingCalendar;

public enum CalendarProviderType
{
    Google = 0,
    Microsoft = 1
}

public enum CalendarSyncStatus
{
    Pending = 0,
    Synchronizing = 1,
    Completed = 2,
    Conflict = 3,
    Failed = 4
}

public static class CalendarSyncRules
{
    public static bool CanTransition(
        CalendarSyncStatus current,
        CalendarSyncStatus next)
    {
        return (current, next) switch
        {
            (CalendarSyncStatus.Pending, CalendarSyncStatus.Synchronizing) => true,
            (CalendarSyncStatus.Synchronizing, CalendarSyncStatus.Completed) => true,
            (CalendarSyncStatus.Synchronizing, CalendarSyncStatus.Conflict) => true,
            (CalendarSyncStatus.Synchronizing, CalendarSyncStatus.Failed) => true,

            (CalendarSyncStatus.Conflict, CalendarSyncStatus.Synchronizing) => true,

            _ => false
        };
    }
}