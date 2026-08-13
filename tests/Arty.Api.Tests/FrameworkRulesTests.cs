using Arty.Application.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkRulesTests
{
    [Theory]
    [InlineData("Domain")]
    [InlineData("Family")]
    [InlineData("Control")]
    [InlineData("Requirement")]
    [InlineData("Objective")]
    [InlineData("SubObjective")]
    public void CanonicalNodeTypes_AreRecognized(
        string value)
    {
        Assert.True(
            FrameworkRules.IsKnownNodeType(
                value));
    }

    [Fact]
    public void Rollup_NotMetDominates()
    {
        var result =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.Met,
                    FrameworkDeterminations.NotMet,
                    FrameworkDeterminations.Met
                });

        Assert.Equal(
            FrameworkDeterminations.NotMet,
            result);
    }

    [Fact]
    public void Rollup_NeedsEvidencePreventsMet()
    {
        var result =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.Met,
                    FrameworkDeterminations.NeedsEvidence
                });

        Assert.Equal(
            FrameworkDeterminations.NeedsEvidence,
            result);
    }

    [Fact]
    public void Rollup_AllNotApplicable_IsNotApplicable()
    {
        var result =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.NotApplicable,
                    FrameworkDeterminations.NotApplicable
                });

        Assert.Equal(
            FrameworkDeterminations.NotApplicable,
            result);
    }

    [Fact]
    public void Rollup_MetAndNotApplicable_IsMet()
    {
        var result =
            FrameworkRules.RollUpDetermination(
                new[]
                {
                    FrameworkDeterminations.Met,
                    FrameworkDeterminations.NotApplicable
                });

        Assert.Equal(
            FrameworkDeterminations.Met,
            result);
    }

    [Fact]
    public void NeedsEvidence_IsStoredAsWorkflowState()
    {
        var persisted =
            FrameworkRules.ToPersistence(
                FrameworkDeterminations.NeedsEvidence);

        Assert.Null(
            persisted.Determination);

        Assert.Equal(
            FrameworkWorkflowStates.NeedsEvidence,
            persisted.WorkflowState);
    }

    [Fact]
    public void Met_IsStoredAsSubstantiveDetermination()
    {
        var persisted =
            FrameworkRules.ToPersistence(
                FrameworkDeterminations.Met);

        Assert.Equal(
            FrameworkDeterminations.Met,
            persisted.Determination);

        Assert.Equal(
            FrameworkWorkflowStates.Determined,
            persisted.WorkflowState);
    }

    [Fact]
    public void EffectiveEvaluationState_Unresolved_IsNeedsEvidence()
    {
        var state =
            FrameworkRules.GetEvaluationState(
                null,
                FrameworkWorkflowStates.NeedsEvidence);

        Assert.Equal(
            FrameworkDeterminations.NeedsEvidence,
            state);
    }

    [Theory]
    [InlineData("Published")]
    [InlineData("Archived")]
    public void NonDraftVersion_CannotBeEdited(
        string status)
    {
        Assert.False(
            FrameworkRules.CanEditVersion(
                status));
    }

    [Fact]
    public void OnlyPublishedVersion_IsAssessmentEligible()
    {
        Assert.True(
            FrameworkRules
                .CanUseVersionForAssessment(
                    FrameworkVersionStatuses.Published));

        Assert.False(
            FrameworkRules
                .CanUseVersionForAssessment(
                    FrameworkVersionStatuses.Draft));

        Assert.False(
            FrameworkRules
                .CanUseVersionForAssessment(
                    FrameworkVersionStatuses.Archived));
    }}