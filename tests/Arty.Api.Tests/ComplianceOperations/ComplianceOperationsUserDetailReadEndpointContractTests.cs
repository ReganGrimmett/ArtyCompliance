namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsUserDetailReadEndpointContractTests
{
    [Fact]
    public void
        User_detail_route_is_target_aware_and_authorizes_before_tenant_resolution()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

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
                "ComplianceOperationsUserDetailReadService.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/users/{userId:guid}",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetUserDetailAsync",
            endpoint,
            StringComparison.Ordinal);

        var authorityIndex =
            service.IndexOf(
                "_access.RequireAsync(",
                service.IndexOf(
                    "GetDetailAsync(",
                    StringComparison.Ordinal),
                StringComparison.Ordinal);

        var resolverIndex =
            service.IndexOf(
                "_resolver.CreateAsync(",
                service.IndexOf(
                    "GetDetailAsync(",
                    StringComparison.Ordinal),
                StringComparison.Ordinal);

        Assert.True(
            authorityIndex >= 0);

        Assert.True(
            resolverIndex >
                authorityIndex);

        Assert.Contains(
            "P.Users.ViewSourceDetails",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanonicalUserDeviceAssociationUnavailable",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Work.View",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            projection,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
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