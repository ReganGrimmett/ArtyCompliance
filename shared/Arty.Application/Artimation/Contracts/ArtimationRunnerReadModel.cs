namespace Arty.Application.Artimation.Contracts;


public sealed record ArtimationRunnerReadModel
{

    public required Guid RunnerId { get; init; }


    public required string RunnerType { get; init; }


    public required string Status { get; init; }


    public required DateTime LastHeartbeatUtc { get; init; }

}
