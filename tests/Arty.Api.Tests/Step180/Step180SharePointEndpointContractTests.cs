using Arty.Api.Data.Tenant.Integrations.SharePoint;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Api.Services.Secrets;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Step180;

public sealed class
    Step180SharePointEndpointContractTests
{
    private const string Prefix =
        "/api/organizations/{organizationId:guid}/integrations/sharepoint/connections/{connectionId:guid}/versions/{connectionVersionId:guid}";

    [Fact]
    public void Profile_requires_integration_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/profile",
            ArtyPermissions.Integration.View);
    }

    [Fact]
    public void Item_requires_integration_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/items/{itemId}",
            ArtyPermissions.Integration.View);
    }

    [Fact]
    public void Children_requires_integration_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/items/{itemId}/children",
            ArtyPermissions.Integration.View);
    }

    [Fact]
    public void Sharepoint_services_are_registered()
    {
        using var factory =
            new WebApplicationFactory<Program>();

        _ =
            factory.CreateClient();

        using var scope =
            factory.Services.CreateScope();

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    ISecretReferenceResolver>());

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    ISharePointAccessTokenProvider>());

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    SharePointGraphClient>());

        Assert.NotNull(
            scope.ServiceProvider
                .GetService<
                    SharePointIntegrationTenantService>());
    }

    private static void AssertProtected(
        string method,
        string route,
        string permission)
    {
        using var factory =
            new WebApplicationFactory<Program>();

        _ =
            factory.CreateClient();

        var dataSource =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var endpoint =
            dataSource.Endpoints
                .OfType<RouteEndpoint>()
                .Single(
                    candidate =>
                        string.Equals(
                            candidate.RoutePattern
                                .RawText,
                            route,
                            StringComparison.Ordinal) &&
                        candidate.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                method,
                                StringComparer
                                    .OrdinalIgnoreCase) ==
                            true);

        var policies =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>()
                .Select(
                    metadata =>
                        metadata.Policy)
                .Where(
                    policy =>
                        !string.IsNullOrWhiteSpace(
                            policy))
                .ToArray();

        Assert.Contains(
            permission,
            policies);
    }
}