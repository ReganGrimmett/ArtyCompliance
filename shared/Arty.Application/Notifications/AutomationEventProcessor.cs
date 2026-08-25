using Arty.Application.Notifications.Contracts;


namespace Arty.Application.Notifications;


public sealed class AutomationEventProcessor :
    IAutomationEventProcessor
{


    private static readonly HashSet<string> SupportedEvents =
    new()
    {

        "Assessment.Created",

        "Assessment.StatusChanged",

        "Evidence.ExpirationApproaching",

        "Finding.Created",

        "Poam.MilestoneOverdue",

        "Calendar.EventApproaching"

    };



    private readonly INotificationReadService _notifications;



    public AutomationEventProcessor(
        INotificationReadService notifications)
    {
        _notifications = notifications;
    }



    public async Task ProcessAsync(
        DomainEventNotificationContext context,
        CancellationToken cancellationToken)
    {

        if(!SupportedEvents.Contains(
            context.EventType))
        {
            return;
        }



        await _notifications.CreateAsync(
            new CreateNotificationRequest
            {

                OrganizationId =
                    context.OrganizationId,

                Category =
                    "Automation",

                Severity =
                    "Information",

                Title =
                    context.EventType,

                Message =
                    $"Automation event received for {context.EntityId}"

            },
            cancellationToken);

    }

}
