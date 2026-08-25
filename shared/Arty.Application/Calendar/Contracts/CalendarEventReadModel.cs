namespace Arty.Application.Calendar.Contracts;


public sealed record CalendarEventReadModel
{

    public required Guid EventId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string EventType { get; init; }


    public required string Title { get; init; }


    public required DateTime StartUtc { get; init; }


    public required DateTime EndUtc { get; init; }


    public required string Status { get; init; }

}
