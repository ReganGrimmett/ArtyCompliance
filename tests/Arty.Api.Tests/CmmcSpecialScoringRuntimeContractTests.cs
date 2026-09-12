using Arty.Api.Data.Tenant.Execution;

namespace Arty.Api.Tests.Frameworks;

public sealed class CmmcSpecialScoringRuntimeContractTests
{
    private static string RepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "ArtyCompliance.sln")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Unable to locate ArtyCompliance repository root.");
    }

    private static string ReadRepositoryFile(
        string relativePath) =>
        File.ReadAllText(
            Path.Combine(
                RepositoryRoot(),
                relativePath.Replace(
                    '/',
                    Path.DirectorySeparatorChar)));

    [Fact]
    public void Special_scoring_request_preserves_both_concurrency_boundaries()
    {
        var type =
            typeof(
                UpdateAssessmentExecutionSpecialScoringStateRequest);

        Assert.NotNull(
            type.GetProperty(
                "ExpectedAssessmentConcurrencyToken"));

        Assert.NotNull(
            type.GetProperty(
                "ExpectedExecutionConcurrencyToken"));

        Assert.NotNull(
            type.GetProperty(
                "SpecialScoringState"));
    }

    [Fact]
    public void Special_scoring_endpoint_requires_determination_permission()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Endpoints/AssessmentExecutionEndpoints.cs");

        var route =
            "/nodes/{assessmentNodeId:guid}/special-scoring-state";

        var routeIndex =
            source.IndexOf(
                route,
                StringComparison.Ordinal);

        Assert.True(
            routeIndex >= 0);

        var window =
            source.Substring(
                routeIndex,
                Math.Min(
                    2800,
                    source.Length -
                        routeIndex));

        Assert.Contains(
            "UpdateSpecialScoringStateAsync",
            window,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentExecution.Determine",
            window,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Cmmc_runtime_scoring_uses_policy_outside_generic_engine()
    {
        var execution =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Execution/AssessmentExecutionTenantService.cs");

        var cmmc =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Execution/AssessmentExecutionTenantService.CmmcScoring.cs");

        var generic =
            ReadRepositoryFile(
                "shared/Arty.Application/Frameworks/FrameworkScoringEngine.cs");

        Assert.Contains(
            "PrepareCmmcLevel2RuntimeScoringAsync",
            execution,
            StringComparison.Ordinal);

        Assert.Contains(
            "EvaluateAssessmentCompletion",
            execution,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveRequirement",
            cmmc,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CmmcLevel2",
            generic,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Execution_history_snapshot_includes_special_scoring_state()
    {
        var source =
            ReadRepositoryFile(
                "apps/arty-api/Data/Tenant/Execution/AssessmentExecutionTenantService.cs");

        var definition =
            source.IndexOf(
                "private static string SerializeNodeState",
                StringComparison.Ordinal);

        Assert.True(
            definition >= 0);

        var special =
            source.IndexOf(
                "SpecialScoringState =",
                definition,
                StringComparison.Ordinal);

        var concurrency =
            source.IndexOf(
                "ExecutionConcurrencyToken =",
                definition,
                StringComparison.Ordinal);

        Assert.True(
            special > definition);

        Assert.True(
            concurrency > special);
    }
}