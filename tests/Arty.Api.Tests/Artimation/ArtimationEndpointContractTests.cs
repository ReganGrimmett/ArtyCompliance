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
    public void List_jobs_requires_runs_view()
    {
        AssertProtected(
            "GET",
            "/api/organizations/{organizationId:guid}/artimation/jobs",
            ArtyPermissions.Artimation.Runs.View);
    }

    [Fact]
    public void Get_job_requires_runs_view()
    {
        AssertProtected(
            "GET",
            "/api/organizations/{organizationId:guid}/artimation/jobs/{jobId:guid}",
            ArtyPermissions.Artimation.Runs.View);
    }

    [Fact]
    public void Create_job_requires_collection_collect()
    {
        AssertProtected(
            "POST",
            "/api/organizations/{organizationId:guid}/artimation/jobs",
            ArtyPermissions.Artimation.Collection.Collect);
    }

    [Fact]
    public void Manual_run_requires_collection_collect_and_resolves_production_admission_services()
    {
        AssertProtected("POST", "/api/organizations/{organizationId:guid}/artimation/jobs/manual",
            ArtyPermissions.Artimation.Collection.Collect);
        using var factory = new WebApplicationFactory<Program>();
        using var scope = factory.Services.CreateScope();
        Assert.IsType<Arty.Api.Services.Artimation.ArtimationRunAdmissionService>(
            scope.ServiceProvider.GetRequiredService<Arty.Api.Services.Artimation.ArtimationRunAdmissionService>());
        Assert.IsType<Arty.Api.Services.Artimation.ArtimationPublishedRecipeAdmissionResolver>(
            scope.ServiceProvider.GetRequiredService<Arty.Api.Data.Tenant.Artimation.IArtimationPublishedRecipeAdmissionResolver>());
    }
    [Theory]
    [InlineData("retry", ArtyPermissions.Artimation.Runs.Retry)]
    [InlineData("rerun", ArtyPermissions.Artimation.Runs.Rerun)]
    public void Continuation_routes_require_the_exact_operation_permission(string operation, string permission)
    {
        AssertProtected("POST", "/api/organizations/{organizationId:guid}/artimation/jobs/{jobId:guid}/" + operation,
            permission);
    }
    [Fact]
    public void Cancel_job_requires_runs_cancel()
    {
        AssertProtected(
            "POST",
            "/api/organizations/{organizationId:guid}/artimation/jobs/{jobId:guid}/cancel",
            ArtyPermissions.Artimation.Runs.Cancel);
    }

    [Fact]
    public void Get_evidence_by_job_requires_evidence_view()
    {
        AssertProtected(
            "GET",
            "/api/organizations/{organizationId:guid}/artimation/evidence/jobs/{jobId:guid}",
            ArtyPermissions.Artimation.Evidence.View);
    }
    [Fact]
    public async Task Connection_capabilities_require_scoped_view_permission_and_reject_anonymous_requests()
    {
        AssertProtected("GET", "/api/organizations/{organizationId:guid}/artimation/connections/capabilities",
            ArtyPermissions.Artimation.Connection.View);
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var result = await client.GetAsync($"/api/organizations/{Guid.NewGuid()}/artimation/connections/capabilities");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, result.StatusCode);
    }
    [Fact]
    public async Task Schedule_capabilities_require_scoped_Automation_view_and_reject_anonymous_requests()
    {
        AssertProtected("GET", "/api/organizations/{organizationId:guid}/artimation/schedules/capabilities",
            ArtyPermissions.Artimation.Automation.View);
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();
        var result = await client.GetAsync($"/api/organizations/{Guid.NewGuid()}/artimation/schedules/capabilities");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, result.StatusCode);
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