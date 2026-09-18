namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryReadEndpointContractTests
{
    [Fact]
    public void
        Inventory_overview_endpoint_uses_logical_target_and_exact_service_permission()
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
                "ComplianceOperationsInventoryOverviewService.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/overview",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Workspace.View",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Inventory.ViewOverview",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "new ComplianceOperationsTarget(",
            endpoint,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Live_authority_precedes_tenant_resolution_and_Program_maps_endpoint()
    {
        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryOverviewService.cs");

        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        var authorityIndex =
            service.IndexOf(
                "_access.RequireAsync(",
                StringComparison.Ordinal);

        var tenantIndex =
            service.IndexOf(
                "_resolver.CreateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            authorityIndex >= 0);

        Assert.True(
            tenantIndex >
                authorityIndex);

        Assert.Contains(
            "MapComplianceOperationsInventoryReadEndpoints();",
            program,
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