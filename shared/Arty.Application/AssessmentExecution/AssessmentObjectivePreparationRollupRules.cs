namespace Arty.Application.AssessmentExecution;

public static class
    AssessmentPreparationPresentationValues
{
    public const string NotSet =
        "NotSet";

    public const string Complete =
        "Complete";

    /*
     * Derived presentation state only.
     * This value is never authoritative Objective persistence.
     */
    public const string NeedsEvidence =
        "NeedsEvidence";
}

public sealed record
    AssessmentObjectivePreparationRollupInput(
        Guid ObjectiveId,
        bool IsApplicable,
        IReadOnlyCollection<string>?
            PreparationStatuses,
        string? TrendingDetermination,
        IReadOnlyCollection<Guid>?
            OpenTaskIds = null,
        IReadOnlyCollection<Guid>?
            FindingIds = null,
        IReadOnlyCollection<Guid>?
            ArtifactIds = null);

public sealed record
    AssessmentObjectivePreparationRollup(
        int ApplicableObjectiveCount,
        int CompleteObjectiveCount,
        int NeedsEvidenceCount,
        int TrendingNotSetCount,
        int TrendingMetCount,
        int TrendingNotMetCount,
        int TrendingNotApplicableCount,
        int OpenTaskCount,
        int FindingCount,
        int ArtifactCount,
        int ProgressPercent,
        bool IsComplete,
        string DerivedPreparationStatus);

public static class
    AssessmentObjectivePreparationRollupRules
{
    public static
        AssessmentObjectivePreparationRollup
        Build(
            IEnumerable<
                AssessmentObjectivePreparationRollupInput>?
                    objectives)
    {
        var rows =
            objectives?
                .ToArray() ??
            Array.Empty<
                AssessmentObjectivePreparationRollupInput>();

        var duplicateObjective =
            rows
                .GroupBy(
                    x => x.ObjectiveId)
                .FirstOrDefault(
                    group =>
                        group.Count() > 1);

        if (duplicateObjective is not null)
        {
            throw new ArgumentException(
                $"Objective '{duplicateObjective.Key}' was supplied more than once to the preparation rollup.",
                nameof(objectives));
        }

        var applicable =
            rows
                .Where(
                    x => x.IsApplicable)
                .ToArray();

        var completeCount =
            0;

        var needsEvidenceCount =
            0;

        var trendingNotSetCount =
            0;

        var trendingMetCount =
            0;

        var trendingNotMetCount =
            0;

        var trendingNotApplicableCount =
            0;

        var openTaskIds =
            new HashSet<Guid>();

        var findingIds =
            new HashSet<Guid>();

        var artifactIds =
            new HashSet<Guid>();

        foreach (var objective in applicable)
        {
            if (
                AssessmentObjectiveOperationalRules
                    .IsPreparationComplete(
                        objective
                            .PreparationStatuses))
            {
                completeCount++;
            }
            else
            {
                needsEvidenceCount++;
            }

            var trending =
                AssessmentObjectiveOperationalRules
                    .NormalizeTrendingDetermination(
                        objective
                            .TrendingDetermination);

            switch (trending)
            {
                case
                    AssessmentObjectiveOperationalTrendingValues
                        .NotSet:
                    trendingNotSetCount++;
                    break;

                case
                    AssessmentObjectiveOperationalTrendingValues
                        .Met:
                    trendingMetCount++;
                    break;

                case
                    AssessmentObjectiveOperationalTrendingValues
                        .NotMet:
                    trendingNotMetCount++;
                    break;

                case
                    AssessmentObjectiveOperationalTrendingValues
                        .NotApplicable:
                    trendingNotApplicableCount++;
                    break;

                default:
                    throw new InvalidOperationException(
                        "Normalized Objective trending determination was not recognized.");
            }

            AddDistinct(
                openTaskIds,
                objective.OpenTaskIds);

            AddDistinct(
                findingIds,
                objective.FindingIds);

            AddDistinct(
                artifactIds,
                objective.ArtifactIds);
        }

        var applicableCount =
            applicable.Length;

        var isComplete =
            applicableCount > 0 &&
            completeCount ==
                applicableCount;

        var progressPercent =
            applicableCount == 0
                ? 0
                : (int)Math.Round(
                    completeCount *
                        100m /
                        applicableCount,
                    0,
                    MidpointRounding
                        .AwayFromZero);

        var derivedPreparationStatus =
            applicableCount == 0
                ? AssessmentPreparationPresentationValues
                    .NotSet
                : isComplete
                    ? AssessmentPreparationPresentationValues
                        .Complete
                    : AssessmentPreparationPresentationValues
                        .NeedsEvidence;

        return new(
            applicableCount,
            completeCount,
            needsEvidenceCount,
            trendingNotSetCount,
            trendingMetCount,
            trendingNotMetCount,
            trendingNotApplicableCount,
            openTaskIds.Count,
            findingIds.Count,
            artifactIds.Count,
            progressPercent,
            isComplete,
            derivedPreparationStatus);
    }

    private static void AddDistinct(
        HashSet<Guid> target,
        IReadOnlyCollection<Guid>? values)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values)
        {
            if (value != Guid.Empty)
            {
                target.Add(
                    value);
            }
        }
    }
}