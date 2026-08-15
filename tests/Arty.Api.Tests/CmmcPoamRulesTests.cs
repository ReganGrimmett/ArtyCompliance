using Arty.Application.Poam;

namespace Arty.Api.Tests.Poam;

public sealed class CmmcPoamRulesTests
{
    [Fact]
    public void Level1_IsNeverEligibleForConditionalPoam()
    {
        var result =
            CmmcPoamRules.EvaluateLevel1(
                "NOT MET");

        Assert.False(result.IsEligible);

        Assert.Equal(
            "Level1PoamProhibited",
            result.ReasonCode);
    }

    [Fact]
    public void Level2_BelowEightyPercent_IsIneligible()
    {
        var result =
            CmmcPoamRules.EvaluateLevel2(
                assessmentScore: 87,
                requirementKey:
                    "AC.L2-3.1.3",
                determination:
                    "NOT MET",
                deductionPoints: 1);

        Assert.False(result.IsEligible);

        Assert.Equal(
            "AssessmentScoreBelowThreshold",
            result.ReasonCode);
    }

    [Fact]
    public void Level2_OnePointRequirementAtThreshold_IsEligible()
    {
        var result =
            CmmcPoamRules.EvaluateLevel2(
                assessmentScore: 88,
                requirementKey:
                    "AC.L2-3.1.3",
                determination:
                    "NOT MET",
                deductionPoints: 1);

        Assert.True(result.IsEligible);
    }

    [Fact]
    public void Level2_ExplicitlyProhibitedRequirement_IsIneligible()
    {
        var result =
            CmmcPoamRules.EvaluateLevel2(
                assessmentScore: 110,
                requirementKey:
                    "CA.L2-3.12.4",
                determination:
                    "NOT MET",
                deductionPoints: 1);

        Assert.False(result.IsEligible);

        Assert.Equal(
            "RequirementExplicitlyProhibited",
            result.ReasonCode);
    }

    [Fact]
    public void Level2_Sc1311PartialEncryptionException_IsEligible()
    {
        var result =
            CmmcPoamRules.EvaluateLevel2(
                assessmentScore: 88,
                requirementKey:
                    "SC.L2-3.13.11",
                determination:
                    "NOT MET",
                deductionPoints: 3,
                encryptionEmployedButNotFipsValidated:
                    true);

        Assert.True(result.IsEligible);

        Assert.Equal(
            "Sc1311PartialEncryptionException",
            result.ReasonCode);
    }

    [Fact]
    public void Level2_ThreePointRequirementWithoutException_IsIneligible()
    {
        var result =
            CmmcPoamRules.EvaluateLevel2(
                assessmentScore: 110,
                requirementKey:
                    "CA.L2-3.12.2",
                determination:
                    "NOT MET",
                deductionPoints: 3);

        Assert.False(result.IsEligible);
    }

    [Fact]
    public void Level3_UsesEnhancedRequirementScoreNotCombined134Score()
    {
        var result =
            CmmcPoamRules.EvaluateLevel3(
                enhancedRequirementScore: 20,
                totalEnhancedRequirements: 24,
                requirementKey:
                    "AC.L3-3.1.2e",
                determination:
                    "NOT MET");

        Assert.True(result.IsEligible);
    }

    [Fact]
    public void Level3_ExplicitlyProhibitedRequirement_IsIneligible()
    {
        var result =
            CmmcPoamRules.EvaluateLevel3(
                enhancedRequirementScore: 24,
                totalEnhancedRequirements: 24,
                requirementKey:
                    "IR.L3-3.6.1e",
                determination:
                    "NOT MET");

        Assert.False(result.IsEligible);
    }

    [Fact]
    public void CloseoutDeadline_IsOneHundredEightyDaysFromConditionalStatus()
    {
        var statusDate =
            new DateTime(
                2026,
                1,
                1,
                0,
                0,
                0,
                DateTimeKind.Utc);

        var due =
            CmmcPoamRules
                .CalculateCloseoutDueAtUtc(
                    statusDate);

        Assert.Equal(
            statusDate.AddDays(180),
            due);
    }
}