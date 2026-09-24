using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsClassificationGovernanceEndpointContractTests
{
    [Fact]
    public void
        Classification_endpoints_are_organization_scoped_and_permission_specific()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsClassificationGovernanceEndpoints.cs");

        Assert.Contains(
            "/api/organizations/{organizationId:guid}/compliance-operations",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/users/{userId:guid}/classification",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/devices/{deviceId:guid}/classification",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Users.Classify",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Devices.Classify",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Classification_endpoint_reauthorizes_before_opening_tenant_database()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsClassificationGovernanceEndpoints.cs");

        var accessIndex =
            source.IndexOf(
                "await accessService.RequireAsync(",
                StringComparison.Ordinal);

        var resolverIndex =
            source.IndexOf(
                "await resolver.CreateAsync(",
                StringComparison.Ordinal);

        Assert.True(
            accessIndex >= 0);

        Assert.True(
            resolverIndex > accessIndex);
    }

    [Fact]
    public void
        Service_accounts_do_not_receive_a_duplicate_classification_endpoint()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsClassificationGovernanceEndpoints.cs");

        var service =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsClassificationGovernanceService.cs");

        Assert.DoesNotContain(
            "service-accounts",
            endpoint,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "ComplianceServiceAccountProfile",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Program_registers_classification_governance_endpoint()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "app.MapComplianceOperationsClassificationGovernanceEndpoints();",
            program,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        User_and_device_detail_overviews_publish_concurrency_tokens()
    {
        var user =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsUserDetailReadService.cs");

        var device =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsDeviceDetailReadService.cs");

        Assert.Contains(
            "Guid ConcurrencyToken",
            user,
            StringComparison.Ordinal);

        Assert.Contains(
            "user.ConcurrencyToken",
            user,
            StringComparison.Ordinal);

        Assert.Contains(
            "Guid ConcurrencyToken",
            device,
            StringComparison.Ordinal);

        Assert.Contains(
            "device.ConcurrencyToken",
            device,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        External_assessor_target_shape_is_fail_closed()
    {
        var target =
            Guid.NewGuid();

        var current =
            new ActiveSecurityContext(
                Guid.NewGuid(),
                target,
                null,
                null,
                AccessPath.ExternalGrant,
                AccessDesignation.Assessor,
                Guid.NewGuid(),
                ArtyPermissions.All
                    .ToHashSet(
                        StringComparer.Ordinal));

        Assert.False(
            ComplianceOperationsTargetPolicy.Matches(
                current,
                new ComplianceOperationsTarget(
                    ComplianceOperationsTarget.Organization,
                    target)));
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !File.Exists(
                Path.Combine(
                    directory.FullName,
                    "ArtyCompliance.sln"))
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

        var path =
            segments.Aggregate(
                directory.FullName,
                Path.Combine);

        return File.ReadAllText(
            path);
    }
}