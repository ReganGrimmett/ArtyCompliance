namespace Arty.Application.Assessments;

public static class AssessmentConfigurationRules
{
    public static bool AreDueDatesOrdered(
        DateTime? tenantReviewDueDate,
        DateTime? readinessReviewDueDate,
        DateTime? artifactDueDate,
        DateTime? assessmentDate)
    {
        DateTime? previous =
            null;

        foreach (
            var candidate
            in new[]
            {
                tenantReviewDueDate,
                readinessReviewDueDate,
                artifactDueDate,
                assessmentDate
            })
        {
            if (!candidate.HasValue)
            {
                continue;
            }

            if (
                previous.HasValue &&
                candidate.Value <
                    previous.Value)
            {
                return false;
            }

            previous =
                candidate.Value;
        }

        return true;
    }
}