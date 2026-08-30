namespace Arty.Api.Tests;

public sealed class
    AssessmentWorkspacePreparationProjectionContractTests
{
    [Fact]
    public void
        WorkspaceRequirementSummary_UsesCanonicalPreparationState()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentWorkspaceTenantService.cs");

        Assert.Contains(
            "AssessmentObjectiveOperationalState",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PreparationStatuses",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentObjectiveOperationalRules",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsPreparationComplete(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsPreparationHierarchyComplete(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "completedObjectiveIds.Count",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        WorkspaceRequirementSummary_DoesNotUseFinalDeterminationForPreparationCompletion()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentWorkspaceTenantService.cs");

        var start =
            source.IndexOf(
                "private static AssessmentWorkspaceRequirementSummary",
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                "private static bool IsNodeType(",
                start,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        Assert.True(
            end > start);

        var projection =
            source.Substring(
                start,
                end - start);

        Assert.DoesNotContain(
            ".Determination",
            projection,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "WorkflowState",
            projection,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] pathParts)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (
            current is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        current.FullName
                    }
                    .Concat(
                        pathParts)
                    .ToArray());

            if (
                File.Exists(
                    candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            string.Join(
                Path.DirectorySeparatorChar,
                pathParts));
    }
}