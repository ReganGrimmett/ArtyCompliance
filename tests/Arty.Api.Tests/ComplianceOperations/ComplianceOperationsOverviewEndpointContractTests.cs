namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsOverviewEndpointContractTests
{
    [Fact]
    public void
        Home_route_is_target_aware_permission_gated_and_no_store()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsOverviewEndpoints.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/overview",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".RequirePermission(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Workspace.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"no-store\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "new ComplianceOperationsTarget(",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "/inventory/overview",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Live_overview_authority_precedes_tenant_resolution_and_reuses_inventory_projection()
    {
        var source =
            Read(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsOverviewReadService.cs");

        var authorityIndex =
            source.IndexOf(
                "_access.RequireAsync(",
                StringComparison.Ordinal);

        var tenantIndex =
            source.IndexOf(
                "_resolver.CreateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            authorityIndex >= 0);

        Assert.True(
            tenantIndex >
            authorityIndex);

        Assert.Contains(
            "P.Inventory.ViewOverview",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsInventoryOverviewReadService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Finding.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Poam.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Vulnerability.ViewShell",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AsNoTracking()",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SaveChanges",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "DbSet<Vulnerability",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void
        Program_maps_home_once_and_preserves_existing_inventory_overview()
    {
        var program =
            Read(
                "apps",
                "arty-api",
                "Program.cs");

        var inventoryEndpoint =
            Read(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

        Assert.Equal(
            1,
            Count(
                program,
                "MapComplianceOperationsOverviewEndpoints();"));

        Assert.Equal(
            1,
            Count(
                program,
                "MapComplianceOperationsInventoryReadEndpoints();"));

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/inventory/overview",
            inventoryEndpoint,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "MapComplianceOperationsOverviewEndpoints();",
            inventoryEndpoint,
            StringComparison.Ordinal);
    }

    private static int
        Count(
            string source,
            string value)
    {
        var count =
            0;

        var offset =
            0;

        while (
            (
                offset =
                    source.IndexOf(
                        value,
                        offset,
                        StringComparison.Ordinal)
            ) >= 0)
        {
            count++;
            offset +=
                value.Length;
        }

        return count;
    }

    private static string
        Read(
            params string[] segments)
    {
        var root =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            root is not null &&
            !File.Exists(
                Path.Combine(
                    root.FullName,
                    "apps",
                    "arty-api",
                    "Program.cs")))
        {
            root =
                root.Parent;
        }

        Assert.NotNull(
            root);

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root!.FullName
                }
                .Concat(
                    segments)
                .ToArray()));
    }
}