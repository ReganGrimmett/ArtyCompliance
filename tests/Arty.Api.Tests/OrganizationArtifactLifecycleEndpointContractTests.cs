using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactLifecycleEndpointContractTests
{
    [Theory]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}",
        "artifact.upload")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/archive",
        "artifact.upload")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/restore",
        "artifact.upload")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/delete",
        "artifact.governance.manage")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/restore-deleted",
        "artifact.governance.manage")]
    public void
        LifecycleEndpoint_RequiresExpectedPermission(
            string method,
            string route,
            string permission)
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var matches =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        string.Equals(
                            endpoint.RoutePattern
                                .RawText?
                                .TrimEnd('/'),
                            route.TrimEnd('/'),
                            StringComparison.Ordinal))
                .Where(
                    endpoint =>
                        endpoint.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                method,
                                StringComparer.Ordinal) ==
                            true)
                .ToArray();

        Assert.Single(
            matches);

        var authorization =
            matches[0]
                .Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>();

        Assert.Contains(
            authorization,
            value =>
                string.Equals(
                    value.Policy,
                    permission,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void
        DeletedLibraryViewRequiresGovernanceCheck()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "includeDeleted",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GovernanceManage",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.HasPermission",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadEndpointSource()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Endpoints",
                    "OrganizationArtifactLibraryEndpoints.cs");

            if (File.Exists(path))
            {
                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
