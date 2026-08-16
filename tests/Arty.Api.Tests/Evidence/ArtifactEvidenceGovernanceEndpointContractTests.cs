using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceGovernanceEndpointContractTests
{
    [Theory]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/evidence-governance/settings",
        "artifact.view")]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/evidence-governance/settings",
        "artifact.governance.manage")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/evidence-governance/audit",
        "artifact.governance.manage")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/evidence/qa-policy",
        "artifact.view")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/evidence/reuses",
        "artifact.view")]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/evidence/reuse",
        "artifact.reuse")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence/retention",
        "artifact.view")]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence/retention",
        "artifact.retention.manage")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence/download-eligibility",
        "artifact.download")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence/external-visibility",
        "artifact.view")]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions/{versionId:guid}/evidence/purge-eligibility",
        "artifact.retention.manage")]
    public void
        Endpoint_RequiresExpectedPermission(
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
                            endpoint.RoutePattern
                                .RawText?
                                .TrimEnd('/'),
                            route.TrimEnd('/'),
                            StringComparison.Ordinal) &&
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
    public void
        DirectArtifactVersionCreationRoute_IsNotExposed()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        const string route =
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifacts/{artifactId:guid}/versions";

        var unsafeRoutes =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        string.Equals(
                            endpoint.RoutePattern
                                .RawText?
                                .TrimEnd('/'),
                            route,
                            StringComparison.Ordinal) &&
                        endpoint.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                "POST",
                                StringComparer.Ordinal) ==
                            true)
                .ToArray();

        Assert.Empty(
            unsafeRoutes);
    }

    [Fact]
    public void
        LegacyLifecycleReplaceRoute_IsNotExposed()
    {
        using var factory =
            new DefinitionSchemaApiFactory();

        _ =
            factory.CreateClient();

        var source =
            factory.Services
                .GetRequiredService<
                    EndpointDataSource>();

        var unsafeRoutes =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        endpoint.RoutePattern.RawText?
                            .Contains(
                                "/versions/replace",
                                StringComparison.Ordinal) ==
                            true)
                .ToArray();

        Assert.Empty(
            unsafeRoutes);
    }
}