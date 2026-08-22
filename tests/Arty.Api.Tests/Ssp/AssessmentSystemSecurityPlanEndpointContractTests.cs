using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Ssp;

public sealed class
    AssessmentSystemSecurityPlanEndpointContractTests
{
    private const string Prefix =
        "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/ssp";

    [Fact]
    public void Get_ssp_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix,
            ArtyPermissions.Ssp.View);
    }

    [Fact]
    public void Initialize_requires_edit()
    {
        AssertProtected(
            "POST",
            Prefix + "/initialize",
            ArtyPermissions.Ssp.Edit);
    }

    [Fact]
    public void Generate_requires_generate()
    {
        AssertProtected(
            "POST",
            Prefix + "/generate",
            ArtyPermissions.Ssp.Generate);
    }

    [Fact]
    public void List_revisions_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/revisions",
            ArtyPermissions.Ssp.View);
    }

    [Fact]
    public void Get_revision_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix +
                "/revisions/{revisionId:guid}",
            ArtyPermissions.Ssp.View);
    }

    [Fact]
    public void Editing_state_requires_view()
    {
        AssertProtected(
            "GET",
            Prefix + "/editing",
            ArtyPermissions.Ssp.View);
    }

    [Fact]
    public void Edit_lease_requires_edit()
    {
        AssertProtected(
            "POST",
            Prefix + "/editing/lease",
            ArtyPermissions.Ssp.Edit);
    }

    [Fact]
    public void Edit_heartbeat_requires_edit()
    {
        AssertProtected(
            "POST",
            Prefix + "/editing/heartbeat",
            ArtyPermissions.Ssp.Edit);
    }

    [Fact]
    public void Autosave_requires_edit()
    {
        AssertProtected(
            "POST",
            Prefix + "/editing/autosave",
            ArtyPermissions.Ssp.Edit);
    }

    [Fact]
    public void Edit_release_requires_edit()
    {
        AssertProtected(
            "POST",
            Prefix + "/editing/release",
            ArtyPermissions.Ssp.Edit);
    }

    [Fact]
    public void Submit_requires_edit()
    {
        AssertProtected(
            "POST",
            Prefix + "/submit",
            ArtyPermissions.Ssp.Edit);
    }

    [Fact]
    public void Reject_requires_review()
    {
        AssertProtected(
            "POST",
            Prefix + "/reject",
            ArtyPermissions.Ssp.Review);
    }

    [Fact]
    public void Approve_requires_approve()
    {
        AssertProtected(
            "POST",
            Prefix + "/approve",
            ArtyPermissions.Ssp.Approve);
    }

    [Fact]
    public void Finalize_requires_finalize()
    {
        AssertProtected(
            "POST",
            Prefix + "/finalize",
            ArtyPermissions.Ssp.Finalize);
    }

    private static void AssertProtected(
        string method,
        string route,
        string expectedSspPermission)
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
                    {
                        var rawRoute =
                            candidate
                                .RoutePattern
                                .RawText;

                        var routeMatches =
                            string.Equals(
                                rawRoute,
                                route,
                                StringComparison.Ordinal) ||
                            (
                                string.Equals(
                                    route,
                                    Prefix,
                                    StringComparison.Ordinal) &&
                                string.Equals(
                                    rawRoute,
                                    Prefix + "/",
                                    StringComparison.Ordinal)
                            );

                        return
                            routeMatches &&
                            candidate.Metadata
                                .GetMetadata<
                                    IHttpMethodMetadata>()?
                                .HttpMethods
                                .Contains(
                                    method,
                                    StringComparer
                                        .OrdinalIgnoreCase) ==
                                true;
                    });

        var actual =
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

        var expected =
            new HashSet<string>(
                new[]
                {
                    ArtyPermissions.Assessment.View,
                    expectedSspPermission
                },
                StringComparer.Ordinal);

        Assert.True(
            expected.SetEquals(actual),
            $"Expected [{string.Join(", ", expected.OrderBy(x => x))}] but received [{string.Join(", ", actual.OrderBy(x => x))}].");

        Assert.DoesNotContain(
            ArtyPermissions.Assessment.Manage,
            actual);

        Assert.DoesNotContain(
            ArtyPermissions.Document.Manage,
            actual);
    }
}