using Arty.Application.ComplianceOperations;
using Arty.Application.Security;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSoftwareGovernanceEndpointContractTests
{
    [Fact]
    public void
        Endpoints_expose_product_version_exception_and_unauthorized_permissions()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSoftwareGovernanceEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/compliance-operations/software",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/products/{softwareProductId:guid}/authorize",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/products/{softwareProductId:guid}/exception",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/products/{softwareProductId:guid}/unauthorized",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/versions/{softwareVersionId:guid}/authorize",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/versions/{softwareVersionId:guid}/exception",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/versions/{softwareVersionId:guid}/unauthorized",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Software.AuthorizeProduct",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Software.AuthorizeVersion",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Software.MarkUnauthorized",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EnforceTargetOrganizationBoundary",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Control_plane_authorization_precedes_tenant_database_access()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsSoftwareGovernanceEndpoints.cs");

        var accessIndex =
            source.IndexOf(
                "await accessService.RequireAsync",
                StringComparison.Ordinal);

        var databaseIndex =
            source.IndexOf(
                "await resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            accessIndex >= 0);

        Assert.True(
            databaseIndex > accessIndex);
    }

    [Fact]
    public void
        Lifecycle_enforces_target_permission_settings_concurrency_and_history()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsSoftwareGovernanceService.cs");

        foreach (
            var required in new[]
            {
                "ComplianceOperationsTargetPolicy.CanUse",
                "definition.RequiredPermissions.Any",
                "current.Permissions.Contains",
                "P.Software.AuthorizeProduct",
                "P.Software.AuthorizeVersion",
                "P.Software.MarkUnauthorized",
                "VersionLevelApprovalEnabled",
                "AllowExceptions",
                "ExpectedConcurrencyToken",
                "ComplianceSoftwareGovernanceHistory",
                "ActorOrganizationId",
                "AccessGrantId",
                "DbUpdateConcurrencyException"
            })
        {
            Assert.Contains(
                required,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void
        Program_maps_software_governance_endpoints()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "app.MapComplianceOperationsSoftwareGovernanceEndpoints();",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Mark_unauthorized_retains_canonical_finding_dependency_ceiling()
    {
        var definition =
            ComplianceOperationsPermissionCatalog.Find(
                ArtyPermissions.ComplianceOperations
                    .Software.MarkUnauthorized);

        Assert.NotNull(
            definition);

        Assert.Contains(
            ArtyPermissions.Finding.View,
            definition!.RequiredPermissions);

        Assert.Contains(
            ArtyPermissions.Finding.Create,
            definition.RequiredPermissions);
    }

    private static string ReadRepoFile(
        params string[] segments)
    {
        var path =
            segments.Aggregate(
                FindRepoRoot(),
                Path.Combine);

        Assert.True(
            File.Exists(
                path),
            $"Repository file not found: {path}");

        return File.ReadAllText(
            path);
    }

    private static string FindRepoRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps")))
        {
            directory =
                directory.Parent;
        }

        Assert.NotNull(
            directory);

        return directory!.FullName;
    }
}