namespace Arty.Api.Tests;

public sealed class AssessmentLandingContractTests
{
    [Fact]
    public void LandingEndpoint_UsesTargetBoundaryAndAssessmentPermission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentLandingEndpoints.cs");

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Assessment.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments/landing",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LandingQuery_IsServerSideAndPaged()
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
            ".CountAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Skip(offset)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Take(request.PageSize)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentServiceAgreement",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentInScopeTechnology",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LandingPresentation_NormalizesFinalizedToCompleted()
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
            "CompletedStatus",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.Status == \"Finalized\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "NormalizeStatus(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_MapsAssessmentLandingEndpoint()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "app.MapAssessmentLandingEndpoints();",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LandingProjection_ExposesVisualReconciliationFields()
    {
        var models =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Assessments",
                "AssessmentLandingModels.cs");

        Assert.Contains(
            "string? Description",
            models,
            StringComparison.Ordinal);

        Assert.Contains(
            "string AssessmentType",
            models,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentLandingReadinessCounts",
            models,
            StringComparison.Ordinal);

        Assert.Contains(
            "PrimaryAssignedResources",
            models,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LandingProjection_DerivesReadinessAndPrimaryResources()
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
            "AssessmentFrameworkNodes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuildReadinessBreakdown",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentResourceAssignment",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "assignment.IsPrimary",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResourceRoleDefinition",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void LandingEndpoint_ResolvesCanonicalResourceDisplayNames()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentLandingEndpoints.cs");

        Assert.Contains(
            "ArtyDbContext controlDb",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "controlDb.Users",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "user.DisplayName",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PrimaryAssignedResources",
            source,
            StringComparison.Ordinal);
    }
    private static string ReadRepositoryFile(
        params string[] pathParts)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    pathParts)
                .ToArray()));
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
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
                        "tests"))
            )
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