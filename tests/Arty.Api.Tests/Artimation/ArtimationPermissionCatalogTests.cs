using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationPermissionCatalogTests
{
    [Fact]
    public void Granular_permission_catalog_has_exact_40_keys()
    {
        var expected =
            ExpectedGranular();

        Assert.Equal(
            40,
            expected.Length);

        Assert.Equal(
            40,
            expected
                .Distinct(
                    StringComparer.Ordinal)
                .Count());

        Assert.Equal(
            expected
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal),
            ArtimationPermissionCatalog
                .GranularPermissions);
    }

    [Fact]
    public void Granular_permissions_are_registered_in_canonical_catalog()
    {
        foreach (
            var permission in
            ExpectedGranular())
        {
            Assert.True(
                ArtyPermissions.IsDefined(
                    permission));

            Assert.True(
                ArtimationPermissionCatalog
                    .IsDefined(
                        permission));
        }
    }

    [Fact]
    public void Legacy_permissions_remain_known_but_are_not_granular()
    {
        foreach (
            var legacy in
            new[]
            {
                P.View,
                P.Execute,
                P.Manage,
                P.Cancel
            })
        {
            Assert.True(
                ArtyPermissions.IsDefined(
                    legacy));

            Assert.False(
                ArtimationPermissionCatalog
                    .IsDefined(
                        legacy));
        }
    }

    [Fact]
    public void External_grant_ceiling_excludes_all_granular_permissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                ExpectedGranular());

        Assert.DoesNotContain(
            effective,
            permission =>
                ArtimationPermissionCatalog
                    .IsDefined(
                        permission));
    }

    [Fact]
    public void Permission_catalog_is_exact_and_case_sensitive()
    {
        Assert.True(
            ArtimationPermissionCatalog
                .IsDefined(
                    P.Runs.View));

        Assert.False(
            ArtimationPermissionCatalog
                .IsDefined(
                    P.Runs.View
                        .ToUpperInvariant()));

        Assert.False(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        "*",
                        "artimation.*",
                        P.Runs.View
                            .ToUpperInvariant()
                    },
                    P.Runs.View));
    }

    [Fact]
    public void Bulk_collection_requires_collect_and_bulk_permissions()
    {
        Assert.False(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        P.Collection.BulkCollect
                    },
                    P.Collection.BulkCollect));

        Assert.True(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        P.Collection.Collect,
                        P.Collection.BulkCollect
                    },
                    P.Collection.BulkCollect));
    }

    [Fact]
    public void Evidence_download_requires_view_and_download_permissions()
    {
        Assert.False(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        P.Evidence.Download
                    },
                    P.Evidence.Download));

        Assert.True(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        P.Evidence.View,
                        P.Evidence.Download
                    },
                    P.Evidence.Download));
    }

    [Fact]
    public void Audit_export_requires_view_and_export_permissions()
    {
        Assert.False(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        P.Audit.Export
                    },
                    P.Audit.Export));

        Assert.True(
            ArtimationPermissionCatalog
                .IsGranted(
                    new[]
                    {
                        P.Audit.View,
                        P.Audit.Export
                    },
                    P.Audit.Export));
    }

    [Fact]
    public void Bundles_only_contain_granular_permissions()
    {
        Assert.Equal(
            8,
            ArtimationPermissionCatalog
                .Bundles.Count);

        Assert.Equal(
            8,
            ArtimationPermissionCatalog
                .Bundles
                .Select(
                    value =>
                        value.StableKey)
                .Distinct(
                    StringComparer.Ordinal)
                .Count());

        foreach (
            var bundle in
            ArtimationPermissionCatalog
                .Bundles)
        {
            foreach (
                var permission in
                bundle.Permissions)
            {
                Assert.True(
                    ArtimationPermissionCatalog
                        .IsDefined(
                            permission));
            }
        }
    }

    [Fact]
    public void Runner_administration_is_only_in_privileged_runner_bundle()
    {
        var runnerAdmin =
            Assert.Single(
                ArtimationPermissionCatalog
                    .Bundles,
                bundle =>
                    string.Equals(
                        bundle.StableKey,
                        "runner-admin",
                        StringComparison.Ordinal));

        Assert.Contains(
            P.Runner.Admin,
            runnerAdmin.Permissions);

        foreach (
            var bundle in
            ArtimationPermissionCatalog
                .Bundles.Where(
                    value =>
                        !string.Equals(
                            value.StableKey,
                            "runner-admin",
                            StringComparison.Ordinal)))
        {
            Assert.DoesNotContain(
                P.Runner.Admin,
                bundle.Permissions);
        }
    }

    private static string[] ExpectedGranular() =>
        new[]
        {
            P.Automation.View,
            P.Automation.Edit,
            P.Automation.Publish,
            P.Automation.Activate,
            P.Automation.Deactivate,
            P.Script.View,
            P.Script.Create,
            P.Script.Edit,
            P.Script.Validate,
            P.Script.Test,
            P.Script.Publish,
            P.Script.Retire,
            P.Script.Execute,
            P.Connection.View,
            P.Connection.Create,
            P.Connection.Validate,
            P.Connection.Publish,
            P.Connection.Activate,
            P.Connection.Disable,
            P.Connection.Retire,
            P.Validation.Manage,
            P.Validation.Test,
            P.Schedule.Manage,
            P.Schedule.Pause,
            P.Schedule.Resume,
            P.Collection.Collect,
            P.Collection.BulkCollect,
            P.Runs.View,
            P.Runs.ViewDiagnostics,
            P.Runs.Cancel,
            P.Runs.Retry,
            P.Runs.Rerun,
            P.HumanReview.View,
            P.HumanReview.Continue,
            P.HumanReview.Reject,
            P.Evidence.View,
            P.Evidence.Download,
            P.Audit.View,
            P.Audit.Export,
            P.Runner.Admin
        };
}
