using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Technologies;

public sealed class TechnologyRegistryEndpointContractTests
{
    [Theory]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/technologies", "technology.view")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/baseline/synchronize", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/taxonomy", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/versions", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/versions/{versionId:guid}/publish", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/versions/{versionId:guid}/offerings", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/versions/{versionId:guid}/connector-capabilities", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/versions/{versionId:guid}/mappings", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/archive", "technology.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/{technologyId:guid}/restore", "technology.manage")]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/technologies/assessments/{assessmentId:guid}", "assessment.view")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/technologies/assessments/{assessmentId:guid}", "assessment.manage")]
    public void Endpoint_RequiresExpectedPermission(
        string method,
        string route,
        string permission)
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ = factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<EndpointDataSource>();

        var matches =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        string.Equals(
                            endpoint.RoutePattern.RawText?
                                .TrimEnd('/'),
                            route.TrimEnd('/'),
                            StringComparison.Ordinal))
                .Where(
                    endpoint =>
                        endpoint.Metadata
                            .GetMetadata<IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                method,
                                StringComparer.Ordinal) ==
                            true)
                .ToArray();

        Assert.Single(matches);

        var authorization =
            matches[0]
                .Metadata
                .GetOrderedMetadata<IAuthorizeData>();

        Assert.Contains(
            authorization,
            x =>
                string.Equals(
                    x.Policy,
                    permission,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void TechnologyRoutes_AreOrganizationScoped()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ = factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<EndpointDataSource>();

        var routes =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    x =>
                        x.RoutePattern.RawText?
                                .StartsWith(
                                    "/api/organizations/{organizationId:guid}/technologies",
                                    StringComparison.Ordinal) ==
                            true)
                .ToArray();

        Assert.NotEmpty(routes);

        Assert.All(
            routes,
            endpoint =>
                Assert.StartsWith(
                    "/api/organizations/{organizationId:guid}/technologies",
                    endpoint.RoutePattern.RawText!,
                    StringComparison.Ordinal));
    }
}