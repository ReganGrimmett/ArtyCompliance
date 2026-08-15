using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Poam;

public sealed class PoamEndpointContractTests
{
    public static TheoryData<
        string,
        string,
        string> EndpointCases =>
        new()
        {
            {
                "GET",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/poam",
                "poam.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/poam",
                "poam.create"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}",
                "poam.view"
            },
            {
                "PUT",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}",
                "poam.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/workflow",
                "poam.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/closeout",
                "poam.validate"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/closure",
                "poam.close"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/archive",
                "poam.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/restore",
                "poam.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/items",
                "poam.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/items",
                "poam.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/items/{itemId:guid}/milestones",
                "poam.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/evidence",
                "poam.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/evidence",
                "poam.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/evidence/{evidenceLinkId:guid}/revoke",
                "poam.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/closeout-assessments",
                "poam.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/closeout-assessments",
                "poam.validate"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/poam/{planId:guid}/history",
                "poam.view"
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