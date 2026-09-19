namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsSettingsReadContractTests
{
    [Fact]
    public void Settings_routes_expose_bundle_and_section_gets()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSettingsEndpoints.cs");

        Assert.Contains(
            "/api/compliance-operations/targets/{targetKind}/{targetId:guid}/settings",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "group.MapGet(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetBundleAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetSectionAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Settings_read_handlers_are_non_cacheable()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSettingsEndpoints.cs");

        Assert.True(
            Count(
                source,
                "\"no-store\"") >=
            2);
    }

    [Fact]
    public void Bundle_authorizes_before_tenant_resolution()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsSettingsService.cs");

        var segment =
            Slice(
                source,
                "GetBundleAsync(",
                "GetSectionAsync(");

        var authority =
            segment.IndexOf(
                "_access.RequireAsync",
                StringComparison.Ordinal);

        var tenant =
            segment.IndexOf(
                "_resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            authority >= 0);

        Assert.True(
            tenant >
            authority);
    }

    [Fact]
    public void Section_read_authorizes_before_tenant_resolution()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsSettingsService.cs");

        var segment =
            Slice(
                source,
                "GetSectionAsync(",
                "UpdateSectionAsync(");

        var authority =
            segment.IndexOf(
                "_access.RequireAsync",
                StringComparison.Ordinal);

        var tenant =
            segment.IndexOf(
                "_resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            authority >= 0);

        Assert.True(
            tenant >
            authority);
    }

    [Fact]
    public void Bundle_filters_sections_by_each_granular_view_permission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsSettingsService.cs");

        var segment =
            Slice(
                source,
                "GetBundleAsync(",
                "GetSectionAsync(");

        Assert.Contains(
            "ComplianceOperationsSettingsCatalog",
            segment,
            StringComparison.Ordinal);

        Assert.Contains(
            "definition.ViewPermission",
            segment,
            StringComparison.Ordinal);

        Assert.Contains(
            "access.Can(definition.ViewPermission)",
            segment,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Individual_section_uses_its_canonical_view_permission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsSettingsService.cs");

        var segment =
            Slice(
                source,
                "GetSectionAsync(",
                "UpdateSectionAsync(");

        Assert.Contains(
            "definition.ViewPermission",
            segment,
            StringComparison.Ordinal);

        Assert.Contains(
            ".GetSectionAsync(",
            segment,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Tenant_settings_read_preserves_defaults_versions_and_concurrency_without_mutation()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSettingsTenantService.cs");

        var segment =
            Slice(
                source,
                "GetSectionAsync(",
                "SaveSectionAsync(");

        Assert.Contains(
            ".AsNoTracking()",
            segment,
            StringComparison.Ordinal);

        Assert.Contains(
            "DefaultResponse(",
            segment,
            StringComparison.Ordinal);

        Assert.Contains(
            "Project(",
            segment,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "SaveChangesAsync",
            segment,
            StringComparison.Ordinal);

        var catalog =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "ComplianceOperations",
                "ComplianceOperationsSettingsCatalog.cs");

        Assert.Contains(
            "ViewPermission",
            catalog,
            StringComparison.Ordinal);

        Assert.Contains(
            "ManagePermission",
            catalog,
            StringComparison.Ordinal);
    }

    private static string Slice(
        string source,
        string startMarker,
        string endMarker)
    {
        var start =
            source.IndexOf(
                startMarker,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        var end =
            source.IndexOf(
                endMarker,
                start + startMarker.Length,
                StringComparison.Ordinal);

        Assert.True(
            end > start);

        return source.Substring(
            start,
            end - start);
    }

    private static int Count(
        string source,
        string value)
    {
        var result =
            0;

        var start =
            0;

        while (
            (
                start =
                    source.IndexOf(
                        value,
                        start,
                        StringComparison.Ordinal)
            ) >=
            0)
        {
            result++;

            start +=
                value.Length;
        }

        return result;
    }

    private static string ReadRepositoryFile(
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