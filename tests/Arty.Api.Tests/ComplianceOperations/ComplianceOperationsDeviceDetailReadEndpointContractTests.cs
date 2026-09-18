namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsDeviceDetailReadEndpointContractTests
{
    [Fact]
    public void Device_detail_route_is_mapped()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "/inventory/devices/{deviceId:guid}",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetDeviceDetailAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Device_detail_uses_live_authority_aware_api_service()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            "ComplianceOperationsDevicesReadApiService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetDetailAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "new ComplianceOperationsTarget",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Device_detail_endpoint_preserves_problem_codes()
    {
        var source =
            ReadEndpointSource();

        Assert.Contains(
            """["code"]""",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.authority_unavailable",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsAccessException",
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