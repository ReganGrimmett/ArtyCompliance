namespace Arty.Application.Notifications.Contracts;


public sealed record AutomationTriggerDefinition
{

    public required string EventType { get; init; }


    public required string Description { get; init; }


    public bool Enabled { get; init; }

}
