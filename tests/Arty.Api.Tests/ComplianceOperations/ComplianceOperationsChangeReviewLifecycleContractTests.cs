namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewLifecycleContractTests
{
    private static readonly string EndpointSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsChangeReviewEndpoints.cs");

    private static readonly string ProgramSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Program.cs");

    private static readonly string MaterializerSource =
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsChangeReviewMaterializationService.cs");

    [Fact]
    public void Route_enforces_target_organization_boundary()
    {
        Assert.Contains(
            "/api/organizations/{organizationId:guid}/compliance-operations/change-reviews",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Viewed_route_uses_view_permission()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/viewed",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ChangeReviews.View",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Approve_route_uses_approve_permission()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/approve",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ChangeReviews.Approve",
            EndpointSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Decline_and_resolve_retain_decline_authority()
    {
        Assert.Contains(
            "/{changeReviewId:guid}/decline",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "/{changeReviewId:guid}/resolve",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.True(
            Count(
                EndpointSource,
                ".ChangeReviews.Decline") >=
                2);
    }

    [Fact]
    public void Program_maps_change_review_endpoints()
    {
        Assert.Contains(
            "MapComplianceOperationsChangeReviewEndpoints",
            ProgramSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Materializer_does_not_auto_assign_first_role_member()
    {
        Assert.DoesNotContain(
            "ResolveFirstRoleMemberAsync",
            MaterializerSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "responsibility.PrimaryReviewer",
            MaterializerSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "responsibility.BackupReviewer",
            MaterializerSource,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Endpoint_revalidates_live_access_before_tenant_resolution()
    {
        Assert.Contains(
            "ComplianceOperationsAccessService",
            EndpointSource,
            StringComparison.Ordinal);

        var liveAuthorization =
            EndpointSource.IndexOf(
                "accessService.RequireAsync",
                StringComparison.Ordinal);

        var tenantResolution =
            EndpointSource.IndexOf(
                "resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            liveAuthorization >= 0);

        Assert.True(
            tenantResolution >
                liveAuthorization);
    }

    [Fact]
    public void
        Endpoint_propagates_canonical_effective_permissions_to_lifecycle_service()
    {
        Assert.Contains(
            "access.SecurityContext",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.Contains(
            "VerifiedCurrentSecurityContext",
            EndpointSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ICurrentSecurityContext securityContext,",
            EndpointSource,
            StringComparison.Ordinal);
    }
    private static int Count(
        string source,
        string value)
    {
        var count =
            0;

        var index =
            0;

        while (
            (
                index =
                    source.IndexOf(
                        value,
                        index,
                        StringComparison.Ordinal)
            ) >= 0)
        {
            count++;

            index +=
                value.Length;
        }

        return count;
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var project =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Arty.Api.csproj");

            if (File.Exists(project))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(parts)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}