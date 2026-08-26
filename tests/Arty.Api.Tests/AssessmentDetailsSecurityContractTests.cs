using Xunit;

namespace Arty.Api.Tests;

public sealed class
    AssessmentDetailsSecurityContractTests
{
    [Fact]
    public void
        TargetOrganizationFilter_ValidatesContextAndTargetBeforeNext()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Authorization",
                "TargetOrganizationEndpointConventionExtensions.cs");

        var contextIndex =
            source.IndexOf(
                "GetCurrentAsync",
                StringComparison.Ordinal);

        var targetIndex =
            source.IndexOf(
                "current.TargetOrganizationId",
                StringComparison.Ordinal);

        var nextIndex =
            source.IndexOf(
                "return await next",
                StringComparison.Ordinal);

        Assert.True(
            contextIndex >= 0);

        Assert.True(
            targetIndex >
            contextIndex);

        Assert.True(
            nextIndex >
            targetIndex);
    }

    [Fact]
    public void
        AssessmentsRouteGroup_EnforcesTargetBoundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "AssessmentsEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/assessments",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        WorkManagementRouteGroup_EnforcesTargetBoundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "WorkManagementEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/work",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        PrimaryResourceMutation_IsPermissionedAuditedAndConcurrent()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementTenantService.cs");

        var contracts =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "WorkManagement",
                "WorkManagementContracts.cs");

        var endpoints =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "WorkManagementEndpoints.cs");

        Assert.Contains(
            "SetAssessmentResourcePrimaryRequest",
            contracts,
            StringComparison.Ordinal);

        Assert.Contains(
            "SetAssessmentResourcePrimaryAsync",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireConcurrency",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResourcePrimaryDesignationChanged",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "/assessment-resource-assignments/{assignmentId:guid}/primary",
            endpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.Assign",
            endpoints,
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
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                File.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps",
                        "arty-api",
                        "Arty.Api.csproj")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}
