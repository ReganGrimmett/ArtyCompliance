namespace Arty.Application.Notifications.Contracts;


public sealed record NotificationReadModel
{

    public required Guid NotificationId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string Category { get; init; }


    public required string Severity { get; init; }


    public required string Title { get; init; }


    public required string Message { get; init; }


    public bool IsRead { get; init; }


    public required DateTime CreatedAtUtc { get; init; }

}
