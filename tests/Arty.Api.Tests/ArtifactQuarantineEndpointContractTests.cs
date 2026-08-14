using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactQuarantineEndpointContractTests
{
    [Theory]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/quarantine", "artifact.view")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/quarantine/scan", "artifact.review")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/quarantine/refresh", "artifact.review")]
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
                .GetRequiredService<EndpointDataSource>();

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
                            .GetMetadata<IHttpMethodMetadata>()?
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
                .GetOrderedMetadata<IAuthorizeData>();

        Assert.Contains(
            authorization,
            x =>
                string.Equals(
                    x.Policy,
                    permission,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void NoManualReleaseEndpoint_IsMapped()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ = factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<EndpointDataSource>();

        var manualReleaseRoutes =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    x =>
                        x.RoutePattern.RawText?
                            .Contains(
                                "/quarantine/release",
                                StringComparison.OrdinalIgnoreCase) ==
                            true ||
                        x.RoutePattern.RawText?
                            .Contains(
                                "/mark-clean",
                                StringComparison.OrdinalIgnoreCase) ==
                            true)
                .ToArray();

        Assert.Empty(manualReleaseRoutes);
    }
}