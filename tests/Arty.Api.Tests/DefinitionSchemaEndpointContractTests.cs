using Arty.Application.Security;
using Arty.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Definitions;

public sealed class
    DefinitionSchemaEndpointContractTests
{
    [Theory]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/definitions/schemas",
        ArtyPermissions.Framework.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/definitions/schemas/{registryId:guid}",
        ArtyPermissions.Framework.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/definitions/schemas/{registryId:guid}/draft",
        ArtyPermissions.Framework.Manage)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/definitions/schemas/{registryId:guid}/versions",
        ArtyPermissions.Framework.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/definitions/schemas/{registryId:guid}/versions/{versionNumber:int}",
        ArtyPermissions.Framework.View)]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/definitions/schemas",
        ArtyPermissions.Framework.Manage)]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/definitions/schemas/{registryId:guid}/draft",
        ArtyPermissions.Framework.Manage)]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/definitions/schemas/{registryId:guid}/publish",
        ArtyPermissions.Framework.Publish)]
    public void Endpoint_RequiresExpectedPermission(
        string expectedMethod,
        string expectedRoute,
        string expectedPermission)
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

        var endpointSource =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var normalizedExpectedRoute =
            expectedRoute.TrimEnd('/');

        var endpoints =
            endpointSource.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    x =>
                        string.Equals(
                            x.RoutePattern.RawText?
                                .TrimEnd('/'),
                            normalizedExpectedRoute,
                            StringComparison.Ordinal))
                .Where(
                    x =>
                        x.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                expectedMethod,
                                StringComparer.Ordinal) ==
                        true)
                .ToArray();

        Assert.Single(
            endpoints);

        var endpoint =
            endpoints[0];

        var methodMetadata =
            endpoint.Metadata
                .GetMetadata<
                    IHttpMethodMetadata>();

        Assert.NotNull(
            methodMetadata);

        Assert.Contains(
            expectedMethod,
            methodMetadata.HttpMethods,
            StringComparer.Ordinal);

        var authorizeData =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>();

        Assert.Contains(
            authorizeData,
            x =>
                string.Equals(
                    x.Policy,
                    expectedPermission,
                    StringComparison.Ordinal));
    }


    [Fact]
    public void DefinitionEndpoints_AreAlwaysTenantScoped()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

        var endpointSource =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var endpoints =
            endpointSource.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    x =>
                        x.RoutePattern.RawText?
                            .Contains(
                                "/definitions/schemas",
                                StringComparison.Ordinal) ==
                        true)
                .ToArray();

        Assert.NotEmpty(
            endpoints);

        Assert.All(
            endpoints,
            endpoint =>
                Assert.StartsWith(
                    "/api/organizations/{organizationId:guid}/",
                    endpoint.RoutePattern.RawText!,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void GenericCustomFieldValueMutationEndpoint_IsNotExposed()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

        var endpointSource =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var exposedGenericValueEndpoint =
            endpointSource.Endpoints
                .OfType<RouteEndpoint>()
                .Any(
                    x =>
                    {
                        var route =
                            x.RoutePattern.RawText;

                        return
                            route is not null &&
                            route.Contains(
                                "/definitions/schemas",
                                StringComparison.Ordinal) &&
                            route.Contains(
                                "/values",
                                StringComparison.Ordinal);
                    });

        Assert.False(
            exposedGenericValueEndpoint);
    }
}