using Arty.Application.Artifacts;

namespace Arty.Api.Tests.Applicability;

public sealed class ArtifactApplicabilityRulesTests
{
    [Fact]
    public void UnrestrictedDimensions_AreApplicable()
    {
        var result =
            ArtifactApplicabilityRules.Evaluate(
                new ArtifactApplicabilityEvaluationInput(
                    ArtifactApplicabilityModes.Unrestricted,
                    Array.Empty<Guid>(),
                    Array.Empty<Guid>(),
                    ArtifactApplicabilityModes.Unrestricted,
                    Array.Empty<Guid>(),
                    Array.Empty<Guid>()));

        Assert.True(result.IsApplicable);

        Assert.Equal(
            ArtifactApplicabilityDecisionReasons.Applicable,
            result.Reason);
    }

    [Fact]
    public void RestrictedTechnology_MustMatchEffectiveScope()
    {
        var allowed =
            Guid.NewGuid();

        var result =
            ArtifactApplicabilityRules.Evaluate(
                new ArtifactApplicabilityEvaluationInput(
                    ArtifactApplicabilityModes.Restricted,
                    new[] { allowed },
                    new[] { Guid.NewGuid() },
                    ArtifactApplicabilityModes.Unrestricted,
                    Array.Empty<Guid>(),
                    Array.Empty<Guid>()));

        Assert.False(result.IsApplicable);

        Assert.Equal(
            ArtifactApplicabilityDecisionReasons
                .TechnologyMismatch,
            result.Reason);
    }

    [Fact]
    public void ServiceAgreementMismatch_IsHardExclusionGate()
    {
        var technology =
            Guid.NewGuid();

        var allowedAgreement =
            Guid.NewGuid();

        var result =
            ArtifactApplicabilityRules.Evaluate(
                new ArtifactApplicabilityEvaluationInput(
                    ArtifactApplicabilityModes.Restricted,
                    new[] { technology },
                    new[] { technology },
                    ArtifactApplicabilityModes.Restricted,
                    new[] { allowedAgreement },
                    new[] { Guid.NewGuid() }));

        Assert.False(result.IsApplicable);

        Assert.Equal(
            ArtifactApplicabilityDecisionReasons
                .ServiceAgreementMismatch,
            result.Reason);
    }

    [Fact]
    public void BothRestrictedDimensions_MustMatch()
    {
        var technology =
            Guid.NewGuid();

        var agreement =
            Guid.NewGuid();

        var result =
            ArtifactApplicabilityRules.Evaluate(
                new ArtifactApplicabilityEvaluationInput(
                    ArtifactApplicabilityModes.Restricted,
                    new[] { technology },
                    new[] { technology },
                    ArtifactApplicabilityModes.Restricted,
                    new[] { agreement },
                    new[] { agreement }));

        Assert.True(result.IsApplicable);
    }

    [Fact]
    public void RequirementOverride_ReplacesAssessmentScope()
    {
        var assessmentTechnology =
            Guid.NewGuid();

        var requirementTechnology =
            Guid.NewGuid();

        var effective =
            ArtifactApplicabilityRules
                .ResolveEffectiveTechnologyScope(
                    new[]
                    {
                        assessmentTechnology
                    },
                    true,
                    new[]
                    {
                        requirementTechnology
                    });

        Assert.DoesNotContain(
            assessmentTechnology,
            effective);

        Assert.Contains(
            requirementTechnology,
            effective);
    }

    [Fact]
    public void ExplicitEmptyRequirementOverride_RemainsEmpty()
    {
        var effective =
            ArtifactApplicabilityRules
                .ResolveEffectiveTechnologyScope(
                    new[]
                    {
                        Guid.NewGuid()
                    },
                    true,
                    Array.Empty<Guid>());

        Assert.Empty(effective);
    }

    [Fact]
    public void RestrictedDimensionWithoutAssociations_FailsClosed()
    {
        var result =
            ArtifactApplicabilityRules.Evaluate(
                new ArtifactApplicabilityEvaluationInput(
                    ArtifactApplicabilityModes.Restricted,
                    Array.Empty<Guid>(),
                    new[] { Guid.NewGuid() },
                    ArtifactApplicabilityModes.Unrestricted,
                    Array.Empty<Guid>(),
                    Array.Empty<Guid>()));

        Assert.False(result.IsApplicable);

        Assert.Equal(
            ArtifactApplicabilityDecisionReasons
                .InvalidConfiguration,
            result.Reason);
    }
}