using Arty.Application.Artimation.Contracts;


namespace Arty.Application.Artimation;


public interface IAssessmentArtimationService
{

    Task<AssessmentArtimationSummaryReadModel> GetSummaryAsync(
        Guid assessmentId,
        CancellationToken cancellationToken);

}
