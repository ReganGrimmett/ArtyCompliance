using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Step181;

public sealed class
    Step181ProviderOperationsEndpointContractTests
{
    [Theory]
    [InlineData(
        "GET",
        "/api/provider-operations/organizations/{organizationId:guid}/authority",
        "provider.operations.view")]
    [InlineData(
        "GET",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/transitions",
        "provider.operations.view")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/instances",
        "provider.operations.manage")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/replicas/{replicaInstanceId:guid}/checkpoints",
        "replica.manage")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/transitions",
        "authority.transfer")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/transitions/{transitionId:guid}/validate",
        "authority.transfer")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/transitions/{transitionId:guid}/commit",
        "authority.transfer")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/transitions/{transitionId:guid}/cancel",
        "authority.transfer")]
    [InlineData(
        "POST",
        "/api/provider-operations/organizations/{organizationId:guid}/authority/transitions/{transitionId:guid}/reconcile",
        "replica.reconcile")]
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
    public void Step181_permissions_are_canonical()
    {
        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.ProviderOperations.View));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.ProviderOperations.Manage));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Authority.Transfer));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Replica.Manage));

        Assert.True(
            ArtyPermissions.IsDefined(
                ArtyPermissions.Replica.Reconcile));
    }
}