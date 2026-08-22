using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Step183;

public sealed class Step183AssessmentSchedulingEndpointContractTests
{
    [Theory]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/scheduling/settings",
        "calendar.view")]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/scheduling/settings",
        "calendar.manage")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/scheduling/assessments/{assessmentId:guid}",
        "calendar.view")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/scheduling/assessments/{assessmentId:guid}/preview",
        "calendar.view")]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/scheduling/assessments/{assessmentId:guid}",
        "calendar.manage")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/scheduling/assessments/{assessmentId:guid}/cancel",
        "calendar.manage")]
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
                .Select(x => x.Policy)
                .Where(
                    x =>
                        !string.IsNullOrWhiteSpace(x))
                .ToArray();

        Assert.Contains(
            permission,
            policies);
    }
}