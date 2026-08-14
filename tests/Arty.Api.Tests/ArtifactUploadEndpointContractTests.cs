using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactUploadEndpointContractTests
{
    [Theory]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads", "artifact.upload")]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads/{uploadSessionId:guid}", "artifact.view")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads/{uploadSessionId:guid}/parts/{partNumber:int}/authorize", "artifact.upload")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads/{uploadSessionId:guid}/parts/{partNumber:int}/complete", "artifact.upload")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads/{uploadSessionId:guid}/complete", "artifact.upload")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads/{uploadSessionId:guid}/abort", "artifact.upload")]
    public void Endpoint_RequiresExpectedPermission(
        string method,
        string route,
        string permission)
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ = factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var matches =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        string.Equals(
                            endpoint.RoutePattern.RawText?
                                .TrimEnd('/'),
                            route.TrimEnd('/'),
                            StringComparison.Ordinal))
                .Where(
                    endpoint =>
                        endpoint.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                method,
                                StringComparer.Ordinal) ==
                            true)
                .ToArray();

        Assert.Single(matches);

        var authorization =
            matches[0]
                .Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>();

        Assert.Contains(
            authorization,
            x =>
                string.Equals(
                    x.Policy,
                    permission,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void UploadRoutes_AreTenantAssessmentAndArtifactScoped()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ = factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var routes =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    x =>
                        x.RoutePattern.RawText?
                            .Contains(
                                "/uploads",
                                StringComparison.Ordinal) ==
                            true)
                .ToArray();

        Assert.NotEmpty(routes);

        Assert.All(
            routes,
            endpoint =>
                Assert.StartsWith(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/uploads",
                    endpoint.RoutePattern.RawText!,
                    StringComparison.Ordinal));
    }
}