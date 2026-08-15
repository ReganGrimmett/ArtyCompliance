using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Findings;

public sealed class FindingEndpointContractTests
{
    public static TheoryData<
        string,
        string,
        string> EndpointCases =>
        new()
        {
            {
                "GET",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/findings",
                "finding.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/findings",
                "finding.create"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}",
                "finding.view"
            },
            {
                "PUT",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}",
                "finding.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/workflow",
                "finding.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/resolution",
                "finding.review"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/closure",
                "finding.close"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/archive",
                "finding.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/restore",
                "finding.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/links",
                "finding.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/links",
                "finding.manage"
            },
            {
                "DELETE",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/links/{linkId:guid}",
                "finding.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/findings/{findingId:guid}/history",
                "finding.view"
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

        using var client =
            factory.CreateClient();

        var dataSources =
            factory.Services
                .GetServices<EndpointDataSource>();

        var endpoints =
            dataSources
                .SelectMany(
                    x => x.Endpoints)
                .OfType<RouteEndpoint>();

        var endpoint =
            Assert.Single(
                endpoints,
                candidate =>
                    string.Equals(
                        candidate
                            .RoutePattern
                            .RawText?
                            .TrimEnd('/'),
                        route.TrimEnd('/'),
                        StringComparison.Ordinal) &&
                    candidate.Metadata
                        .GetMetadata<
                            HttpMethodMetadata>()?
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