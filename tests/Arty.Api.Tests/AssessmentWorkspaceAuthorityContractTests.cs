using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests;

public sealed class AssessmentWorkspaceAuthorityContractTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string WorkspaceRoute =
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workspace";

    private readonly WebApplicationFactory<Program> _factory;

    public AssessmentWorkspaceAuthorityContractTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public void WorkspaceRoute_IsRegisteredExactlyOnce()
    {
        var dataSource =
            _factory.Services
                .GetRequiredService<EndpointDataSource>();

        var matches =
            dataSource.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        string.Equals(
                            endpoint.RoutePattern.RawText,
                            WorkspaceRoute,
                            StringComparison.Ordinal))
                .ToArray();

        Assert.Single(
            matches);
    }

    [Fact]
    public void WorkspaceEndpoint_ValidatesTargetBeforeTenantResolution()
    {
        var source =
            File.ReadAllText(
                FindRepositoryFile(
                    "apps/arty-api/Endpoints/AssessmentWorkspaceEndpoints.cs"));

        var contextIndex =
            source.IndexOf(
                "GetCurrentAsync",
                StringComparison.Ordinal);

        var targetIndex =
            source.IndexOf(
                "TargetOrganizationId",
                StringComparison.Ordinal);

        var resolverIndex =
            source.IndexOf(
                "resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            contextIndex >= 0,
            "Current security context validation is missing.");

        Assert.True(
            targetIndex > contextIndex,
            "Target organization validation must follow context resolution.");

        Assert.True(
            resolverIndex > targetIndex,
            "Tenant resolution must occur only after target validation.");
    }

    [Fact]
    public void LegacyWorkspaceEndpointAndService_AreRemoved()
    {
        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Endpoints/AssessmentWorkspaceReadEndpoints.cs"));

        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/Workspace/AssessmentWorkspaceReadService.cs"));
    }

    [Fact]
    public void LegacyWorkspacePersistenceArtifacts_AreRemoved()
    {
        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/TenantDbContext.Workspace.cs"));

        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/WorkspaceModelConfiguration.cs"));

        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/Workspace/AssessmentWorkspaceReadModel.cs"));
    }

    [Fact]
    public void OrphanReportingMetricsPersistenceArtifacts_AreRemoved()
    {
        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/TenantDbContext.ReportingMetrics.cs"));

        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/ReportingMetricsModelConfiguration.cs"));

        Assert.False(
            RepositoryFileExists(
                "apps/arty-api/Data/Tenant/Reporting/MetricsReadModels.cs"));
    }

    private static bool RepositoryFileExists(
        string relativePath)
    {
        return TryFindRepositoryFile(
            relativePath,
            out _);
    }

    private static string FindRepositoryFile(
        string relativePath)
    {
        if (TryFindRepositoryFile(
                relativePath,
                out var path))
        {
            return path;
        }

        throw new FileNotFoundException(
            $"Repository file was not found: {relativePath}");
    }

    private static bool TryFindRepositoryFile(
        string relativePath,
        out string path)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    current.FullName,
                    relativePath.Replace(
                        '/',
                        Path.DirectorySeparatorChar));

            if (File.Exists(
                    candidate))
            {
                path =
                    candidate;

                return true;
            }

            current =
                current.Parent;
        }

        path =
            string.Empty;

        return false;
    }
}
