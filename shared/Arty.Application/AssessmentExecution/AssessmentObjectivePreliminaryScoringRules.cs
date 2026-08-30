using System;
using Arty.Application.Frameworks;

namespace Arty.Application.AssessmentExecution;

public static class
    AssessmentObjectivePreliminaryScoringRules
{
    public static string ToEvaluationState(
        string? trendingDetermination)
    {
        var trending =
            AssessmentObjectiveOperationalRules
                .NormalizeTrendingDetermination(
                    trendingDetermination);

        return trending switch
        {
            AssessmentObjectiveOperationalTrendingValues
                .Met =>
                FrameworkDeterminations.Met,

            AssessmentObjectiveOperationalTrendingValues
                .NotMet =>
                FrameworkDeterminations.NotMet,

            AssessmentObjectiveOperationalTrendingValues
                .NotApplicable =>
                FrameworkDeterminations.NotApplicable,

            AssessmentObjectiveOperationalTrendingValues
                .NotSet =>
                FrameworkDeterminations.NeedsEvidence,

            _ =>
                throw new InvalidOperationException(
                    "Normalized Objective trending determination was not recognized.")
        };
    }
}