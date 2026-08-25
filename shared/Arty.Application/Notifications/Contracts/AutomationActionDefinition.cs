namespace Arty.Application.Notifications.Contracts;


public sealed record AutomationActionDefinition
{

    public required string ActionType { get; init; }


    public required string Description { get; init; }


    public bool Enabled { get; init; }

}
