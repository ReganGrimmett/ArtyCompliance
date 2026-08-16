using Arty.Application.Artifacts;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactApplicabilityCatalogTests
{
    [Fact]
    public void BuiltInTechnologies_AreExactlyAuthoritativeSet()
    {
        var actual =
            BuiltInInScopeTechnologies.All
                .Select(x => x.DisplayName)
                .ToArray();

        var expected =
            new[]
            {
                "Windows - Intune",
                "Windows - AVD",
                "macOS",
                "Linux",
                "Mobile - iOS",
                "Mobile - Android",
                "Mobile - iPad"
            };

        Assert.Equal(
            expected,
            actual);
    }

    [Fact]
    public void BuiltInTechnologies_HaveUniqueStableIdentity()
    {
        var values =
            BuiltInInScopeTechnologies.All;

        Assert.Equal(
            values.Count,
            values.Select(x => x.Id)
                .Distinct()
                .Count());

        Assert.Equal(
            values.Count,
            values.Select(x => x.StableKey)
                .Distinct(
                    StringComparer.Ordinal)
                .Count());
    }

    [Fact]
    public void ApplicabilityModes_AreExplicit()
    {
        Assert.Equal(
            2,
            ArtifactApplicabilityModes.All.Count);

        Assert.Contains(
            ArtifactApplicabilityModes.Unrestricted,
            ArtifactApplicabilityModes.All);

        Assert.Contains(
            ArtifactApplicabilityModes.Restricted,
            ArtifactApplicabilityModes.All);
    }
}