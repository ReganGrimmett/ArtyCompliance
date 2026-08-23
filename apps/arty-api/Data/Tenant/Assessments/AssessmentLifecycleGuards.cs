using Arty.Api.Data.Tenant.Entities;

namespace Arty.Api.Data.Tenant.Assessments;

public static class AssessmentLifecycleGuards
{
    public static bool CanBeginExecution(
        string currentStatus,
        bool qaCompleted)
    {
        return
            qaCompleted &&
            currentStatus ==
                AssessmentLifecycleStatuses.ReadyForExecution;
    }


    public static bool CanClose(
        string currentStatus)
    {
        return
            currentStatus ==
                AssessmentLifecycleStatuses.Closure;
    }
}
