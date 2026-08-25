namespace Arty.Application.Calendar.Contracts;


public sealed record CalendarReminderReadModel
{

    public required Guid ReminderId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required Guid EventId { get; init; }


    public required string ReminderType { get; init; }


    public required DateTime TriggerAtUtc { get; init; }


    public bool Processed { get; init; }

}
