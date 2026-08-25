using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public sealed class NotificationReadService :
    INotificationReadService
{


    public Task<IReadOnlyList<NotificationReadModel>> GetNotificationsAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<NotificationReadModel> result =
        Array.Empty<NotificationReadModel>();


        return Task.FromResult(result);

    }



    public Task<NotificationReadModel> CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new NotificationReadModel
            {

                NotificationId =
                    Guid.NewGuid(),

                OrganizationId =
                    request.OrganizationId,

                Category =
                    request.Category,

                Severity =
                    request.Severity,

                Title =
                    request.Title,

                Message =
                    request.Message,

                IsRead =
                    false,

                CreatedAtUtc =
                    DateTime.UtcNow

            });

    }

}
