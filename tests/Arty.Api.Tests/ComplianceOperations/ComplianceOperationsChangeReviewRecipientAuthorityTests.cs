using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsChangeReviewRecipientAuthorityTests
{
    [Fact]
    public async Task
        Direct_user_with_subject_view_authority_is_eligible()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var role =
            AddRole(
                db,
                "Direct reviewer",
                DirectUserPermissions());

        var user =
            AddMembership(
                db,
                target,
                role,
                active:
                    true);

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        var eligible =
            await authority
                .IsEligibleExplicitUserAsync(
                    UserPrincipal(
                        target.Id,
                        user.Id),
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users);

        Assert.True(
            eligible);
    }

    [Fact]
    public async Task
        Direct_user_without_subject_view_authority_is_ineligible()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var role =
            AddRole(
                db,
                "Insufficient direct reviewer",
                new[]
                {
                    P.Workspace.View,
                    P.ChangeReviews.View
                });

        var user =
            AddMembership(
                db,
                target,
                role,
                active:
                    true);

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        var eligible =
            await authority
                .IsEligibleExplicitUserAsync(
                    UserPrincipal(
                        target.Id,
                        user.Id),
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users);

        Assert.False(
            eligible);
    }

    [Fact]
    public async Task
        Inactive_direct_user_is_preserved_as_configuration_but_not_eligible()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var role =
            AddRole(
                db,
                "Direct reviewer",
                DirectUserPermissions());

        var user =
            AddMembership(
                db,
                target,
                role,
                active:
                    false);

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        var resolved =
            await authority
                .ResolveEligibleUsersAsync(
                    new[]
                    {
                        UserPrincipal(
                            target.Id,
                            user.Id)
                    },
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users);

        Assert.Empty(
            resolved);
    }

    [Fact]
    public async Task
        Provider_user_with_live_grant_relationship_and_permissions_is_eligible()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var provider =
            AddOrganization(
                db,
                "Provider");

        var providerMembershipRole =
            AddRole(
                db,
                "Provider membership",
                []);

        var grantRole =
            AddRole(
                db,
                "Delegated Change Review viewer",
                DirectUserPermissions());

        var user =
            AddMembership(
                db,
                provider,
                providerMembershipRole,
                active:
                    true);

        AddProviderGrant(
            db,
            user,
            provider,
            target,
            grantRole);

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        var eligible =
            await authority
                .IsEligibleExplicitUserAsync(
                    UserPrincipal(
                        provider.Id,
                        user.Id),
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users);

        Assert.True(
            eligible);
    }

    [Fact]
    public async Task
        Provider_user_with_revoked_grant_is_ineligible()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var provider =
            AddOrganization(
                db,
                "Provider");

        var membershipRole =
            AddRole(
                db,
                "Provider membership",
                []);

        var grantRole =
            AddRole(
                db,
                "Delegated Change Review viewer",
                DirectUserPermissions());

        var user =
            AddMembership(
                db,
                provider,
                membershipRole,
                active:
                    true);

        var grant =
            AddProviderGrant(
                db,
                user,
                provider,
                target,
                grantRole);

        grant.RevokedAtUtc =
            DateTime.UtcNow;

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        Assert.False(
            await authority
                .IsEligibleExplicitUserAsync(
                    UserPrincipal(
                        provider.Id,
                        user.Id),
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users));
    }

    [Fact]
    public async Task
        Provider_user_with_expired_relationship_is_ineligible()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var provider =
            AddOrganization(
                db,
                "Provider");

        var membershipRole =
            AddRole(
                db,
                "Provider membership",
                []);

        var grantRole =
            AddRole(
                db,
                "Delegated Change Review viewer",
                DirectUserPermissions());

        var user =
            AddMembership(
                db,
                provider,
                membershipRole,
                active:
                    true);

        var grant =
            AddProviderGrant(
                db,
                user,
                provider,
                target,
                grantRole);

        grant.OrganizationRelationship!
            .ExpiresAtUtc =
            DateTime.UtcNow
                .AddMinutes(-1);

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        Assert.False(
            await authority
                .IsEligibleExplicitUserAsync(
                    UserPrincipal(
                        provider.Id,
                        user.Id),
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users));
    }

    [Fact]
    public async Task
        Provider_role_expansion_returns_only_users_with_live_delegated_authority()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var provider =
            AddOrganization(
                db,
                "Provider");

        var routingRole =
            AddRole(
                db,
                "Configured provider reviewers",
                []);

        var grantRole =
            AddRole(
                db,
                "Delegated Change Review viewer",
                DirectUserPermissions());

        var eligibleUser =
            AddMembership(
                db,
                provider,
                routingRole,
                active:
                    true);

        var noGrantUser =
            AddMembership(
                db,
                provider,
                routingRole,
                active:
                    true);

        AddProviderGrant(
            db,
            eligibleUser,
            provider,
            target,
            grantRole);

        await db.SaveChangesAsync();

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        var resolved =
            await authority
                .ResolveEligibleUsersAsync(
                    new[]
                    {
                        RolePrincipal(
                            provider.Id,
                            routingRole.Id)
                    },
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users);

        Assert.Equal(
            eligibleUser.Id,
            Assert.Single(
                resolved));

        Assert.DoesNotContain(
            noGrantUser.Id,
            resolved);
    }

    [Fact]
    public async Task
        Unsupported_principal_kind_fails_closed()
    {
        await using var db =
            CreateDb();

        var target =
            AddOrganization(
                db,
                "Target");

        var authority =
            new ComplianceChangeReviewRecipientAuthority(
                db);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
            () =>
                authority.ResolveEligibleUsersAsync(
                    new[]
                    {
                        new
                            ComplianceSettingsPrincipalReference
                            {
                                Kind =
                                    "Unsupported",

                                OrganizationId =
                                    target.Id,

                                Id =
                                    Guid.NewGuid()
                            }
                    },
                    target.Id,
                    ComplianceOperationsChangeCategories
                        .Users));
    }

    private static string[]
        DirectUserPermissions() =>
    [
        P.Workspace.View,
        P.ChangeReviews.View,
        P.Users.View
    ];

    private static
        ComplianceSettingsPrincipalReference
        UserPrincipal(
            Guid organizationId,
            Guid userId) =>
        new()
        {
            Kind =
                ComplianceSettingsPrincipalKinds.User,

            OrganizationId =
                organizationId,

            Id =
                userId
        };

    private static
        ComplianceSettingsPrincipalReference
        RolePrincipal(
            Guid organizationId,
            Guid roleId) =>
        new()
        {
            Kind =
                ComplianceSettingsPrincipalKinds.Role,

            OrganizationId =
                organizationId,

            Id =
                roleId
        };

    private static Organization
        AddOrganization(
            ArtyDbContext db,
            string name)
    {
        var value =
            new Organization
            {
                Name =
                    name,

                Slug =
                    $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}",

                IsActive =
                    true
            };

        db.Organizations.Add(
            value);

        return value;
    }

    private static ArtyRole
        AddRole(
            ArtyDbContext db,
            string name,
            IEnumerable<string>
                permissionNames)
    {
        var role =
            new ArtyRole
            {
                Name =
                    $"{name}-{Guid.NewGuid():N}",

                Description =
                    "Step 240EE recipient authority test role",

                Scope =
                    "Organization"
            };

        db.ArtyRoles.Add(
            role);

        foreach (
            var permissionName
            in permissionNames)
        {
            var permission =
                new Permission
                {
                    Name =
                        permissionName,

                    Module =
                        "ComplianceOperations",

                    Description =
                        "Step 240EE test permission"
                };

            var rolePermission =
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
                };

            role.RolePermissions.Add(
                rolePermission);

            db.Permissions.Add(
                permission);

            db.RolePermissions.Add(
                rolePermission);
        }

        return role;
    }

    private static UserIdentity
        AddMembership(
            ArtyDbContext db,
            Organization organization,
            ArtyRole role,
            bool active)
    {
        var userId =
            Guid.NewGuid();

        var user =
            new User
            {
                Id =
                    userId.ToString("D"),

                Email =
                    $"{userId:N}@example.invalid",

                DisplayName =
                    "Step 240EE reviewer",

                IsActive =
                    active
            };

        var membership =
            new OrganizationMembership
            {
                UserId =
                    user.Id,

                OrganizationId =
                    organization.Id,

                RoleId =
                    role.Id,

                User =
                    user,

                Organization =
                    organization,

                Role =
                    role
            };

        db.Users.Add(
            user);

        db.OrganizationMemberships.Add(
            membership);

        return new(
            userId,
            user,
            membership);
    }

    private static ThirdPartyAccessGrant
        AddProviderGrant(
            ArtyDbContext db,
            UserIdentity user,
            Organization provider,
            Organization target,
            ArtyRole grantRole)
    {
        var relationship =
            new OrganizationRelationship
            {
                SourceOrganizationId =
                    provider.Id,

                TargetOrganizationId =
                    target.Id,

                RelationshipType =
                    OrganizationRelationshipType
                        .ProviderClient,

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow
                        .AddMinutes(-5),

                SourceOrganization =
                    provider,

                TargetOrganization =
                    target
            };

        var grant =
            new ThirdPartyAccessGrant
            {
                UserId =
                    user.User.Id,

                TargetOrganizationId =
                    target.Id,

                AssessmentId =
                    null,

                ActorOrganizationId =
                    provider.Id,

                OrganizationRelationshipId =
                    relationship.Id,

                RoleId =
                    grantRole.Id,

                AccessPath =
                    AccessPath.ProviderDelegated,

                Designation =
                    AccessDesignation.Consultant,

                IsActive =
                    true,

                EffectiveFromUtc =
                    DateTime.UtcNow
                        .AddMinutes(-5),

                User =
                    user.User,

                TargetOrganization =
                    target,

                ActorOrganization =
                    provider,

                OrganizationRelationship =
                    relationship,

                Role =
                    grantRole
            };

        db.OrganizationRelationships.Add(
            relationship);

        db.ThirdPartyAccessGrants.Add(
            grant);

        return grant;
    }

    private static ArtyDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    ArtyDbContext>()
                .UseInMemoryDatabase(
                    "change-review-recipient-authority-" +
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new ArtyDbContext(
            options);
    }

    private sealed record UserIdentity(
        Guid Id,
        User User,
        OrganizationMembership Membership);
}