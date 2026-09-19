namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsGroupsReadEndpointContractTests
{
    [Fact]
    public void Groups_list_and_detail_routes_are_mapped()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/inventory/groups\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/inventory/groups/{groupId:guid}",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ListGroupsAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetGroupDetailAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Groups_query_exposes_server_filters_and_paging()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "groupTypes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "membershipTypes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "roleAssignableOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "privilegedOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "pendingReviewOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "pageSize",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Groups_api_resolves_live_authority_before_tenant_database()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsGroupsPrivilegedReadApiService.cs");

        var method =
            source.IndexOf(
                "ListGroupsAsync(",
                StringComparison.Ordinal);

        var require =
            source.IndexOf(
                "_access.RequireAsync",
                method,
                StringComparison.Ordinal);

        var create =
            source.IndexOf(
                "_resolver.CreateAsync",
                method,
                StringComparison.Ordinal);

        Assert.True(
            method >= 0);

        Assert.True(
            require > method);

        Assert.True(
            create > require);
    }

    private static string ReadEndpointSource() =>
        ReadRepoFile(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsInventoryReadEndpoints.cs");

    private static string ReadRepoFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var path =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        segments)
                    .ToArray());

            if (File.Exists(path))
            {
                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new FileNotFoundException(
            "Repository file could not be located.");
    }
}