using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Readiness;

public sealed class ReadinessEndpointContractTests
{
    public static TheoryData<
        string,
        string,
        string> EndpointCases =>
        new()
        {
            {
                "GET",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/readiness",
                "readiness.view"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/readiness/trend",
                "readiness.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/readiness/recalculate",
                "readiness.recalculate"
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