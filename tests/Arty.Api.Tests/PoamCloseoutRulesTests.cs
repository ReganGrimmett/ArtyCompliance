using Arty.Application.Poam;

namespace Arty.Api.Tests.Poam;

public sealed class PoamCloseoutRulesTests
{
    [Theory]
    [InlineData(
        CmmcAssessmentTrackKeys.Level2Self,
        CmmcCloseoutAuthorityKinds.OrganizationSelfAssessment)]
    [InlineData(
        CmmcAssessmentTrackKeys.Level2Certification,
        CmmcCloseoutAuthorityKinds.C3Pao)]
    [InlineData(
        CmmcAssessmentTrackKeys.Level3Certification,
        CmmcCloseoutAuthorityKinds.DcmaDibcac)]
    public void ExpectedAuthority_IsAccepted(
        string track,
        string authority)
    {
        var result =
            CmmcCloseoutRules.ValidateAuthority(
                track,
                authority);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(
        CmmcAssessmentTrackKeys.Level2Self,
        CmmcCloseoutAuthorityKinds.C3Pao)]
    [InlineData(
        CmmcAssessmentTrackKeys.Level2Certification,
        CmmcCloseoutAuthorityKinds.OrganizationSelfAssessment)]
    [InlineData(
        CmmcAssessmentTrackKeys.Level3Certification,
        CmmcCloseoutAuthorityKinds.C3Pao)]
    public void IncorrectAuthority_IsRejected(
        string track,
        string authority)
    {
        var result =
            CmmcCloseoutRules.ValidateAuthority(
                track,
                authority);

        Assert.False(result.IsValid);

        Assert.Equal(
            "IncorrectCloseoutAuthority",
            result.ReasonCode);
    }

    [Fact]
    public void UnknownAssessmentTrack_FailsClosed()
    {
        var result =
            CmmcCloseoutRules.ValidateAuthority(
                "Unknown",
                CmmcCloseoutAuthorityKinds.C3Pao);

        Assert.False(result.IsValid);

        Assert.Equal(
            "UnsupportedAssessmentTrack",
            result.ReasonCode);
    }
}