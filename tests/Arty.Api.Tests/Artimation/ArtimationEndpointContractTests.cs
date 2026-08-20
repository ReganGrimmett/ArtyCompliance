using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationEndpointContractTests
{
    [Fact]
    public void List_jobs_requires_artimation_view()
    {
        AssertProtected(
            "GET",
            "/api/organizations/{organizationId:guid}/artimation/jobs",
            ArtyPermissions.Artimation.View);
    }

    [Fact]
    public void Get_job_requires_artimation_view()
    {
        AssertProtected(
            "GET",
            "/api/organizations/{organizationId:guid}/artimation/jobs/{jobId:guid}",
            ArtyPermissions.Artimation.View);
    }

    [Fact]
    public void Create_job_requires_artimation_execute()
    {
        AssertProtected(
            "POST",
            "/api/organizations/{organizationId:guid}/artimation/jobs",
            ArtyPermissions.Artimation.Execute);
    }

    [Fact]
    public void Cancel_job_requires_artimation_cancel()
    {
        AssertProtected(
            "POST",
            "/api/organizations/{organizationId:guid}/artimation/jobs/{jobId:guid}/cancel",
            ArtyPermissions.Artimation.Cancel);
    }

    [Fact]
    public void Get_evidence_by_job_requires_artimation_view()
    {
        AssertProtected(
            "GET",
            "/api/organizations/{organizationId:guid}/artimation/evidence/jobs/{jobId:guid}",
            ArtyPermissions.Artimation.View);
    }
    private static void AssertProtected(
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
                            candidate.RoutePattern
                                .RawText?
                                .TrimEnd('/'),
                            route.TrimEnd('/'),
                            StringComparison.Ordinal) &&
                        candidate.Metadata
                            .GetMetadata<
                                IHttpMethodMetadata>()?
                            .HttpMethods
                            .Contains(
                                method,
                                StringComparer
                                    .OrdinalIgnoreCase) ==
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