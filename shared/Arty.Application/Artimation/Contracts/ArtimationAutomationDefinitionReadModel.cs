namespace Arty.Application.Artimation.Contracts;


public sealed record ArtimationAutomationDefinitionReadModel
{

    public required Guid AutomationId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string Name { get; init; }


    public required string TriggerType { get; init; }


    public required string RunnerType { get; init; }


    public bool Enabled { get; init; }

}
