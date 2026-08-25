namespace Arty.Application.Notifications.Contracts;


public sealed record AutomationTriggerCatalogItem
{

    public required string EventType { get; init; }


    public required string Description { get; init; }


    public bool Enabled { get; init; }

}
