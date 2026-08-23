namespace Arty.Api.Data.Tenant.Entities;

public static class AssessmentQaWorkflow
{
    public static bool CanTransition(
        string current,
        string next)
    {
        return (current, next) switch
        {
            (AssessmentQaStatuses.Pending,
                AssessmentQaStatuses.InReview) => true,

            (AssessmentQaStatuses.InReview,
                AssessmentQaStatuses.Completed) => true,

            (AssessmentQaStatuses.InReview,
                AssessmentQaStatuses.Returned) => true,

            (AssessmentQaStatuses.Returned,
                AssessmentQaStatuses.InReview) => true,

            _ => false
        };
    }
}
