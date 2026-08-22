namespace Arty.Api.Tests.Step180;

public sealed class Step180EndpointContractTests
{
    [Fact]
    public void Organization_search_is_permissioned()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "\"/search\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Search.View",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Assessment_search_is_present()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "/assessments/{assessmentId:guid}",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Portfolio_reporting_requires_report_view()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "\"/reports/assessments\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Report.View",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Operational_export_requires_report_export()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "\"/reports/operations/export\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Report.Export",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Notification_read_surface_is_permissioned()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "\"/notifications\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Notification.View",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Notification_mutation_surface_is_permissioned()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "\"/notifications/reconcile\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Notification.Manage",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Saved_views_have_read_and_manage_boundaries()
    {
        var source =
            Endpoints();

        Assert.Contains(
            "\"/productivity/saved-views\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Productivity.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Productivity.Manage",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Pin_surface_is_present()
    {
        Assert.Contains(
            "\"/productivity/pins\"",
            Endpoints(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Recent_surface_is_present()
    {
        Assert.Contains(
            "\"/productivity/recents\"",
            Endpoints(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_step180_service_and_endpoints()
    {
        var source =
            ProgramSource();

        Assert.Contains(
            "Step180TenantService",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MapStep180Endpoints",
            source,
            StringComparison.Ordinal);
    }

    private static string Endpoints() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Endpoints",
            "Step180Endpoints.cs");

    private static string ProgramSource() =>
        ReadRepositoryFile(
            "apps",
            "arty-api",
            "Program.cs");

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps"))
        )
        {
            directory =
                directory.Parent;
        }

        if (directory is null)
        {
            throw new InvalidOperationException(
                "Repository root could not be resolved.");
        }

        var pathParts =
            new[]
            {
                directory.FullName
            }
            .Concat(parts)
            .ToArray();

        return File.ReadAllText(
            Path.Combine(pathParts));
    }
}