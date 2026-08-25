namespace Arty.Application.Notifications.Contracts;


public sealed record AutomationRuleReadModel
{

    public required Guid RuleId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string TriggerType { get; init; }


    public required string ActionType { get; init; }


    public bool Enabled { get; init; }

}
