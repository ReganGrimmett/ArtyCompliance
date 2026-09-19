namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSoftwareReadEndpointContractTests
{
    [Fact]
    public void Software_list_and_detail_routes_are_mapped()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/inventory/software\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/inventory/software/{productId:guid}",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ListSoftwareAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetSoftwareDetailAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Software_query_exposes_governed_filters()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "governanceStatuses",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "publishers",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "installedOnly",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "pendingReviewOnly",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Software_api_authorizes_before_tenant_resolution()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsServiceAccountsSoftwareReadApiService.cs");

        var method =
            source.IndexOf(
                "ListSoftwareAsync(",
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