using Arty.Application.Calendar.Contracts;


namespace Arty.Application.Calendar;


public interface ICalendarReadService
{

    Task<IReadOnlyList<CalendarEventReadModel>> GetEventsAsync(
        Guid organizationId,
        CancellationToken cancellationToken);



    Task<CalendarEventReadModel> CreateEventAsync(
        CreateCalendarEventRequest request,
        CancellationToken cancellationToken);



    Task<ResourceScheduleReadModel> GetResourceScheduleAsync(
        Guid resourceId,
        CancellationToken cancellationToken);

}
