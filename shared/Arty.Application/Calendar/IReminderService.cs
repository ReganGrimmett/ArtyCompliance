using Arty.Application.Calendar.Contracts;


namespace Arty.Application.Calendar;


public interface IReminderService
{

    Task<IReadOnlyList<CalendarReminderReadModel>> GetUpcomingRemindersAsync(
        Guid organizationId,
        CancellationToken cancellationToken);



    Task<ReminderPreferenceReadModel> GetPreferencesAsync(
        Guid organizationId,
        CancellationToken cancellationToken);

}
