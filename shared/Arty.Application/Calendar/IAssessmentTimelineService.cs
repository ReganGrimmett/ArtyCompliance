using Arty.Application.Calendar.Contracts;


namespace Arty.Application.Calendar;


public interface IAssessmentTimelineService
{

    Task<IReadOnlyList<AssessmentTimelineEventReadModel>> GetTimelineAsync(
        Guid assessmentId,
        CancellationToken cancellationToken);

}
