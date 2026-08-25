using Arty.Application.Calendar.Contracts;


namespace Arty.Application.Calendar;


public sealed class AssessmentTimelineService :
    IAssessmentTimelineService
{


    public Task<IReadOnlyList<AssessmentTimelineEventReadModel>> GetTimelineAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<AssessmentTimelineEventReadModel> result =
        new List<AssessmentTimelineEventReadModel>
        {

            new()
            {

                AssessmentId =
                    assessmentId,

                OrganizationId =
                    Guid.Empty,

                MilestoneType =
                    "Preparation",

                Title =
                    "Assessment preparation window",

                ScheduledDateUtc =
                    DateTime.UtcNow,

                Status =
                    "Scheduled"

            }

        };


        return Task.FromResult(result);

    }

}
