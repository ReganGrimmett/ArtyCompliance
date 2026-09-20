using System;
using System.IO;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSettingsSelectorEndpointContractTests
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
    public void Settings_selector_routes_are_section_scoped()
    {
        Assert.Contains(
            "/{sectionKey}/selectors/principals",
            Endpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "/{sectionKey}/selectors/inventory",
            Endpoints,
            StringComparison.Ordinal);

        Assert.Contains(
            "/{sectionKey}/selectors/source-connections",
            Endpoints,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Selector_responses_are_no_store()
    {
        Assert.True(
            Count(
                Endpoints,
                "http.Response.Headers.CacheControl") >=
            5);

        Assert.Contains(
            "\"no-store\"",
            Endpoints,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Principal_selector_requires_exact_section_manage_authority()
    {
        Assert.Contains(
            "definition.ManagePermission",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireManageAsync(",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Principal_selector_limits_users_to_allowed_active_memberships()
    {
        Assert.Contains(
            "_controlDb.OrganizationMemberships",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.Organization.IsActive",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.User.IsActive",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ProviderDelegated",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Inventory_selector_is_target_scoped_and_excludes_deleted_objects()
    {
        Assert.Contains(
            "db.Set<ComplianceUser>()",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.Set<ComplianceDevice>()",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.TargetOrganizationId ==",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "!value.IsDeleted",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Inventory_selector_requires_corresponding_inventory_view_authority()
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
    public void Source_connection_selector_requires_sources_configure()
    {
        Assert.Contains(
            "P.Sources.Configure",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftConnectionTenantService",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Selector_does_not_project_connection_credentials()
    {
        Assert.DoesNotContain(
            "CredentialReference",
            Selector,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ApprovedScopesJson",
            Selector,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ApprovedHostsJson",
            Selector,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Selector_blocks_external_grant_and_assessment_scoped_management()
    {
        Assert.Contains(
            "AccessPath.ExternalGrant",
            Selector,
            StringComparison.Ordinal);

        Assert.Contains(
            "AssessmentId.HasValue",
            Selector,
            StringComparison.Ordinal);
    }

    private static int Count(
        string value,
        string marker)
    {
        var count =
            0;

        var index =
            0;

        while (
            (
                index =
                    value.IndexOf(
                        marker,
                        index,
                        StringComparison.Ordinal)
            ) >= 0)
        {
            count++;
            index += marker.Length;
        }

        return count;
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
            "Repository root could not be located.");
    }
}