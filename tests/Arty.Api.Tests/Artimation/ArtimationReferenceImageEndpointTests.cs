using Arty.Api.Endpoints;
using Arty.Application.Artimation.Recording;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationReferenceImageEndpointTests
{
    [Theory]
    [InlineData("POST", "/recordings/{sessionId:guid}/reference-images/{nodeId}", P.Automation.Edit, true)]
    [InlineData("GET", "/reference-images", P.Automation.View, false)]
    [InlineData("GET", "/reference-images/{imageVersionId:guid}", P.Automation.View, false)]
    [InlineData("POST", "/reference-images/{imageVersionId:guid}/upload-part", P.Automation.Edit, false)]
    [InlineData("POST", "/reference-images/{imageVersionId:guid}/complete", P.Automation.Edit, false)]
    [InlineData("POST", "/reference-images/{imageVersionId:guid}/abort", P.Automation.Edit, false)]
    [InlineData("POST", "/reference-images/{imageVersionId:guid}/download", P.Automation.View, false)]
    public void Reference_routes_require_owner_workspace_permissions(string method, string suffix, string permission, bool test)
    {
        using var factory = new WebApplicationFactory<Program>();
        _ = factory.CreateClient();
        var route = "/api/organizations/{organizationId:guid}/artimation/recipes/{recipeDefinitionId:guid}" + suffix;
        var endpoint = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Single(candidate => candidate.RoutePattern.RawText?.TrimEnd('/') == route &&
                candidate.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
        var policies = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(value => value.Policy).ToArray();
        Assert.Contains(permission, policies);
        Assert.Equal(test, policies.Contains(P.Validation.Test));
    }

    [Fact]
    public async Task PNG_request_reader_retains_exact_bytes_for_validation()
    {
        var body = ArtimationReferenceImageAssetTests.CreatePng();
        var request = new DefaultHttpContext().Request;
        request.ContentType = "image/png";
        request.Body = new MemoryStream(body);
        Assert.Equal(body, await ArtimationReferenceImageEndpoints.ReadPngAsync(request, CancellationToken.None));
    }

    [Theory]
    [InlineData("type", 415)]
    [InlineData("declared-size", 413)]
    [InlineData("stream-size", 413)]
    public async Task Bounded_raw_PNG_body_reader_rejects_wrong_type_or_oversize(string mutation, int status)
    {
        var request = new DefaultHttpContext().Request;
        request.ContentType = mutation == "type" ? "application/json" : "image/png";
        request.ContentLength = mutation == "declared-size" ? ArtimationReferenceImageRules.MaximumBytes + 1 : null;
        request.Body = new MemoryStream(new byte[mutation == "stream-size" ? ArtimationReferenceImageRules.MaximumBytes + 1 : 1]);
        var error = await Assert.ThrowsAsync<BadHttpRequestException>(() =>
            ArtimationReferenceImageEndpoints.ReadPngAsync(request, CancellationToken.None));
        Assert.Equal(status, error.StatusCode);
        Assert.DoesNotContain("token", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}