using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artifacts;

public sealed class ArtifactDefinitionEndpointContractTests
{
    [Theory]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/artifact-definitions",
        ArtifactDefinitionPermissions.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}",
        ArtifactDefinitionPermissions.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/draft",
        ArtifactDefinitionPermissions.Manage)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/versions",
        ArtifactDefinitionPermissions.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/audit",
        ArtifactDefinitionPermissions.View)]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifact-definitions",
        ArtifactDefinitionPermissions.Manage)]
    [InlineData(
        "PUT",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/draft",
        ArtifactDefinitionPermissions.Manage)]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/publish",
        ArtifactDefinitionPermissions.Publish)]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/retire",
        ArtifactDefinitionPermissions.Manage)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}/removal-plan",
        ArtifactDefinitionPermissions.Manage)]
    [InlineData(
        "DELETE",
        "/api/organizations/{organizationId:guid}/artifact-definitions/{definitionId:guid}",
        ArtifactDefinitionPermissions.Manage)]    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifact-requirements",
        ArtifactDefinitionPermissions.View)]
    [InlineData(
        "GET",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifact-requirements/relationships",
        ArtifactDefinitionPermissions.View)]
    [InlineData(
        "POST",
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifact-requirements/materialize",
        ArtifactDefinitionPermissions.Manage)]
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

        var normalizedRoute =
            route.TrimEnd('/');

        var matches =
            source.Endpoints
                .OfType<RouteEndpoint>()
                .Where(
                    endpoint =>
                        string.Equals(
                            endpoint.RoutePattern.RawText?
                                .TrimEnd('/'),
                            normalizedRoute,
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

        var policies =
            matches[0]
                .Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>();

        Assert.Contains(
            policies,
            x =>
                string.Equals(
                    x.Policy,
                    permission,
                    StringComparison.Ordinal));
    }

    [Fact]
    public void ArtifactDefinitionRoutes_AreTenantScoped()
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
                                "artifact-definitions",
                                StringComparison.Ordinal) ==
                            true ||
                        x.RoutePattern.RawText?
                            .Contains(
                                "artifact-requirements",
                                StringComparison.Ordinal) ==
                            true)
                .ToArray();

        Assert.NotEmpty(
            routes);

        Assert.All(
            routes,
            route =>
                Assert.StartsWith(
                    "/api/organizations/{organizationId:guid}/",
                    route.RoutePattern.RawText!,
                    StringComparison.Ordinal));
    }
}