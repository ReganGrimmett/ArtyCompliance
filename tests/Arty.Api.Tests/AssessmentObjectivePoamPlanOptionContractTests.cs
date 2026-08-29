using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentObjectivePoamPlanOptionContractTests
{
    [Fact]
    public void Projection_exposes_plan_concurrency()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentObjectiveConnectedExpansionContracts.cs");

        Assert.Contains(
            "AssessmentObjectivePoamPlanOptionResult",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid ConcurrencyToken",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Service_projects_canonical_plan_token()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionObjectivePoamPlanTenantService.cs");

        Assert.Contains(
            "GetObjectivePoamPlanOptionsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "plan.ConcurrencyToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireObjectiveContextAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Endpoint_is_read_only_and_permission_protected()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentExecutionObjectiveConnectedEndpoints.cs");

        Assert.Contains(
            "/objective/poam/plans",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetObjectivePoamPlanOptionsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            source,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] parts)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(parts)
                .ToArray()));
    }

    private static string
        FindRepositoryRoot()
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        current.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj"))
            )
            {
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new
            DirectoryNotFoundException(
                "Repository root was not found.");
    }
}