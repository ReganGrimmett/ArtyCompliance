namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsUsersReadEndpointContractTests
{
    [Fact]
    public void
        Users_route_is_target_aware_and_exposes_server_query_contract()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/users",
            endpoint,
            StringComparison.Ordinal);

        foreach (var marker in new[]
        {
            "string? search",
            "string? statuses",
            "string? userTypes",
            "string? classificationKeys",
            "string? departments",
            "bool? inactiveOnly",
            "bool? pendingReviewOnly",
            "int? page",
            "int? pageSize",
            "string? sort",
            "string? direction"
        })
        {
            Assert.Contains(
                marker,
                endpoint,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Users_service_authorizes_before_tenant_resolution_and_has_no_manager_field()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsUsersReadApiService.cs");

        var projection =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsUsersReadService.cs");

        var authorityIndex =
            service.IndexOf(
                "_access.RequireAsync(",
                StringComparison.Ordinal);

        var resolverIndex =
            service.IndexOf(
                "_resolver.CreateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            authorityIndex >= 0);

        Assert.True(
            resolverIndex >
                authorityIndex);

        Assert.Contains(
            "P.Users.View",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".AsNoTracking()",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.View",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ScheduledReviews.View",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Groups.View",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.PrivilegedAccess.View",
            projection,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Manager",
            projection,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] segments)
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
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            directory.FullName
                        }
                        .Concat(
                            segments)
                        .ToArray()));
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Repository root could not be located.");
    }
}