namespace Arty.Api.Tests.Frameworks;

public sealed class FrameworkDrilldownEndpointContractTests
{
    [Fact]
    public void
        Framework_group_is_target_bounded_and_registers_drilldown()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.cs");

        Assert.Contains(
            "STEP238HB_FRAMEWORK_TARGET_ORGANIZATION_BOUNDARY",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MapFrameworkDrilldownEndpoints",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Drilldown_defines_five_get_routes_all_protected_by_framework_view()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.Drilldown.cs");

        foreach (var route in new[]
        {
            "/{frameworkId:guid}/workspace",
            "/{frameworkId:guid}/versions/{versionId:guid}/hierarchy",
            "/{frameworkId:guid}/versions/{versionId:guid}/nodes/{nodeId:guid}",
            "/{frameworkId:guid}/versions/{versionId:guid}/relationships",
            "/{frameworkId:guid}/versions/{versionId:guid}/usage"
        })
        {
            Assert.Contains(
                route,
                source,
                StringComparison.Ordinal);
        }

        Assert.Equal(
            5,
            Count(
                source,
                "group.MapGet("));

        Assert.Equal(
            5,
            Count(
                source,
                "ArtyPermissions.Framework.View"));
    }

    [Fact]
    public void
        Legacy_full_version_endpoint_remains_available_for_existing_consumers()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.cs");

        Assert.Contains(
            "\"/{frameworkId:guid}/versions/{versionId:guid}\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetFrameworkVersionAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ToVersionDetail",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Drilldown_is_read_only_and_exposes_source_provenance_contract()
    {
        var endpointSource =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "FrameworksEndpoints.Drilldown.cs");

        var contracts =
            ReadRepositoryFile(
                "shared",
                "Arty.Contracts",
                "Frameworks",
                "FrameworkDrilldownContracts.cs");

        Assert.DoesNotContain(
            "MapPost(",
            endpointSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "MapPut(",
            endpointSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "MapDelete(",
            endpointSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Framework.Manage",
            endpointSource,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Framework.Publish",
            endpointSource,
            StringComparison.Ordinal);

        foreach (var field in new[]
        {
            "LogicalNodeId",
            "Discussion",
            "FurtherDiscussion",
            "SourceDocument",
            "SourceVersion",
            "SourcePublication",
            "SourceUrl",
            "SourceSha256",
            "SourceReference",
            "SourcePageStart",
            "SourcePageEnd",
            "ObjectiveSourcePage",
            "DiscussionSourcePage",
            "FurtherDiscussionSourcePageStart",
            "FurtherDiscussionSourcePageEnd",
            "TotalCount",
            "Page",
            "PageSize"
        })
        {
            Assert.Contains(
                field,
                contracts,
                StringComparison.Ordinal);
        }
    }

    private static int Count(
        string source,
        string value)
    {
        var count =
            0;

        var index =
            0;

        while (
            (
                index =
                    source.IndexOf(
                        value,
                        index,
                        StringComparison.Ordinal)
            ) >= 0)
        {
            count++;

            index +=
                value.Length;
        }

        return count;
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var solution =
                Path.Combine(
                    directory.FullName,
                    "ArtyCompliance.sln");

            if (File.Exists(
                    solution))
            {
                return
                    File.ReadAllText(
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

        throw new InvalidOperationException(
            "Repository root could not be located from the test output directory.");
    }
}