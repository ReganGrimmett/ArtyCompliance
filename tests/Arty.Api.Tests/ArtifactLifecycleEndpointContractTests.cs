using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactLifecycleEndpointContractTests
{
    [Theory]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/lifecycle", "artifact.view")]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/history", "artifact.view")]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/bindings", "artifact.view")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/review", "artifact.review")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/request-changes", "artifact.review")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/reject", "artifact.review")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/approve", "artifact.approve")]
[InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/freshness", "artifact.upload")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/finalize", "artifact.finalize")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/bind", "artifact.approve")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/archive", "artifact.upload")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/restore", "artifact.upload")]
    public void Endpoint_RequiresExpectedPermission(
        string method,
        string route,
        string permission)
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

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

        Assert.Single(
            matches);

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
    public void LifecycleRoutes_AreOrganizationAndAssessmentScoped()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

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
                                "/artifacts/",
                                StringComparison.Ordinal) ==
                            true &&
                        (
                            x.RoutePattern.RawText?
                                .Contains(
                                    "/lifecycle",
                                    StringComparison.Ordinal) ==
                                true ||
                            x.RoutePattern.RawText?
                                .Contains(
                                    "/versions/replace",
                                    StringComparison.Ordinal) ==
                                true
                        ))
                .ToArray();

        Assert.NotEmpty(
            routes);

        Assert.All(
            routes,
            endpoint =>
                Assert.StartsWith(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}",
                    endpoint.RoutePattern.RawText!,
                    StringComparison.Ordinal));
    }
}
