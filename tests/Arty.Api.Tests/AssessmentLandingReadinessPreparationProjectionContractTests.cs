namespace Arty.Api.Tests;

public sealed class
    AssessmentLandingReadinessPreparationProjectionContractTests
{
    [Fact]
    public void
        LandingReadinessBuilder_UsesCanonicalObjectivePreparation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingReadinessBuilder.cs");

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
            "completedObjectiveIds",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LandingReadinessHierarchy_DoesNotUseFinalDetermination()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingReadinessBuilder.cs");

        var start =
            source.IndexOf(
                "private static bool\n        IsPreparationHierarchyComplete(",
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        var end =
            source.IndexOf(
                "private static bool IsNodeType(",
                start,
                StringComparison.Ordinal);

        Assert.True(
            end > start);

        var readinessLogic =
            source.Substring(
                start,
                end - start);

        Assert.DoesNotContain(
            ".Determination",
            readinessLogic,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "WorkflowState",
            readinessLogic,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LandingService_BulkLoadsCanonicalPreparationForCurrentPage()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingTenantService.cs");

        Assert.Contains(
            "AssessmentObjectiveOperationalState",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PreparationStatuses",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "pageAssessmentIds",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "preparationStatusesByNodeId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentLandingReadinessBuilder.Build(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PreparationProjection_PersistsReadinessPercent()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Execution",
                "AssessmentExecutionPreparationProjectionTenantService.cs");

        Assert.Contains(
            "assessment.ReadinessPercent",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "rollup.ProgressPercent",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        LandingService_DoesNotShadowCanonicalFrameworkProjection()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingTenantService.cs");

        var builder =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingReadinessBuilder.cs");

        Assert.False(
            System.Text.RegularExpressions.Regex.IsMatch(
                service,
                @"private\s+sealed\s+record\s+AssessmentLandingFrameworkNodeProjection\s*\("));

        Assert.True(
            System.Text.RegularExpressions.Regex.IsMatch(
                builder,
                @"internal\s+sealed\s+record\s+AssessmentLandingFrameworkNodeProjection\s*\("));
    }
    [Fact]
    public void
        LandingService_DoesNotShadowCanonicalReadinessBreakdown()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingTenantService.cs");

        var builder =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingReadinessBuilder.cs");

        Assert.False(
            System.Text.RegularExpressions.Regex.IsMatch(
                service,
                @"private\s+sealed\s+record\s+AssessmentLandingReadinessBreakdown\s*\("));

        Assert.True(
            System.Text.RegularExpressions.Regex.IsMatch(
                builder,
                @"internal\s+sealed\s+record\s+AssessmentLandingReadinessBreakdown\s*\("));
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
                    candidate)
            )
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