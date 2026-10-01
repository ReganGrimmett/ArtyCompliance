namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationEndpointAuthorityContractTests
{
    // STEP241C1_ENDPOINT_AUTHORITY_CONTRACT

    [Fact]
    public void Job_routes_apply_canonical_target_boundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtimationJobEndpoints.cs");

        Assert.Contains(
            "STEP241C1_CANONICAL_TARGET_BOUNDARY",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary();",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtimationRequestActorResolver.Require",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Evidence_routes_apply_canonical_target_boundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtimationEvidenceEndpoints.cs");

        Assert.Contains(
            "STEP241C1_CANONICAL_TARGET_BOUNDARY",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary();",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "resolver.CreateAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Job_actor_conversion_has_no_missing_actor_fallback()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ArtimationJobEndpoints.cs");

        Assert.DoesNotContain(
            "current.ActorOrganizationId ??",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "private static ArtimationActorContext ToActor(",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln"))
            )
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(
                            segments)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}