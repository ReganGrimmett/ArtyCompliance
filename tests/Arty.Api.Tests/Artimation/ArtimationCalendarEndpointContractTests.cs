using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationCalendarEndpointContractTests
{
    [Theory]
    [InlineData("/workspace", false)]
    [InlineData("/artimation", true)]
    public void CalendarReadsRequireTheCorrectPublicPermissions(string suffix, bool artimation)
    {
        using var factory = new WebApplicationFactory<Program>(); using var client = factory.CreateClient();
        var endpoint = Assert.Single(factory.Services.GetServices<EndpointDataSource>().SelectMany(s => s.Endpoints).OfType<RouteEndpoint>(),
            e => e.RoutePattern.RawText == "/api/organizations/{organizationId:guid}/calendar" + suffix);
        var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(p => p.Policy).ToArray();
        Assert.Contains(ArtyPermissions.Calendar.View, policies);
        if (artimation) Assert.Contains(ArtyPermissions.Artimation.Automation.View, policies);
        Assert.Equal(new[] { "GET" }, endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods);
        Assert.DoesNotContain(ArtyPermissions.Artimation.Collection.Collect, policies);
    }
}
