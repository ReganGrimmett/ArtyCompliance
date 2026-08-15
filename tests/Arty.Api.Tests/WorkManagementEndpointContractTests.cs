using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.WorkManagement;

public sealed class WorkManagementEndpointContractTests
{
    public static TheoryData<
        string,
        string,
        string> EndpointCases =>
        new()
        {
            {
                "GET",
                "/api/organizations/{organizationId:guid}/work/resource-roles",
                "work.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/work/resource-roles",
                "work.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/work/assessments/{assessmentId:guid}/resources",
                "work.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/work/assessments/{assessmentId:guid}/resources",
                "work.assign"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/work/items",
                "work.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/work/items",
                "work.create"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}",
                "work.view"
            },
            {
                "PUT",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}",
                "work.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}/workflow",
                "work.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}/assignments",
                "work.assign"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}/links",
                "work.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}/links",
                "work.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/work/items/{workItemId:guid}/history",
                "work.view"
            }
        };

    [Theory]
    [MemberData(
        nameof(EndpointCases))]
    public void Endpoint_RequiresExpectedPermission(
        string method,
        string route,
        string permission)
    {
        using var factory =
            new WebApplicationFactory<Program>();

        _ = factory.CreateClient();

        var endpoints =
            factory.Services
                .GetServices<EndpointDataSource>()
                .SelectMany(x => x.Endpoints)
                .OfType<RouteEndpoint>();

        var endpoint =
            Assert.Single(
                endpoints,
                candidate =>
                    string.Equals(
                        candidate.RoutePattern.RawText?
                            .TrimEnd('/'),
                        route.TrimEnd('/'),
                        StringComparison.Ordinal) &&
                    candidate.Metadata
                        .GetMetadata<HttpMethodMetadata>()?
                        .HttpMethods
                        .Contains(
                            method,
                            StringComparer.OrdinalIgnoreCase) ==
                        true);

        var authorization =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>();

        Assert.Contains(
            authorization,
            metadata =>
                string.Equals(
                    metadata.Policy,
                    permission,
                    StringComparison.Ordinal));
    }
}