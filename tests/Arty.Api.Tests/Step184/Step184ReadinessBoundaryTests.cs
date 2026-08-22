namespace Arty.Api.Tests.Step184;

public sealed class Step184ReadinessBoundaryTests
{
    [Fact]
    public void Resolver_uses_materialized_assessment_requirement()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Readiness",
                "ReadinessInputResolver.cs");

        Assert.Contains(
            "AssessmentArtifactRequirement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CurrentFinalizedVersionId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ManagedDocument",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentSystemSecurityPlan",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Resolver_does_not_dereference_provider_methodology()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Readiness",
                "ReadinessInputResolver.cs");

        foreach (
            var forbidden
            in new[]
            {
                ".Definition",
                ".DefinitionVersion",
                "ArtimationDefinition",
                "RecipeJson",
                "DraftRecipeJson",
                "Selector",
                "QueryText",
                "ClientSecret",
                "AccessToken",
                "RefreshToken"
            })
        {
            Assert.DoesNotContain(
                forbidden,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void V1_is_preserved_and_v2_is_explicit()
    {
        var source =
            ReadSource(
                "shared",
                "Arty.Application",
                "Readiness",
                "ReadinessRules.cs");

        Assert.Contains(
            "ARTY-READINESS-V1",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY-READINESS-V2",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentReadinessCalculatorV2",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Finalized_assessment_recalculation_fails_closed()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Readiness",
                "ReadinessTenantService.cs");

        Assert.Contains(
            "readiness.assessment.finalized",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "cannot be recalculated from current mutable readiness inputs",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Readiness_projection_is_documented_as_derived()
    {
        var source =
            ReadSource(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Readiness",
                "ReadinessTenantService.cs");

        Assert.Contains(
            "Compatibility/query projection only.",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "InputFingerprint",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadSource(
        params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(segments)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "shared")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}