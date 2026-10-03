namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationHumanReviewEndpointContractTests
{
    [Fact]
    public void Routes_apply_canonical_target_boundary_and_are_mapped()
    {
        var endpoint = ReadRepositoryFile(
            "apps", "arty-api", "Endpoints", "ArtimationHumanReviewEndpoints.cs");
        var program = ReadRepositoryFile(
            "apps", "arty-api", "Program.cs");

        Assert.Contains(
            "STEP241D5EF_GOVERNED_HUMAN_REVIEW_API",
            endpoint,
            StringComparison.Ordinal);
        Assert.Contains(
            ".EnforceTargetOrganizationBoundary();",
            endpoint,
            StringComparison.Ordinal);
        Assert.Contains(
            "MapArtimationHumanReviewEndpoints(app);",
            program,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Read_routes_require_human_review_view_permission()
    {
        var source = Source();
        Assert.True(
            Count(source, "ArtyPermissions.Artimation.HumanReview.View") >= 2);
    }

    [Fact]
    public void Continue_route_requires_continue_permission()
    {
        var source = Source();
        Assert.Contains(
            "ArtyPermissions.Artimation.HumanReview.Continue",
            source,
            StringComparison.Ordinal);
        Assert.Contains(
            "ArtimationHumanReviewDecisionKinds.Continue",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Reject_route_requires_reject_permission()
    {
        var source = Source();
        Assert.Contains(
            "ArtyPermissions.Artimation.HumanReview.Reject",
            source,
            StringComparison.Ordinal);
        Assert.Contains(
            "ArtimationHumanReviewDecisionKinds.Reject",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Cancel_route_requires_runs_cancel_permission()
    {
        var source = Source();
        Assert.Contains(
            "ArtyPermissions.Artimation.Runs.Cancel",
            source,
            StringComparison.Ordinal);
        Assert.Contains(
            "ArtimationHumanReviewDecisionKinds.Cancel",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Decision_body_cannot_choose_the_disposition_or_actor()
    {
        var source = Source();
        var requestStart = source.IndexOf(
            "public sealed record HumanReviewDecisionRequest(",
            StringComparison.Ordinal);

        Assert.True(requestStart >= 0);

        var parameterStart = source.IndexOf(
            '(',
            requestStart);

        Assert.True(parameterStart >= 0);

        var requestEnd = source.IndexOf(
            ");",
            parameterStart,
            StringComparison.Ordinal);

        Assert.True(requestEnd > parameterStart);

        var request =
            source[(parameterStart + 1)..requestEnd];

        Assert.DoesNotContain(
            "Decision",
            request,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Actor",
            request,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Permission",
            request,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Idempotent_replay_does_not_emit_duplicate_mutation_audit()
    {
        var source = Source();
        Assert.Contains(
            "if (!result.Replayed)",
            source,
            StringComparison.Ordinal);
    }

    private static string Source() =>
        ReadRepositoryFile(
            "apps", "arty-api", "Endpoints", "ArtimationHumanReviewEndpoints.cs");

    private static int Count(string source, string value)
    {
        var count = 0;
        var start = 0;
        while ((start = source.IndexOf(value, start, StringComparison.Ordinal)) >= 0)
        {
            count++;
            start += value.Length;
        }
        return count;
    }

    private static string ReadRepositoryFile(params string[] segments)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ArtyCompliance.sln")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[] { directory.FullName }
                            .Concat(segments)
                            .ToArray()));
            }
            directory = directory.Parent;
        }
        throw new InvalidOperationException("Repository root was not found.");
    }
}