using Arty.Application.Frameworks;
using Xunit;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcLevel2ScoringPolicyTests
{
    [Fact]
    public void Ordinary_not_met_uses_configured_deduction()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                "AC.L2-3.1.3",
                FrameworkDeterminations.NotMet,
                1);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(1, result.DeductionPoints);
        Assert.Equal<decimal?>(-1m, result.ScoreDelta);
        Assert.Equal(
            CmmcLevel2ScoringReasonCodes.OrdinaryRequirement,
            result.ReasonCode);
    }

    [Fact]
    public void Ordinary_met_has_zero_deduction()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                "AC.L2-3.1.1",
                FrameworkDeterminations.Met,
                5);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(0, result.DeductionPoints);
        Assert.Equal<decimal?>(0m, result.ScoreDelta);
    }

    [Fact]
    public void Not_applicable_is_equivalent_to_met_for_scoring()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                "SC.L2-3.13.5",
                FrameworkDeterminations.NotApplicable,
                5);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(0, result.DeductionPoints);
        Assert.Equal<decimal?>(0m, result.ScoreDelta);
    }

    [Fact]
    public void Needs_evidence_is_unresolved()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                "AC.L2-3.1.3",
                FrameworkDeterminations.NeedsEvidence,
                1);

        Assert.False(result.IsResolved);
        Assert.Null(result.DeductionPoints);
        Assert.Null(result.ScoreDelta);
    }

    [Fact]
    public void Mfa_partial_implementation_deducts_three()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                CmmcLevel2ScoringPolicy.MfaRequirementCode,
                FrameworkDeterminations.NotMet,
                5,
                CmmcLevel2SpecialImplementationStates
                    .MfaRemoteAndPrivilegedOnly);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(3, result.DeductionPoints);
        Assert.Equal<decimal?>(-3m, result.ScoreDelta);
    }

    [Fact]
    public void Mfa_not_implemented_deducts_five()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                CmmcLevel2ScoringPolicy.MfaRequirementCode,
                FrameworkDeterminations.NotMet,
                5,
                CmmcLevel2SpecialImplementationStates
                    .MfaNotImplementedForAnyUsers);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(5, result.DeductionPoints);
        Assert.Equal<decimal?>(-5m, result.ScoreDelta);
    }

    [Fact]
    public void Mfa_missing_special_state_is_unresolved()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                CmmcLevel2ScoringPolicy.MfaRequirementCode,
                FrameworkDeterminations.NotMet,
                5);

        Assert.False(result.IsResolved);
        Assert.Null(result.DeductionPoints);
        Assert.Null(result.ScoreDelta);
        Assert.Equal(
            CmmcLevel2ScoringReasonCodes.SpecialStateRequired,
            result.ReasonCode);
    }

    [Fact]
    public void Non_fips_encryption_deducts_three()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                CmmcLevel2ScoringPolicy.EncryptionRequirementCode,
                FrameworkDeterminations.NotMet,
                5,
                CmmcLevel2SpecialImplementationStates
                    .EncryptionEmployedButNotFipsValidated);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(3, result.DeductionPoints);
        Assert.Equal<decimal?>(-3m, result.ScoreDelta);
    }

    [Fact]
    public void Encryption_not_employed_deducts_five()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                CmmcLevel2ScoringPolicy.EncryptionRequirementCode,
                FrameworkDeterminations.NotMet,
                5,
                CmmcLevel2SpecialImplementationStates
                    .EncryptionNotEmployed);

        Assert.True(result.IsResolved);
        Assert.Equal<int?>(5, result.DeductionPoints);
        Assert.Equal<decimal?>(-5m, result.ScoreDelta);
    }

    [Fact]
    public void Encryption_missing_special_state_is_unresolved()
    {
        var result =
            CmmcLevel2ScoringPolicy.ResolveRequirement(
                CmmcLevel2ScoringPolicy.EncryptionRequirementCode,
                FrameworkDeterminations.NotMet,
                5);

        Assert.False(result.IsResolved);
        Assert.Null(result.DeductionPoints);
        Assert.Null(result.ScoreDelta);
    }

    [Fact]
    public void Invalid_special_state_fails_closed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                CmmcLevel2ScoringPolicy.ResolveRequirement(
                    CmmcLevel2ScoringPolicy.MfaRequirementCode,
                    FrameworkDeterminations.NotMet,
                    5,
                    "UnknownState"));
    }

    [Fact]
    public void Special_controls_must_retain_five_point_baseline()
    {
        Assert.Throws<InvalidOperationException>(
            () =>
                CmmcLevel2ScoringPolicy.ResolveRequirement(
                    CmmcLevel2ScoringPolicy.EncryptionRequirementCode,
                    FrameworkDeterminations.NotMet,
                    3,
                    CmmcLevel2SpecialImplementationStates
                        .EncryptionEmployedButNotFipsValidated));
    }

    [Fact]
    public void Baseline_special_scoring_kinds_are_canonical()
    {
        Assert.Equal(
            CmmcLevel2SpecialScoringKinds.MfaPartial3Or5,
            CmmcLevel2ScoringPolicy.GetExpectedSpecialScoringKind(
                CmmcLevel2ScoringPolicy.MfaRequirementCode));

        Assert.Equal(
            CmmcLevel2SpecialScoringKinds.EncryptionPartial3Or5,
            CmmcLevel2ScoringPolicy.GetExpectedSpecialScoringKind(
                CmmcLevel2ScoringPolicy.EncryptionRequirementCode));

        Assert.Null(
            CmmcLevel2ScoringPolicy.GetExpectedSpecialScoringKind(
                "AC.L2-3.1.3"));

        CmmcLevel2ScoringPolicy.ValidateBaselineSpecialScoring(
            CmmcLevel2ScoringPolicy.MfaRequirementCode,
            CmmcLevel2SpecialScoringKinds.MfaPartial3Or5);

        Assert.Throws<InvalidOperationException>(
            () =>
                CmmcLevel2ScoringPolicy
                    .ValidateBaselineSpecialScoring(
                        CmmcLevel2ScoringPolicy.MfaRequirementCode,
                        CmmcLevel2SpecialScoringKinds
                            .EncryptionPartial3Or5));
    }

    [Fact]
    public void Ssp_must_be_met_for_assessment_completion()
    {
        var blocked =
            CmmcLevel2ScoringPolicy
                .EvaluateAssessmentCompletion(
                    true,
                    true,
                    FrameworkDeterminations.NotMet);

        Assert.False(blocked.IsComplete);
        Assert.Equal(
            CmmcLevel2ScoringPolicy.SspRequirementCode,
            blocked.BlockingRequirementCode);
        Assert.Equal(
            CmmcLevel2ScoringReasonCodes.SspPrerequisiteNotMet,
            blocked.ReasonCode);

        var complete =
            CmmcLevel2ScoringPolicy
                .EvaluateAssessmentCompletion(
                    true,
                    true,
                    FrameworkDeterminations.Met);

        Assert.True(complete.IsComplete);
        Assert.Null(complete.BlockingRequirementCode);
    }

    [Fact]
    public void Generic_or_special_incompleteness_blocks_completion()
    {
        var genericIncomplete =
            CmmcLevel2ScoringPolicy
                .EvaluateAssessmentCompletion(
                    false,
                    true,
                    FrameworkDeterminations.Met);

        Assert.False(genericIncomplete.IsComplete);
        Assert.Equal(
            CmmcLevel2ScoringReasonCodes.GenericScoringIncomplete,
            genericIncomplete.ReasonCode);

        var specialIncomplete =
            CmmcLevel2ScoringPolicy
                .EvaluateAssessmentCompletion(
                    true,
                    false,
                    FrameworkDeterminations.Met);

        Assert.False(specialIncomplete.IsComplete);
        Assert.Equal(
            CmmcLevel2ScoringReasonCodes.SpecialScoringUnresolved,
            specialIncomplete.ReasonCode);
    }
}