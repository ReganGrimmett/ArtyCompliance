using System.Text.RegularExpressions;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsBackendReadHardeningContractTests
{
    [Fact]
    public void
        Program_maps_access_and_settings_surfaces_exactly_once()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Equal(
            1,
            Count(
                source,
                "MapComplianceOperationsAccessEndpoints"));

        Assert.Equal(
            1,
            Count(
                source,
                "MapComplianceOperationsSettingsEndpoints"));

        Assert.Equal(
            1,
            Count(
                source,
                "MapComplianceOperationsInventoryReadEndpoints"));

        Assert.Equal(
            1,
            Count(
                source,
                "MapComplianceOperationsOverviewEndpoints"));
    }

    [Fact]
    public void
        Settings_bundle_filters_sections_with_each_definition_view_permission()
    {
        var source =
            Compact(
                ReadRepoFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "ComplianceOperationsSettingsService.cs"));

        Assert.Contains(
            "inComplianceOperationsSettingsCatalog.Definitions",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "access.Can(definition.ViewPermission)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "_access.RequireAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "definition.ViewPermission",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Every_target_tenant_read_service_authorizes_before_tenant_resolution()
    {
        var files =
            new[]
            {
                "ComplianceOperationsInventoryOverviewService.cs",
                "ComplianceOperationsUsersReadApiService.cs",
                "ComplianceOperationsDevicesReadApiService.cs",
                "ComplianceOperationsGroupsPrivilegedReadApiService.cs",
                "ComplianceOperationsServiceAccountsSoftwareReadApiService.cs",
                "ComplianceOperationsReviewsReadApiService.cs",
                "ComplianceOperationsSettingsService.cs",
                "ComplianceOperationsOverviewReadService.cs"
            };

        foreach (var file in files)
        {
            var source =
                ReadRepoFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    file);

            var resolverMatches =
                Regex.Matches(
                    source,
                    "_resolver\\.CreateAsync\\(");

            Assert.NotEmpty(
                resolverMatches);

            foreach (
                Match resolverMatch
                in resolverMatches)
            {
                var prefix =
                    source[..resolverMatch.Index];

                Assert.True(
                    prefix.LastIndexOf(
                        "_access.RequireAsync(",
                        StringComparison.Ordinal) >=
                    0,
                    $"{file} resolves a tenant database before live Compliance Operations authority.");
            }
        }
    }

    [Fact]
    public void
        Target_read_endpoint_surfaces_are_permission_gated_non_cacheable_and_not_anonymous()
    {
        var files =
            new[]
            {
                "ComplianceOperationsAccessEndpoints.cs",
                "ComplianceOperationsInventoryReadEndpoints.cs",
                "ComplianceOperationsChangeReviewEndpoints.cs",
                "ComplianceOperationsScheduledReviewEndpoints.cs",
                "ComplianceOperationsSettingsEndpoints.cs",
                "ComplianceOperationsOverviewEndpoints.cs"
            };

        foreach (var file in files)
        {
            var source =
                ReadRepoFile(
                    "apps",
                    "arty-api",
                    "Endpoints",
                    file);

            var getCount =
                Regex.Matches(
                    source,
                    "\\.MapGet\\(")
                .Count;

            var noStoreCount =
                Regex.Matches(
                    source,
                    "no-store")
                .Count;

            var permissionCount =
                Regex.Matches(
                    source,
                    "\\.RequirePermission\\(")
                .Count;

            Assert.True(
                getCount > 0,
                $"{file} exposes no GET read surface.");

            Assert.True(
                noStoreCount >=
                    getCount,
                $"{file} does not mark every GET read path non-cacheable.");

            Assert.True(
                permissionCount >=
                    getCount,
                $"{file} does not permission-gate every GET read route.");

            Assert.DoesNotContain(
                "AllowAnonymous",
                source,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                "ResolveConnectionString",
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Provider_portfolio_remains_control_plane_only_after_comments_are_removed()
    {
        var source =
            StripComments(
                ReadRepoFile(
                    "apps",
                    "arty-api",
                    "Services",
                    "ComplianceOperations",
                    "ComplianceOperationsProviderPortfolioReadService.cs"));

        Assert.Contains(
            "P.Workspace.ViewPortfolio",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "_access.RequireAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "_controlDb",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ThirdPartyAccessGrants",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TenantDbContextResolver",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "_resolver.CreateAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TenantDbContext",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Canonical_tenant_read_projections_are_no_tracking_and_do_not_mutate()
    {
        var files =
            new[]
            {
                "ComplianceOperationsInventoryOverviewReadService.cs",
                "ComplianceOperationsUsersReadService.cs",
                "ComplianceOperationsDevicesReadService.cs",
                "ComplianceOperationsGroupsReadService.cs",
                "ComplianceOperationsPrivilegedAccessReadService.cs",
                "ComplianceOperationsServiceAccountsReadService.cs",
                "ComplianceOperationsSoftwareReadService.cs",
                "ComplianceOperationsReviewsReadService.cs"
            };

        foreach (var file in files)
        {
            var source =
                ReadRepoFile(
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "ComplianceOperations",
                    file);

            Assert.Contains(
                ".AsNoTracking()",
                source,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                "SaveChangesAsync",
                source,
                StringComparison.Ordinal);

            Assert.DoesNotContain(
                "SaveChanges(",
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Home_overview_reuses_inventory_permissions_and_does_not_fabricate_vulnerability_data()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsOverviewReadService.cs");

        Assert.Contains(
            "ComplianceOperationsInventoryOverviewReadService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Inventory.ViewOverview",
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
            "DeferredMessage",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ComplianceVulnerability",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "DbSet<Vulnerability",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "CveId",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "Cvss",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void
        Home_change_review_capabilities_remain_independently_permission_gated()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsOverviewReadService.cs");

        Assert.Contains(
            "P.ChangeReviews.Approve",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.Decline",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.ChangeReviews.BulkApprove",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanApprove",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanDecline",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanBulkApprove",
            source,
            StringComparison.Ordinal);
    }

    private static string
        StripComments(
            string source)
    {
        return Regex.Replace(
            source,
            @"/\*.*?\*/|//[^\r\n]*",
            string.Empty,
            RegexOptions.Singleline);
    }

    private static string
        Compact(
            string source) =>
        Regex.Replace(
            source,
            "\\s+",
            string.Empty);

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
        ReadRepoFile(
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