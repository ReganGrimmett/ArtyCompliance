using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRuntimePlanWiringContractTests
{
    [Fact]
    public void Published_descriptor_transports_executable_plan_without_changing_constructor()
    {
        var source =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "Artimation",
                "ArtimationGovernanceModels.cs");

        Assert.Contains(
            "ExecutablePlanSchemaVersion",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExecutablePlanJson",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExecutablePlanFingerprint",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "WorkflowCompatibilityMode",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Target_binding_and_job_snapshot_the_compiled_plan()
    {
        var binding =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationExecutionBindingTenantService.cs");

        var job =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationJobTenantService.cs");

        Assert.Contains(
            "RequireExecutablePlan",
            binding,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExecutablePlanFingerprint =",
            binding,
            StringComparison.Ordinal);

        Assert.Contains(
            "artimation.job.plan.required",
            job,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtimationJobNodeStates.Add",
            job,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Dispatch_lease_carries_target_owned_plan_snapshot()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationDispatcherTenantService.cs");

        Assert.Contains(
            "ExecutablePlanJson",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "job.ExecutablePlanFingerprint",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ArtimationRecipeTenantService",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Historical_recipe_descriptor_resolves_plan_without_persisting_backfill()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationRecipeTenantService.cs");

        Assert.Contains(
            "ResolveExecutablePlan",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "if (!hasAnyPersistedPlan)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtimationWorkflowCompiler.Compile",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "version.ExecutablePlanJson =",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] relativePath)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(relativePath)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}