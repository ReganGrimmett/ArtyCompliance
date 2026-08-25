using Arty.Application.Calendar.Contracts;


namespace Arty.Application.Calendar;


public sealed class ReminderService :
    IReminderService
{


    public Task<IReadOnlyList<CalendarReminderReadModel>> GetUpcomingRemindersAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<CalendarReminderReadModel> result =
            Array.Empty<CalendarReminderReadModel>();


        return Task.FromResult(result);

    }



    public Task<ReminderPreferenceReadModel> GetPreferencesAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ReminderPreferenceReadModel
            {

                OrganizationId =
                    organizationId,

                AssessmentRemindersEnabled =
                    true,

                EvidenceExpirationRemindersEnabled =
                    true,

                PoamDeadlineRemindersEnabled =
                    true,

                DefaultReminderDaysBefore =
                    7

            });

    }

}
