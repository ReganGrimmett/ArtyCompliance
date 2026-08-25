namespace Arty.Application.Artimation.Contracts;


public sealed record AssessmentArtimationSummaryReadModel
{

    public required Guid AssessmentId { get; init; }


    public int TotalExecutions { get; init; }


    public int SuccessfulExecutions { get; init; }


    public int FailedExecutions { get; init; }


    public int CapturedArtifacts { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
