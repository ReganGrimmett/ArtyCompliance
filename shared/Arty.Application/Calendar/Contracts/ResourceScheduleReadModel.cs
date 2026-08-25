namespace Arty.Application.Calendar.Contracts;


public sealed record ResourceScheduleReadModel
{

    public required Guid ResourceId { get; init; }


    public int ScheduledEvents { get; init; }


    public int AvailableSlots { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
