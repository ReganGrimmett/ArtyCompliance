using Arty.Application.Assessments;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentRulesTests
{
    [Theory]
    [InlineData("StartClean")]
    [InlineData("FrameworkDefaults")]
    [InlineData("OrganizationTemplate")]
    [InlineData("ProviderTemplate")]
    [InlineData("PreviousAssessment")]
    public void CreationModes_AreRecognized(
        string value)
    {
        Assert.True(
            AssessmentRules
                .IsKnownCreationMode(
                    value));
    }

    [Theory]
    [InlineData("In Progress")]
    [InlineData("Scheduled")]
    [InlineData("Completed")]
    [InlineData("Delayed")]
    [InlineData("At Risk")]
    public void AssessmentStatuses_AreRecognized(
        string value)
    {
        Assert.True(
            AssessmentRules
                .IsKnownStatus(
                    value));
    }

    [Fact]
    public void Completed_IsNotValidInitialStatus()
    {
        Assert.False(
            AssessmentRules
                .IsValidInitialStatus(
                    AssessmentStatuses.Completed));
    }

    [Fact]
    public void NormalLifecycleTransition_IsAllowed()
    {
        Assert.True(
            AssessmentRules
                .CanTransitionStatus(
                    AssessmentStatuses.Scheduled,
                    AssessmentStatuses.InProgress,
                    isFinalized: false));
    }

    [Fact]
    public void Completed_RequiresFinalization()
    {
        Assert.False(
            AssessmentRules
                .CanTransitionStatus(
                    AssessmentStatuses.InProgress,
                    AssessmentStatuses.Completed,
                    isFinalized: false));
    }

    [Fact]
    public void FinalizedAssessment_CannotTransition()
    {
        Assert.False(
            AssessmentRules
                .CanTransitionStatus(
                    AssessmentStatuses.Completed,
                    AssessmentStatuses.InProgress,
                    isFinalized: true));
    }

    [Theory]
    [InlineData("Owner")]
    [InlineData("Administrator")]
    [InlineData("Contributor")]
    [InlineData("Viewer")]
    public void TeamRoles_AreRecognized(
        string role)
    {
        Assert.True(
            AssessmentRules
                .IsKnownTeamRole(
                    role));
    }

    [Theory]
    [InlineData("Copy")]
    [InlineData("Reference")]
    [InlineData("Remap")]
    public void ReconciliationModes_AreRecognized(
        string mode)
    {
        Assert.True(
            AssessmentRules
                .IsKnownReconciliationMode(
                    mode));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25.5)]
    [InlineData(100)]
    public void Percentage_InRange_IsValid(
        decimal value)
    {
        Assert.True(
            AssessmentRules
                .IsValidPercentage(
                    value));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    public void Percentage_OutOfRange_IsInvalid(
        decimal value)
    {
        Assert.False(
            AssessmentRules
                .IsValidPercentage(
                    value));
    }

    [Fact]
    public void FrameworkVersionMatch_RequiresBothIds()
    {
        var frameworkId =
            Guid.NewGuid();

        var versionId =
            Guid.NewGuid();

        Assert.True(
            AssessmentRules
                .FrameworkReferencesMatch(
                    frameworkId,
                    versionId,
                    frameworkId,
                    versionId));

        Assert.False(
            AssessmentRules
                .FrameworkReferencesMatch(
                    frameworkId,
                    Guid.NewGuid(),
                    frameworkId,
                    versionId));
    }
}