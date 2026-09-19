using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsProviderPortfolioReadTests
{
    private static readonly DateTime Now =
        new(
            2026,
            9,
            19,
            18,
            0,
            0,
            DateTimeKind.Utc);

    [Fact]
    public void Current_provider_delegation_is_visible()
    {
        var scenario =
            Scenario();

        Assert.True(
            ComplianceOperationsProviderPortfolioRules
                .IsCurrentProviderDelegation(
                    scenario.Grant,
                    scenario.Provider.Id,
                    scenario.UserId,
                    Now));
    }

    [Fact]
    public void Revoked_grant_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Grant.RevokedAtUtc =
            Now.AddMinutes(-1);

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Expired_grant_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Grant.ExpiresAtUtc =
            Now;

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Future_grant_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Grant.EffectiveFromUtc =
            Now.AddMinutes(1);

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Revoked_provider_client_relationship_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Relationship.RevokedAtUtc =
            Now.AddMinutes(-1);

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Wrong_relationship_shape_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Relationship.SourceOrganizationId =
            Guid.NewGuid();

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Assessment_scoped_grant_is_not_a_provider_portfolio_workspace()
    {
        var scenario =
            Scenario();

        scenario.Grant.AssessmentId =
            Guid.NewGuid();

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Grant_without_compliance_workspace_view_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Role.RolePermissions.Clear();

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Inactive_target_organization_is_hidden()
    {
        var scenario =
            Scenario();

        scenario.Target.IsActive =
            false;

        Assert.False(
            Visible(
                scenario));
    }

    [Fact]
    public void Projected_permissions_are_canonical_compliance_operations_permissions_only()
    {
        var scenario =
            Scenario();

        var unrelated =
            new Permission
            {
                Name =
                    ArtyPermissions.Organization.View,
                Module =
                    "organization"
            };

        scenario.Role.RolePermissions.Add(
            new RolePermission
            {
                Role =
                    scenario.Role,
                RoleId =
                    scenario.Role.Id,
                Permission =
                    unrelated,
                PermissionId =
                    unrelated.Id
            });

        var permissions =
            ComplianceOperationsProviderPortfolioRules
                .EffectiveComplianceOperationsPermissions(
                    scenario.Grant);

        Assert.Contains(
            P.Workspace.View,
            permissions);

        Assert.DoesNotContain(
            ArtyPermissions.Organization.View,
            permissions);

        Assert.All(
            permissions,
            permission =>
                Assert.NotNull(
                    ComplianceOperationsPermissionCatalog
                        .Find(
                            permission)));
    }

    private static bool Visible(
        PortfolioScenario scenario) =>
        ComplianceOperationsProviderPortfolioRules
            .IsCurrentProviderDelegation(
                scenario.Grant,
                scenario.Provider.Id,
                scenario.UserId,
                Now);

    private static PortfolioScenario Scenario()
    {
        var userId =
            Guid.NewGuid()
                .ToString(
                    "D");

        var provider =
            new Organization
            {
                Name =
                    "Provider",
                Slug =
                    "provider-" +
                    Guid.NewGuid()
                        .ToString("N"),
                IsActive =
                    true
            };

        var target =
            new Organization
            {
                Name =
                    "Client",
                Slug =
                    "client-" +
                    Guid.NewGuid()
                        .ToString("N"),
                IsActive =
                    true
            };

        var relationship =
            new OrganizationRelationship
            {
                SourceOrganizationId =
                    provider.Id,
                SourceOrganization =
                    provider,
                TargetOrganizationId =
                    target.Id,
                TargetOrganization =
                    target,
                RelationshipType =
                    OrganizationRelationshipType.ProviderClient,
                IsActive =
                    true,
                EffectiveFromUtc =
                    Now.AddDays(-30)
            };

        var role =
            new ArtyRole
            {
                Name =
                    "Compliance Operations Client Viewer",
                Scope =
                    "Organization"
            };

        AddPermission(
            role,
            P.Workspace.View);

        AddPermission(
            role,
            P.Users.View);

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId =
                    userId,
                TargetOrganizationId =
                    target.Id,
                TargetOrganization =
                    target,
                ActorOrganizationId =
                    provider.Id,
                ActorOrganization =
                    provider,
                OrganizationRelationshipId =
                    relationship.Id,
                OrganizationRelationship =
                    relationship,
                RoleId =
                    role.Id,
                Role =
                    role,
                AccessPath =
                    AccessPath.ProviderDelegated,
                IsActive =
                    true,
                EffectiveFromUtc =
                    Now.AddDays(-7)
            };

        return new(
            userId,
            provider,
            target,
            relationship,
            role,
            grant);
    }

    private static void AddPermission(
        ArtyRole role,
        string permissionName)
    {
        var permission =
            new Permission
            {
                Name =
                    permissionName,
                Module =
                    "ComplianceOperations"
            };

        role.RolePermissions.Add(
            new RolePermission
            {
                Role =
                    role,
                RoleId =
                    role.Id,
                Permission =
                    permission,
                PermissionId =
                    permission.Id
            });
    }

    private sealed record PortfolioScenario(
        string UserId,
        Organization Provider,
        Organization Target,
        OrganizationRelationship Relationship,
        ArtyRole Role,
        ThirdPartyAccessGrant Grant);
}