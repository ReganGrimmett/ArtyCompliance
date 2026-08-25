namespace Arty.Application.Calendar.Contracts;


public sealed record CreateCalendarEventRequest
{

    public required Guid OrganizationId { get; init; }


    public required string EventType { get; init; }


    public required string Title { get; init; }


    public required DateTime StartUtc { get; init; }


    public required DateTime EndUtc { get; init; }

}
