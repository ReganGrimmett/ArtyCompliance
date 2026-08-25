using Arty.Application.Calendar.Contracts;


namespace Arty.Application.Calendar;


public sealed class CalendarReadService :
    ICalendarReadService
{


    public Task<IReadOnlyList<CalendarEventReadModel>> GetEventsAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<CalendarEventReadModel> result =
            Array.Empty<CalendarEventReadModel>();


        return Task.FromResult(result);

    }



    public Task<CalendarEventReadModel> CreateEventAsync(
        CreateCalendarEventRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new CalendarEventReadModel
            {

                EventId =
                    Guid.NewGuid(),

                OrganizationId =
                    request.OrganizationId,

                EventType =
                    request.EventType,

                Title =
                    request.Title,

                StartUtc =
                    request.StartUtc,

                EndUtc =
                    request.EndUtc,

                Status =
                    "Scheduled"

            });

    }



    public Task<ResourceScheduleReadModel> GetResourceScheduleAsync(
        Guid resourceId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ResourceScheduleReadModel
            {

                ResourceId =
                    resourceId,

                ScheduledEvents =
                    0,

                AvailableSlots =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
