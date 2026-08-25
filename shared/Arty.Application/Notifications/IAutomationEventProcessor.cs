using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public interface IAutomationEventProcessor
{

    Task ProcessAsync(
        DomainEventNotificationContext context,
        CancellationToken cancellationToken);

}
