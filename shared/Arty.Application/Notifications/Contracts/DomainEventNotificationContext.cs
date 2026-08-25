namespace Arty.Application.Notifications.Contracts;


public sealed record DomainEventNotificationContext
{

    public required Guid OrganizationId { get; init; }


    public required string EventType { get; init; }


    public required Guid EntityId { get; init; }


    public required DateTime OccurredAtUtc { get; init; }

}
