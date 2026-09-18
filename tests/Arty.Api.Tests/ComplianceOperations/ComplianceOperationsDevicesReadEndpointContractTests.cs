namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsDevicesReadEndpointContractTests
{
    [Fact]
    public void Devices_inventory_route_is_mapped()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/inventory/devices\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ListDevicesAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsDevicesReadApiService",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Devices_query_forwards_server_filtering_and_paging()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "classificationKeys",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "operatingSystems",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "missingSourceKeys",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "inactiveOnly",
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
    public void Devices_endpoint_is_no_store_and_preserves_authority_errors()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "CacheControl",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "no-store",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsDevicesReadException",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationDataAuthorityUnavailableException",
            source,
            StringComparison.Ordinal);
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