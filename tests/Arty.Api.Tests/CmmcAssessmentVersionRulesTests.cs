using Arty.Application.Frameworks;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcAssessmentVersionRulesTests
{
    [Fact]
    public void CurrentAuthoritativeCmmcVersion_IsAllowed()
    {
        var current =
            Guid.NewGuid();

        Assert.True(
            CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    FrameworkLayers.Authoritative,
                    CmmcPolicyProfiles
                        .Cmmc32Cfr170V1,
                    current,
                    current));
    }

    [Fact]
    public void SupersededAuthoritativeCmmcVersion_IsRejected()
    {
        Assert.False(
            CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    FrameworkLayers.Authoritative,
                    CmmcPolicyProfiles
                        .Cmmc32Cfr170V1,
                    Guid.NewGuid(),
                    Guid.NewGuid()));
    }

    [Fact]
    public void AuthoritativeCmmcWithoutCurrentVersion_FailsClosed()
    {
        Assert.False(
            CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    FrameworkLayers.Authoritative,
                    CmmcPolicyProfiles
                        .Cmmc32Cfr170V1,
                    null,
                    Guid.NewGuid()));
    }

    [Fact]
    public void OrganizationFramework_CanUseExplicitPublishedVersion()
    {
        Assert.True(
            CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    FrameworkLayers
                        .OrganizationConfiguration,
                    CmmcPolicyProfiles
                        .Cmmc32Cfr170V1,
                    Guid.NewGuid(),
                    Guid.NewGuid()));
    }

    [Fact]
    public void NonCmmcAuthoritativeFramework_IsNotSubjectToCmmcRule()
    {
        Assert.True(
            CmmcAssessmentVersionRules
                .CanCreateAgainstVersion(
                    FrameworkLayers.Authoritative,
                    "OTHER-POLICY",
                    Guid.NewGuid(),
                    Guid.NewGuid()));
    }
}