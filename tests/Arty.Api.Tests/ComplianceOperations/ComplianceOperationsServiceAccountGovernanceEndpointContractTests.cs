using Arty.Application.Security;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountGovernanceEndpointContractTests
{
    [Fact]
    public void Endpoints_expose_distinct_confirm_and_exclude_permissions()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsServiceAccountGovernanceEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/compliance-operations/service-accounts",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/{serviceAccountProfileId:guid}/confirm",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/{serviceAccountProfileId:guid}/not-service-account",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ServiceAccounts.Confirm",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ServiceAccounts.Exclude",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EnforceTargetOrganizationBoundary",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Govern_endpoint_uses_dedicated_permission_and_metadata_contract()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsServiceAccountGovernanceEndpoints.cs");

        Assert.Contains(
            "/{serviceAccountProfileId:guid}/govern",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ServiceAccounts.Govern",
            source,
            StringComparison.Ordinal);

        foreach (
            var expected in new[]
            {
                "GovernComplianceServiceAccountRequest",
                "ExpectedConcurrencyToken",
                "Purpose",
                "BusinessOwnerUserId",
                "TechnicalOwnerUserId",
                "AssociatedApplicationService",
                "InteractiveSignInAllowed",
                "ExpectedPrivilegeLevel",
                "ExpectedSystems",
                "ExpirationOrReviewDateUtc",
                "ReviewCadence",
                "NextReviewAtUtc",
                "Notes",
                "ExceptionJustification",
                "Reason"
            })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }
    }
    [Fact]
    public void Control_plane_authorization_precedes_tenant_database_access()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsServiceAccountGovernanceEndpoints.cs");

        var authorization =
            source.IndexOf(
                "accessService.RequireAsync",
                StringComparison.Ordinal);

        var tenantDatabase =
            source.IndexOf(
                "resolver.CreateAsync",
                StringComparison.Ordinal);

        Assert.True(
            authorization >= 0);

        Assert.True(
            tenantDatabase > authorization);
    }

    [Fact]
    public void Lifecycle_revalidates_target_permissions_concurrency_and_history()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsServiceAccountGovernanceService.cs");

        foreach (
            var expected in new[]
            {
                "ComplianceOperationsTargetPolicy.CanUse",
                "RequiredPermissions.Any",
                "ExpectedConcurrencyToken",
                "service-account.concurrency.stale",
                "ComplianceServiceAccountClassificationHistory",
                ".ServiceAccounts.Confirm",
                ".ServiceAccounts.Exclude",
                ".Confirmed",
                ".NotServiceAccount"
            })
        {
            Assert.Contains(
                expected,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Program_maps_service_account_governance_endpoints()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "MapComplianceOperationsServiceAccountGovernanceEndpoints",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] segments)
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

        var path =
            segments.Aggregate(
                directory!.FullName,
                Path.Combine);

        Assert.True(
            File.Exists(
                path),
            $"Repository file not found: {path}");

        return File.ReadAllText(
            path);
    }
}