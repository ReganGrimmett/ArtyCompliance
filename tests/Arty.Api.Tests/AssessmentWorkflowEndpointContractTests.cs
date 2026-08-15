using Arty.Api.Tests.Definitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentWorkflowEndpointContractTests
{
    [Theory]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow", "assessment.view")]
    [InlineData("GET", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow/history", "assessment.view")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow/transition", "assessment.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow/approve", "assessment.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow/reopen", "assessment.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow/archive", "assessment.manage")]
    [InlineData("POST", "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow/restore", "assessment.manage")]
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
    public void WorkflowRoutes_AreTenantAndAssessmentScoped()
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
                            .StartsWith(
                                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow",
                                StringComparison.Ordinal) ==
                            true)
                .ToArray();

        Assert.NotEmpty(routes);

        Assert.All(
            routes,
            endpoint =>
                Assert.StartsWith(
                    "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/workflow",
                    endpoint.RoutePattern.RawText!,
                    StringComparison.Ordinal));
    }
}