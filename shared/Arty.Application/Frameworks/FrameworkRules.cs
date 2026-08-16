namespace Arty.Application.Frameworks;

public static class FrameworkLayers
{
    public const string Authoritative =
        "Authoritative";

    public const string ArtyGuidance =
        "ArtyGuidance";

    public const string OrganizationConfiguration =
        "OrganizationConfiguration";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Authoritative,
                ArtyGuidance,
                OrganizationConfiguration
            },
            StringComparer.Ordinal);
}

public static class FrameworkVersionStatuses
{
    public const string Draft =
        "Draft";

    public const string Published =
        "Published";

    public const string Archived =
        "Archived";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                Published,
                Archived
            },
            StringComparer.Ordinal);
}

public static class FrameworkNodeTypes
{
    public const string Domain =
        "Domain";

    public const string Family =
        "Family";

    public const string Control =
        "Control";

    public const string Requirement =
        "Requirement";

    public const string Objective =
        "Objective";

    public const string SubObjective =
        "SubObjective";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Domain,
                Family,
                Control,
                Requirement,
                Objective,
                SubObjective
            },
            StringComparer.Ordinal);
}

/*
 * NeedsEvidence is an evaluation state exposed to
 * clients. It is intentionally not a substantive
 * determination persisted in AssessmentFrameworkNode.
 */
public static class FrameworkDeterminations
{
    public const string NeedsEvidence =
        "NeedsEvidence";

    public const string Met =
        "Met";

    public const string NotMet =
        "NotMet";

    public const string NotApplicable =
        "NotApplicable";

    public static IReadOnlySet<string>
        Substantive { get; } =
            new HashSet<string>(
                new[]
                {
                    Met,
                    NotMet,
                    NotApplicable
                },
                StringComparer.Ordinal);

    public static IReadOnlySet<string>
        EvaluationStates { get; } =
            new HashSet<string>(
                new[]
                {
                    NeedsEvidence,
                    Met,
                    NotMet,
                    NotApplicable
                },
                StringComparer.Ordinal);
}

public static class FrameworkWorkflowStates
{
    public const string NeedsEvidence =
        "NeedsEvidence";

    public const string ReadyForDetermination =
        "ReadyForDetermination";

    public const string Determined =
        "Determined";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                NeedsEvidence,
                ReadyForDetermination,
                Determined
            },
            StringComparer.Ordinal);
}

public static class FrameworkResponsibilityTypes
{
    public const string Customer =
        "Customer";

    public const string Provider =
        "Provider";

    public const string Shared =
        "Shared";

    public const string Inherited =
        "Inherited";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Customer,
                Provider,
                Shared,
                Inherited
            },
            StringComparer.Ordinal);
}

public static class FrameworkScoringMethods
{
    public const string None =
        "None";

    public const string Additive =
        "Additive";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                None,
                Additive
            },
            StringComparer.Ordinal);
}

public static class FrameworkScoringPresets
{
    public const string CmmcLevel2_110 =
        "CMMC-L2-110";

    public const string CmmcLevel3_24 =
        "CMMC-L3-24";
}

public sealed record FrameworkEvaluationPersistence(
    string? Determination,
    string WorkflowState);

public static class FrameworkRules
{
    public static bool IsKnownLayer(
        string? value) =>
        value is not null &&
        FrameworkLayers.All.Contains(value);

    public static bool IsKnownVersionStatus(
        string? value) =>
        value is not null &&
        FrameworkVersionStatuses.All.Contains(
            value);

    public static bool IsKnownNodeType(
        string? value) =>
        value is not null &&
        FrameworkNodeTypes.All.Contains(value);

    public static bool IsKnownDetermination(
        string? value) =>
        value is not null &&
        FrameworkDeterminations
            .EvaluationStates
            .Contains(value);

    public static bool
        IsKnownSubstantiveDetermination(
            string? value) =>
        value is not null &&
        FrameworkDeterminations
            .Substantive
            .Contains(value);

    public static bool IsKnownWorkflowState(
        string? value) =>
        value is not null &&
        FrameworkWorkflowStates.All.Contains(
            value);

    public static bool IsKnownResponsibilityType(
        string? value) =>
        value is not null &&
        FrameworkResponsibilityTypes.All.Contains(
            value);

    public static bool IsKnownScoringMethod(
        string? value) =>
        value is not null &&
        FrameworkScoringMethods.All.Contains(
            value);

    public static bool IsDraft(
        string? status) =>
        string.Equals(
            status,
            FrameworkVersionStatuses.Draft,
            StringComparison.Ordinal);

    public static bool IsPublished(
        string? status) =>
        string.Equals(
            status,
            FrameworkVersionStatuses.Published,
            StringComparison.Ordinal);

    public static bool CanEditVersion(
        string? status) =>
        IsDraft(status);

    public static bool CanUseVersionForAssessment(
        string? status) =>
        IsPublished(status);

    public static FrameworkEvaluationPersistence
        ToPersistence(
            string evaluationState)
    {
        if (string.Equals(
                evaluationState,
                FrameworkDeterminations.NeedsEvidence,
                StringComparison.Ordinal))
        {
            return new FrameworkEvaluationPersistence(
                null,
                FrameworkWorkflowStates.NeedsEvidence);
        }

        if (!IsKnownSubstantiveDetermination(
                evaluationState))
        {
            throw new ArgumentOutOfRangeException(
                nameof(evaluationState),
                evaluationState,
                "Unknown framework evaluation state.");
        }

        return new FrameworkEvaluationPersistence(
            evaluationState,
            FrameworkWorkflowStates.Determined);
    }

    public static string GetEvaluationState(
        string? determination,
        string workflowState)
    {
        if (!string.Equals(
                workflowState,
                FrameworkWorkflowStates.Determined,
                StringComparison.Ordinal) ||
            !IsKnownSubstantiveDetermination(
                determination))
        {
            return FrameworkDeterminations
                .NeedsEvidence;
        }

        return determination!;
    }

    public static string RollUpDetermination(
        IEnumerable<string>
            childEvaluationStates)
    {
        var values =
            childEvaluationStates
                .Where(IsKnownDetermination)
                .ToArray();

        if (values.Length == 0)
        {
            return FrameworkDeterminations
                .NeedsEvidence;
        }

        if (values.Any(
                x =>
                    string.Equals(
                        x,
                        FrameworkDeterminations.NotMet,
                        StringComparison.Ordinal)))
        {
            return FrameworkDeterminations.NotMet;
        }

        if (values.Any(
                x =>
                    string.Equals(
                        x,
                        FrameworkDeterminations
                            .NeedsEvidence,
                        StringComparison.Ordinal)))
        {
            return FrameworkDeterminations
                .NeedsEvidence;
        }

        if (values.All(
                x =>
                    string.Equals(
                        x,
                        FrameworkDeterminations
                            .NotApplicable,
                        StringComparison.Ordinal)))
        {
            return FrameworkDeterminations
                .NotApplicable;
        }

        return FrameworkDeterminations.Met;
    }

    public static string NormalizeRolledUpDetermination(
        string rolledUpDetermination,
        bool notApplicableEquivalentToMet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            rolledUpDetermination);

        if (
            notApplicableEquivalentToMet &&
            string.Equals(
                rolledUpDetermination,
                FrameworkDeterminations.NotApplicable,
                StringComparison.Ordinal)
        )
        {
            return FrameworkDeterminations.Met;
        }

        return rolledUpDetermination;
    }
}