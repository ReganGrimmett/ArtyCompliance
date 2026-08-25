namespace Arty.Application.Artimation.Contracts;


public sealed record ArtimationExecutionReadModel
{

    public required Guid ExecutionId { get; init; }


    public required Guid AssessmentId { get; init; }


    public required string AutomationName { get; init; }


    public required string Status { get; init; }


    public required DateTime StartedAtUtc { get; init; }

}
