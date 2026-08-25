namespace Arty.Application.Artimation.Contracts;


public sealed record ArtimationCaptureActivityReadModel
{

    public required Guid ExecutionId { get; init; }


    public int CapturedArtifacts { get; init; }


    public int CapturedScreenshots { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
