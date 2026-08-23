namespace Arty.Api.Data.Tenant.Entities;

public static class AssessmentLifecycleStatuses
{
    public const string Preparation =
        "Preparation";

    public const string QaSubmitted =
        "QaSubmitted";

    public const string QaReview =
        "QaReview";

    public const string Returned =
        "Returned";

    public const string ReadyForExecution =
        "ReadyForExecution";

    public const string Execution =
        "Execution";

    public const string Closure =
        "Closure";

    public const string Closed =
        "Closed";
}


public static class AssessmentLifecycleTransitions
{
    public static bool CanTransition(
        string current,
        string next)
    {
        return (current, next) switch
        {
            (AssessmentLifecycleStatuses.Preparation,
                AssessmentLifecycleStatuses.QaSubmitted) => true,

            (AssessmentLifecycleStatuses.QaSubmitted,
                AssessmentLifecycleStatuses.QaReview) => true,

            (AssessmentLifecycleStatuses.QaReview,
                AssessmentLifecycleStatuses.Returned) => true,

            (AssessmentLifecycleStatuses.Returned,
                AssessmentLifecycleStatuses.Preparation) => true,

            (AssessmentLifecycleStatuses.QaReview,
                AssessmentLifecycleStatuses.ReadyForExecution) => true,

            (AssessmentLifecycleStatuses.ReadyForExecution,
                AssessmentLifecycleStatuses.Execution) => true,

            (AssessmentLifecycleStatuses.Execution,
                AssessmentLifecycleStatuses.Closure) => true,

            (AssessmentLifecycleStatuses.Closure,
                AssessmentLifecycleStatuses.Closed) => true,

            _ => false
        };
    }
}
