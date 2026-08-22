using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Step182;

public sealed class Step182DeploymentEndpointContractTests
{
    [Theory]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/deployment/profile",
        "deployment.view")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/deployment/storage-bindings",
        "deployment.view")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/deployment/storage-bindings",
        "storage.manage")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/deployment/storage-bindings/{bindingId:guid}/validate",
        "storage.manage")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/deployment/storage-bindings/{bindingId:guid}/disable",
        "storage.manage")]
    public void Endpoint_requires_expected_permission(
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
                            candidate.RoutePattern.RawText?
                                .TrimEnd('/'),
                            route.TrimEnd('/'),
                            StringComparison.Ordinal) &&
                        candidate.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods.Contains(
                                method,
                                StringComparer.OrdinalIgnoreCase) ==
                            true);

        var policies =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>()
                .Select(
                    value =>
                        value.Policy)
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .ToArray();

        Assert.Contains(
            permission,
            policies);
    }

    [Fact]
    public void Step182_permissions_are_canonical()
    {
        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Deployment.View));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Deployment.Manage));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Storage.Manage));
    }
}