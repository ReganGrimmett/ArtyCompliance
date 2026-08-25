namespace Arty.Application.Notifications.Contracts;


public sealed record CreateNotificationRequest
{

    public required Guid OrganizationId { get; init; }


    public required string Category { get; init; }


    public required string Severity { get; init; }


    public required string Title { get; init; }


    public required string Message { get; init; }

}
