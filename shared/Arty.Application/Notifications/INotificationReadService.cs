using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public interface INotificationReadService
{

    Task<IReadOnlyList<NotificationReadModel>> GetNotificationsAsync(
        Guid organizationId,
        CancellationToken cancellationToken);



    Task<NotificationReadModel> CreateAsync(
        CreateNotificationRequest request,
        CancellationToken cancellationToken);

}
