using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.OperatingCalendar;

public sealed class CalendarEndpointContractTests
{
    public static TheoryData<
        string,
        string,
        string> EndpointCases =>
        new()
        {
            {
                "GET",
                "/api/organizations/{organizationId:guid}/calendar",
                "calendar.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/calendar",
                "calendar.create"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}",
                "calendar.view"
            },
            {
                "PUT",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}",
                "calendar.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}/workflow",
                "calendar.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}/archive",
                "calendar.manage"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}/restore",
                "calendar.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}/reminders",
                "calendar.view"
            },
            {
                "POST",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}/reminders",
                "calendar.manage"
            },
            {
                "DELETE",
                "/api/organizations/{organizationId:guid}/calendar/reminders/{reminderId:guid}",
                "calendar.manage"
            },
            {
                "GET",
                "/api/organizations/{organizationId:guid}/calendar/{itemId:guid}/history",
                "calendar.view"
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