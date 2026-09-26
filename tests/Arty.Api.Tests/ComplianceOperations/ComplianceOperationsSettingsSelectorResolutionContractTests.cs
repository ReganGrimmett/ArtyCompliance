using System;
using System.IO;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSettingsSelectorResolutionContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    private static readonly string Endpoints =
        Read(
            "apps",
            "arty-api",
            "Endpoints",
            "ComplianceOperationsSettingsEndpoints.cs");

    private static readonly string Selector =
        Read(
            "apps",
            "arty-api",
            "Services",
            "ComplianceOperations",
            "ComplianceOperationsSettingsSelectorService.cs");

    [Fact]
    public void Principal_and_inventory_selectors_accept_exact_ids()
    {
        Assert.True(
            Count(
                Endpoints,
                "string? ids,") >=
            2);

        Assert.Contains(
            "NormalizeIds(",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "selector.ids_invalid",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Exact_principal_resolution_remains_manage_authorized()
    {
        Assert.Contains(
            "await RequireManageAsync(",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "AllowedOrganizationsAsync(",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "exactUserIds.Contains(",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "exactIds.Contains(",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Exact_inventory_resolution_remains_inventory_permission_scoped()
    {
        Assert.Contains(
            "P.Users.View",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Devices.View",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireSameContext(",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Exact_source_connection_resolution_requires_complete_pair()
    {
        Assert.Contains(
            "Guid? connectionId = null",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid? connectionVersionId = null",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "connection_identity_incomplete",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.ArtimationConnectionId ==",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.Id ==",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Exact_source_connection_resolution_preserves_executable_connection_validation()
    {
        Assert.Contains(
            "ComplianceMicrosoftConnectionTenantService",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveAsync(",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "P.Sources.Configure",
            Selector,
            StringComparison.Ordinal);
    }

    private static int Count(
        string source,
        string marker)
    {
        var count = 0;
        var index = 0;

        while (true)
        {
            index =
                source.IndexOf(
                    marker,
                    index,
                    StringComparison.Ordinal);

            if (index < 0)
            {
                return count;
            }

            count++;
            index += marker.Length;
        }
    }

    private static string Read(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    Root
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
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
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be resolved.");
    }
}
