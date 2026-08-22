using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Assurance;

public sealed class AssuranceEndpointContractTests
{
    private const string Prefix =
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/assurance";

    [Fact]
    public void List_reviews_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/reviews",
            ArtyPermissions.Assurance.View);
    }

    [Fact]
    public void Create_review_requires_manage()
    {
        AssertProtected(
            "POST",
            Prefix + "/reviews",
            ArtyPermissions.Assurance.Manage);
    }

    [Fact]
    public void Get_review_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/reviews/{reviewId:guid}",
            ArtyPermissions.Assurance.View);
    }

    [Fact]
    public void Transition_review_requires_review()
    {
        AssertProtected(
            "POST",
            Prefix + "/reviews/{reviewId:guid}/transition",
            ArtyPermissions.Assurance.Review);
    }

    [Fact]
    public void List_observations_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/reviews/{reviewId:guid}/observations",
            ArtyPermissions.Assurance.View);
    }

    [Fact]
    public void Create_observation_requires_review()
    {
        AssertProtected(
            "POST",
            Prefix + "/reviews/{reviewId:guid}/observations",
            ArtyPermissions.Assurance.Review);
    }

    [Fact]
    public void Transition_observation_requires_review()
    {
        AssertProtected(
            "POST",
            Prefix + "/reviews/{reviewId:guid}/observations/{observationId:guid}/transition",
            ArtyPermissions.Assurance.Review);
    }

    [Fact]
    public void List_comments_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/reviews/{reviewId:guid}/comments",
            ArtyPermissions.Assurance.View);
    }

    [Fact]
    public void Add_comment_requires_comment()
    {
        AssertProtected(
            "POST",
            Prefix + "/reviews/{reviewId:guid}/comments",
            ArtyPermissions.Assurance.Comment);
    }

    [Fact]
    public void History_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/reviews/{reviewId:guid}/history",
            ArtyPermissions.Assurance.View);
    }

    [Fact]
    public void List_grants_requires_grant_management()
    {
        AssertProtected(
            "GET",
            Prefix + "/grants",
            ArtyPermissions.Assurance.ManageGrants);
    }

    [Fact]
    public void Create_grant_requires_grant_management()
    {
        AssertProtected(
            "POST",
            Prefix + "/grants",
            ArtyPermissions.Assurance.ManageGrants);
    }

    [Fact]
    public void Revoke_grant_requires_grant_management()
    {
        AssertProtected(
            "POST",
            Prefix + "/grants/{grantId:guid}/revoke",
            ArtyPermissions.Assurance.ManageGrants);
    }

    private static void AssertProtected(
        string method,
        string route,
        string assurancePermission)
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
                            candidate
                                .RoutePattern
                                .RawText,
                            route,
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

        var actualPolicies =
            endpoint.Metadata
                .GetOrderedMetadata<
                    IAuthorizeData>()
                .Select(x => x.Policy)
                .Where(
                    x =>
                        !string.IsNullOrWhiteSpace(
                            x))
                .Select(x => x!)
                .ToHashSet(
                    StringComparer.Ordinal);

        Assert.Contains(
            ArtyPermissions.Assessment.View,
            actualPolicies);

        Assert.Contains(
            assurancePermission,
            actualPolicies);

        Assert.Equal(
            2,
            actualPolicies.Count);
    }
}