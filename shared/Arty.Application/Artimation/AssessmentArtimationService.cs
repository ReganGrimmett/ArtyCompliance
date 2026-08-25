using Arty.Application.Artimation.Contracts;


namespace Arty.Application.Artimation;


public sealed class AssessmentArtimationService :
    IAssessmentArtimationService
{


    public Task<AssessmentArtimationSummaryReadModel> GetSummaryAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new AssessmentArtimationSummaryReadModel
            {

                AssessmentId =
                    assessmentId,

                TotalExecutions =
                    0,

                SuccessfulExecutions =
                    0,

                FailedExecutions =
                    0,

                CapturedArtifacts =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
