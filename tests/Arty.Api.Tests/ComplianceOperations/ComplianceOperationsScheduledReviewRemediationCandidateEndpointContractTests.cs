using System;
using System.IO;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsScheduledReviewRemediationCandidateEndpointContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    private static readonly string Source =
        Read(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsScheduledReviewEndpoints.cs");

    [Fact]
    public void Candidate_route_is_inside_target_boundary_group()
    {
        Assert.Contains(
            "/api/organizations/{organizationId:guid}/compliance-operations/scheduled-reviews",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            Source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/{scheduledReviewId:guid}/items/{scheduledReviewItemId:guid}/remediation-candidates",
            Source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Candidate_route_requires_execute_permission()
    {
        var routeIndex =
            Source.IndexOf(
                "remediation-candidates",
                StringComparison.Ordinal);

        var permissionIndex =
            Source.IndexOf(
                ".ScheduledReviews.Execute",
                routeIndex,
                StringComparison.Ordinal);

        Assert.True(
            routeIndex >= 0);

        Assert.True(
            permissionIndex >
            routeIndex);
    }

    [Fact]
    public void Candidate_response_is_no_store()
    {
        var handlerIndex =
            Source.IndexOf(
                "ListRemediationCandidatesAsync(",
                StringComparison.Ordinal);

        var cacheIndex =
            Source.IndexOf(
                "http.Response.Headers.CacheControl",
                handlerIndex,
                StringComparison.Ordinal);

        var noStoreIndex =
            Source.IndexOf(
                "\"no-store\"",
                handlerIndex,
                StringComparison.Ordinal);

        Assert.True(
            handlerIndex >= 0);

        Assert.True(
            cacheIndex >
            handlerIndex);

        Assert.True(
            noStoreIndex >
            cacheIndex);
    }

    [Fact]
    public void Candidate_read_uses_live_authority_before_tenant_operation()
    {
        var handlerIndex =
            Source.IndexOf(
                "ListRemediationCandidatesAsync(",
                StringComparison.Ordinal);

        var executeIndex =
            Source.IndexOf(
                "ExecuteAuthorizedAsync(",
                handlerIndex,
                StringComparison.Ordinal);

        var serviceIndex =
            Source.IndexOf(
                "ComplianceOperationsScheduledReviewRemediationCandidateReadService",
                handlerIndex,
                StringComparison.Ordinal);

        Assert.True(
            executeIndex >
            handlerIndex);

        Assert.True(
            serviceIndex >
            executeIndex);
    }

    [Fact]
    public void Candidate_handler_passes_review_item_search_and_take()
    {
        foreach (
            var marker in
            new[]
            {
                "scheduledReviewId",
                "scheduledReviewItemId",
                "search",
                "take ?? 25"
            })
        {
            Assert.Contains(
                marker,
                Source,
                StringComparison.Ordinal);
        }
    }

    private static string Read(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    Root
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}