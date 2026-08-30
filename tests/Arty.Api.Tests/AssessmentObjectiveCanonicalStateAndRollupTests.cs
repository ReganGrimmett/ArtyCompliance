using Arty.Application.AssessmentExecution;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectiveCanonicalStateAndRollupTests
{
    [Fact]
    public void EmptyPreparation_NormalizesToNotSet()
    {
        var result =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    Array.Empty<string>());

        Assert.Equal(
            AssessmentObjectiveOperationalStatusValues
                .NotSet,
            Assert.Single(
                result));
    }

    [Fact]
    public void NullPreparation_NormalizesToNotSet()
    {
        var result =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    null);

        Assert.Equal(
            AssessmentObjectiveOperationalStatusValues
                .NotSet,
            Assert.Single(
                result));
    }

    [Fact]
    public void EmptyTrending_NormalizesToNotSet()
    {
        Assert.Equal(
            AssessmentObjectiveOperationalTrendingValues
                .NotSet,
            AssessmentObjectiveOperationalRules
                .NormalizeTrendingDetermination(
                    null));
    }

    [Fact]
    public void NotSet_CannotBeCombinedWithOutstandingPreparation()
    {
        Assert.Throws<ArgumentException>(
            () =>
                AssessmentObjectiveOperationalRules
                    .NormalizeStatusSelection(
                        new[]
                        {
                            AssessmentObjectiveOperationalStatusValues
                                .NotSet,
                            AssessmentObjectiveOperationalStatusValues
                                .NeedsDocumentation
                        }));
    }

    [Fact]
    public void Complete_CannotBeCombinedWithOutstandingPreparation()
    {
        Assert.Throws<ArgumentException>(
            () =>
                AssessmentObjectiveOperationalRules
                    .NormalizeStatusSelection(
                        new[]
                        {
                            AssessmentObjectiveOperationalStatusValues
                                .Complete,
                            AssessmentObjectiveOperationalStatusValues
                                .NeedsArtifact
                        }));
    }

    [Fact]
    public void OutstandingPreparationValues_CanBeCombined()
    {
        var result =
            AssessmentObjectiveOperationalRules
                .NormalizeStatusSelection(
                    new[]
                    {
                        AssessmentObjectiveOperationalStatusValues
                            .NeedsDocumentation,
                        AssessmentObjectiveOperationalStatusValues
                            .NeedsTechnicalUpdate,
                        AssessmentObjectiveOperationalStatusValues
                            .NeedsArtifact,
                        AssessmentObjectiveOperationalStatusValues
                            .NeedMoreInformation
                    });

        Assert.Equal(
            4,
            result.Count);
    }

    [Fact]
    public void NeedsEvidence_IsDerivedRatherThanCanonicalPersistence()
    {
        Assert.DoesNotContain(
            AssessmentPreparationPresentationValues
                .NeedsEvidence,
            AssessmentObjectiveOperationalStatusValues
                .All);

        Assert.True(
            AssessmentObjectiveOperationalRules
                .NeedsEvidence(
                    new[]
                    {
                        AssessmentObjectiveOperationalStatusValues
                            .NotSet
                    }));

        Assert.True(
            AssessmentObjectiveOperationalRules
                .NeedsEvidence(
                    new[]
                    {
                        AssessmentObjectiveOperationalStatusValues
                            .NeedsArtifact
                    }));

        Assert.False(
            AssessmentObjectiveOperationalRules
                .NeedsEvidence(
                    new[]
                    {
                        AssessmentObjectiveOperationalStatusValues
                            .Complete
                    }));
    }

    [Fact]
    public void RequirementRollup_UsesObjectivePreparationCompletion()
    {
        var result =
            AssessmentObjectivePreparationRollupRules
                .Build(
                    new[]
                    {
                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .Complete,
                            AssessmentObjectiveOperationalTrendingValues
                                .Met),

                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .NeedsArtifact,
                            AssessmentObjectiveOperationalTrendingValues
                                .NotMet)
                    });

        Assert.Equal(
            2,
            result.ApplicableObjectiveCount);

        Assert.Equal(
            1,
            result.CompleteObjectiveCount);

        Assert.Equal(
            1,
            result.NeedsEvidenceCount);

        Assert.Equal(
            50,
            result.ProgressPercent);

        Assert.False(
            result.IsComplete);

        Assert.Equal(
            AssessmentPreparationPresentationValues
                .NeedsEvidence,
            result.DerivedPreparationStatus);
    }

    [Fact]
    public void RequirementRollup_IsCompleteOnlyAtOneHundredPercent()
    {
        var result =
            AssessmentObjectivePreparationRollupRules
                .Build(
                    new[]
                    {
                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .Complete,
                            AssessmentObjectiveOperationalTrendingValues
                                .Met),

                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .Complete,
                            AssessmentObjectiveOperationalTrendingValues
                                .NotApplicable)
                    });

        Assert.Equal(
            100,
            result.ProgressPercent);

        Assert.True(
            result.IsComplete);

        Assert.Equal(
            0,
            result.NeedsEvidenceCount);

        Assert.Equal(
            AssessmentPreparationPresentationValues
                .Complete,
            result.DerivedPreparationStatus);
    }

    [Fact]
    public void TrendingRollups_KeepAllFourStatesDistinct()
    {
        var result =
            AssessmentObjectivePreparationRollupRules
                .Build(
                    new[]
                    {
                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .NotSet,
                            AssessmentObjectiveOperationalTrendingValues
                                .NotSet),

                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .NotSet,
                            AssessmentObjectiveOperationalTrendingValues
                                .Met),

                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .NotSet,
                            AssessmentObjectiveOperationalTrendingValues
                                .NotMet),

                        Objective(
                            AssessmentObjectiveOperationalStatusValues
                                .NotSet,
                            AssessmentObjectiveOperationalTrendingValues
                                .NotApplicable)
                    });

        Assert.Equal(
            1,
            result.TrendingNotSetCount);

        Assert.Equal(
            1,
            result.TrendingMetCount);

        Assert.Equal(
            1,
            result.TrendingNotMetCount);

        Assert.Equal(
            1,
            result.TrendingNotApplicableCount);
    }

    [Fact]
    public void ConnectedRollups_DeduplicateCanonicalObjects()
    {
        var sharedTask =
            Guid.NewGuid();

        var secondTask =
            Guid.NewGuid();

        var sharedFinding =
            Guid.NewGuid();

        var sharedArtifact =
            Guid.NewGuid();

        var result =
            AssessmentObjectivePreparationRollupRules
                .Build(
                    new[]
                    {
                        new
                            AssessmentObjectivePreparationRollupInput(
                                Guid.NewGuid(),
                                true,
                                new[]
                                {
                                    AssessmentObjectiveOperationalStatusValues
                                        .NotSet
                                },
                                AssessmentObjectiveOperationalTrendingValues
                                    .NotSet,
                                new[]
                                {
                                    sharedTask
                                },
                                new[]
                                {
                                    sharedFinding
                                },
                                new[]
                                {
                                    sharedArtifact
                                }),

                        new
                            AssessmentObjectivePreparationRollupInput(
                                Guid.NewGuid(),
                                true,
                                new[]
                                {
                                    AssessmentObjectiveOperationalStatusValues
                                        .Complete
                                },
                                AssessmentObjectiveOperationalTrendingValues
                                    .Met,
                                new[]
                                {
                                    sharedTask,
                                    secondTask
                                },
                                new[]
                                {
                                    sharedFinding
                                },
                                new[]
                                {
                                    sharedArtifact
                                })
                    });

        Assert.Equal(
            2,
            result.OpenTaskCount);

        Assert.Equal(
            1,
            result.FindingCount);

        Assert.Equal(
            1,
            result.ArtifactCount);
    }

    [Fact]
    public void NonApplicableObjectives_AreExcludedFromPreparationDenominator()
    {
        var result =
            AssessmentObjectivePreparationRollupRules
                .Build(
                    new[]
                    {
                        new
                            AssessmentObjectivePreparationRollupInput(
                                Guid.NewGuid(),
                                true,
                                new[]
                                {
                                    AssessmentObjectiveOperationalStatusValues
                                        .Complete
                                },
                                AssessmentObjectiveOperationalTrendingValues
                                    .Met),

                        new
                            AssessmentObjectivePreparationRollupInput(
                                Guid.NewGuid(),
                                false,
                                new[]
                                {
                                    AssessmentObjectiveOperationalStatusValues
                                        .NotSet
                                },
                                AssessmentObjectiveOperationalTrendingValues
                                    .NotSet)
                    });

        Assert.Equal(
            1,
            result.ApplicableObjectiveCount);

        Assert.Equal(
            1,
            result.CompleteObjectiveCount);

        Assert.Equal(
            100,
            result.ProgressPercent);

        Assert.True(
            result.IsComplete);
    }

    [Fact]
    public void DuplicateObjectiveInputs_AreRejected()
    {
        var objectiveId =
            Guid.NewGuid();

        Assert.Throws<ArgumentException>(
            () =>
                AssessmentObjectivePreparationRollupRules
                    .Build(
                        new[]
                        {
                            new
                                AssessmentObjectivePreparationRollupInput(
                                    objectiveId,
                                    true,
                                    null,
                                    null),

                            new
                                AssessmentObjectivePreparationRollupInput(
                                    objectiveId,
                                    true,
                                    null,
                                    null)
                        }));
    }

    private static
        AssessmentObjectivePreparationRollupInput
        Objective(
            string preparationStatus,
            string trendingDetermination) =>
        new(
            Guid.NewGuid(),
            true,
            new[]
            {
                preparationStatus
            },
            trendingDetermination);
}