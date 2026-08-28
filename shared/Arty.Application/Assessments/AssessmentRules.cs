namespace Arty.Application.Assessments;

public static class AssessmentStatuses
{
    public const string InProgress =
        "In Progress";

    public const string Scheduled =
        "Scheduled";

    public const string Completed =
        "Completed";

    public const string Delayed =
        "Delayed";

    public const string AtRisk =
        "At Risk";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                InProgress,
                Scheduled,
                Completed,
                Delayed,
                AtRisk
            },
            StringComparer.Ordinal);
}

public static class AssessmentTypes
{
    public const string Gap =
        "Gap";

    public const string Mock =
        "Mock";

    public const string Official =
        "Official";

    public const string SelfAssessment =
        "Self-Assessment";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Gap,
                Mock,
                Official,
                SelfAssessment
            },
            StringComparer.Ordinal);
}
public static class AssessmentCreationModes
{
    public const string StartClean =
        "StartClean";

    public const string FrameworkDefaults =
        "FrameworkDefaults";

    public const string OrganizationTemplate =
        "OrganizationTemplate";

    public const string ProviderTemplate =
        "ProviderTemplate";

    public const string PreviousAssessment =
        "PreviousAssessment";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                StartClean,
                FrameworkDefaults,
                OrganizationTemplate,
                ProviderTemplate,
                PreviousAssessment
            },
            StringComparer.Ordinal);
}

public static class AssessmentTeamRoles
{
    public const string Owner =
        "Owner";

    public const string Administrator =
        "Administrator";

    public const string Contributor =
        "Contributor";

    public const string Viewer =
        "Viewer";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Owner,
                Administrator,
                Contributor,
                Viewer
            },
            StringComparer.Ordinal);
}

public static class AssessmentReconciliationModes
{
    public const string Copy =
        "Copy";

    public const string Reference =
        "Reference";

    public const string Remap =
        "Remap";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Copy,
                Reference,
                Remap
            },
            StringComparer.Ordinal);
}

public static class AssessmentRevisionEventTypes
{
    public const string Created =
        "Created";

    public const string Updated =
        "Updated";

    public const string Finalized =
        "Finalized";

    public const string Reopened =
        "Reopened";

    public const string AssessmentStarted =
        "AssessmentStarted";

    public const string ConfigurationUpdated =
        "ConfigurationUpdated";

    public const string AssessorsUpdated =
        "AssessorsUpdated";

    public const string PointsOfContactUpdated =
        "PointsOfContactUpdated";
}

public static class AssessmentRules
{
    public static bool IsKnownStatus(
        string? status) =>
        status is not null &&
        AssessmentStatuses.All.Contains(status);

    public static bool IsKnownAssessmentType(
        string? assessmentType) =>
        assessmentType is not null &&
        AssessmentTypes.All.Contains(
            assessmentType);
    public static bool IsValidInitialStatus(
        string? status) =>
        IsKnownStatus(status) &&
        !string.Equals(
            status,
            AssessmentStatuses.Completed,
            StringComparison.Ordinal);

    public static bool CanStartAssessment(
        string? status,
        string? workflowState,
        bool isFinalized) =>
        !isFinalized &&
        string.Equals(
            status,
            AssessmentStatuses.Scheduled,
            StringComparison.Ordinal) &&
        string.Equals(
            workflowState,
            AssessmentWorkflowStates.Approved,
            StringComparison.Ordinal);

    public static bool IsKnownCreationMode(
        string? creationMode) =>
        creationMode is not null &&
        AssessmentCreationModes.All.Contains(
            creationMode);

    public static bool IsKnownTeamRole(
        string? role) =>
        role is not null &&
        AssessmentTeamRoles.All.Contains(role);

    public static bool IsKnownReconciliationMode(
        string? mode) =>
        mode is not null &&
        AssessmentReconciliationModes.All.Contains(
            mode);

    public static bool IsValidPercentage(
        decimal? value) =>
        !value.HasValue ||
        (
            value.Value >= 0m &&
            value.Value <= 100m
        );

    public static bool CanTransitionStatus(
        string currentStatus,
        string nextStatus,
        bool isFinalized)
    {
        if (isFinalized)
        {
            return false;
        }

        if (!IsKnownStatus(currentStatus) ||
            !IsKnownStatus(nextStatus))
        {
            return false;
        }

        if (string.Equals(
                currentStatus,
                nextStatus,
                StringComparison.Ordinal))
        {
            return true;
        }

        if (string.Equals(
                nextStatus,
                AssessmentStatuses.Completed,
                StringComparison.Ordinal))
        {
            return false;
        }

        return currentStatus switch
        {
            AssessmentStatuses.Scheduled =>
                nextStatus is
                    AssessmentStatuses.InProgress or
                    AssessmentStatuses.Delayed or
                    AssessmentStatuses.AtRisk,

            AssessmentStatuses.InProgress =>
                nextStatus is
                    AssessmentStatuses.Scheduled or
                    AssessmentStatuses.Delayed or
                    AssessmentStatuses.AtRisk,

            AssessmentStatuses.Delayed =>
                nextStatus is
                    AssessmentStatuses.Scheduled or
                    AssessmentStatuses.InProgress or
                    AssessmentStatuses.AtRisk,

            AssessmentStatuses.AtRisk =>
                nextStatus is
                    AssessmentStatuses.Scheduled or
                    AssessmentStatuses.InProgress or
                    AssessmentStatuses.Delayed,

            _ => false
        };
    }

    public static bool FrameworkReferencesMatch(
        Guid? sourceFrameworkId,
        Guid? sourceFrameworkVersionId,
        Guid targetFrameworkId,
        Guid targetFrameworkVersionId) =>
        sourceFrameworkId == targetFrameworkId &&
        sourceFrameworkVersionId ==
            targetFrameworkVersionId;
}