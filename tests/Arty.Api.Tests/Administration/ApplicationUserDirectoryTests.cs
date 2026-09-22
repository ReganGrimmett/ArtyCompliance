using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Administration;
using Arty.Api.Services.Security;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserDirectoryTests
{
    [Fact]
    public async Task List_is_target_scoped_and_does_not_expose_another_organization()
    {
        await using var f = await Fixture.Create();
        var result = await f.Service.ListAsync(f.Target, new());
        Assert.Equal(2, result.TotalCount);
        Assert.Contains(result.Items, user => user.UserId == f.Subject.Id);
        Assert.DoesNotContain(result.Items, user => user.UserId == f.OtherUser.Id);
        Assert.Equal(f.Organization.Id, result.TargetId);
    }

    [Fact]
    public async Task Detail_does_not_resolve_a_global_user_outside_the_target()
    {
        await using var f = await Fixture.Create();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.DetailAsync(f.Target, f.OtherUser.Id));
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task Directory_does_not_treat_inventory_view_as_application_user_view()
    {
        await using var f = await Fixture.Create();
        f.ActorRole.RolePermissions.Clear();
        f.AddPermission(f.ActorRole, ArtyPermissions.ComplianceOperations.Users.View);
        await f.Db.SaveChangesAsync();
        await f.AssertDenied();
    }

    [Fact]
    public async Task Target_mismatch_is_denied_before_reading_principals()
    {
        await using var f = await Fixture.Create();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(new("Organization", f.OtherOrganization.Id), new()));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Removed_actor_membership_is_denied()
    {
        await using var f = await Fixture.Create();
        f.Db.OrganizationMemberships.Remove(f.ActorMembership);
        await f.Db.SaveChangesAsync();
        await f.AssertDenied();
    }

    [Fact]
    public async Task Disabled_actor_is_denied()
    {
        await using var f = await Fixture.Create();
        f.Actor.IsActive = false;
        await f.Db.SaveChangesAsync();
        await f.AssertDenied();
    }

    [Fact]
    public async Task Provider_self_requires_provider_permission()
    {
        await using var f = await Fixture.Create();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(new("ProviderSelf", f.Organization.Id), new()));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Provider_self_uses_its_own_membership_and_target()
    {
        await using var f = await Fixture.Create();
        f.AddPermission(f.ActorRole, ArtyPermissions.ProviderOperations.View);
        await f.Db.SaveChangesAsync();
        var result = await f.Service.ListAsync(new("ProviderSelf", f.Organization.Id), new());
        Assert.Equal("ProviderSelf", result.TargetKind);
        Assert.Equal(f.Organization.Id, result.TargetId);
        Assert.DoesNotContain(result.Items, value => value.UserId == f.OtherUser.Id);
    }

    [Fact]
    public async Task Authorized_provider_delegation_reads_the_client_not_the_provider_directory()
    {
        await using var f = await Fixture.Create();
        await f.DelegateActor();
        var result = await f.Service.ListAsync(new("Organization", f.OtherOrganization.Id), new());
        Assert.Contains(result.Items, value => value.UserId == f.OtherUser.Id);
        Assert.DoesNotContain(result.Items, value => value.UserId == f.Subject.Id);
    }

    [Theory]
    [InlineData("revoked")]
    [InlineData("expired")]
    [InlineData("relationship-revoked")]
    [InlineData("actor-membership-removed")]
    public async Task Invalid_delegation_is_denied(string mode)
    {
        await using var f = await Fixture.Create();
        var grant = await f.DelegateActor();
        switch (mode)
        {
            case "revoked": grant.RevokedAtUtc = DateTime.UtcNow; break;
            case "expired": grant.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); break;
            case "relationship-revoked": grant.OrganizationRelationship!.RevokedAtUtc = DateTime.UtcNow; break;
            case "actor-membership-removed": f.Db.OrganizationMemberships.Remove(f.ActorMembership); break;
        }
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(new("Organization", f.OtherOrganization.Id), new()));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task Delegation_does_not_supply_users_view_missing_from_actor_membership()
    {
        await using var f = await Fixture.Create();
        await f.DelegateActor();
        f.ActorRole.RolePermissions.Clear();
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(new("Organization", f.OtherOrganization.Id), new()));
        Assert.Equal("users.directory.actor_permission_denied", error.Code);
    }

    [Fact]
    public async Task Assessment_scoped_delegation_is_not_directory_administration()
    {
        await using var f = await Fixture.Create();
        var grant = await f.DelegateActor();
        grant.AssessmentId = Guid.NewGuid();
        await f.Db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(new("Organization", f.OtherOrganization.Id), new()));
        Assert.Equal(403, error.StatusCode);
    }

    [Fact]
    public async Task External_grant_cannot_administer_application_users()
    {
        await using var f = await Fixture.Create();
        var grant = await f.DelegateActor();
        grant.AccessPath = AccessPath.ExternalGrant;
        grant.ActorOrganization = null;
        grant.ActorOrganizationId = null;
        grant.OrganizationRelationship = null;
        grant.OrganizationRelationshipId = null;
        grant.Designation = AccessDesignation.Consultant;
        await f.Db.SaveChangesAsync();
        f.SetContext(f.OtherOrganization.Id, AccessPath.ExternalGrant, grant.Id);
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(new("Organization", f.OtherOrganization.Id), new()));
        Assert.Equal(403, error.StatusCode);
    }

    [Theory]
    [InlineData("page")]
    [InlineData("size")]
    [InlineData("status")]
    [InlineData("sort")]
    [InlineData("direction")]
    [InlineData("role")]
    [InlineData("search")]
    [InlineData("control")]
    public async Task Invalid_query_is_rejected(string input)
    {
        await using var f = await Fixture.Create();
        var query = input switch
        {
            "page" => new ApplicationUserDirectoryQuery { Page = 0 },
            "size" => new ApplicationUserDirectoryQuery { PageSize = 101 },
            "status" => new ApplicationUserDirectoryQuery { Status = "administrator" },
            "sort" => new ApplicationUserDirectoryQuery { Sort = "Role.RolePermissions" },
            "direction" => new ApplicationUserDirectoryQuery { Direction = "sideways" },
            "role" => new ApplicationUserDirectoryQuery { RoleId = Guid.Empty },
            "search" => new ApplicationUserDirectoryQuery { Search = new string('a', 201) },
            _ => new ApplicationUserDirectoryQuery { Search = "name\n" }
        };
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.ListAsync(f.Target, query));
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task Search_matches_name_or_email_without_cross_target_results()
    {
        await using var f = await Fixture.Create();
        var result = await f.Service.ListAsync(f.Target, new() { Search = "SUBJECT@EXAMPLE.TEST" });
        Assert.Equal(f.Subject.Id, Assert.Single(result.Items).UserId);
    }

    [Fact]
    public async Task Disabled_users_remain_visible_under_inactive_history()
    {
        await using var f = await Fixture.Create();
        f.Subject.IsActive = false;
        await f.Db.SaveChangesAsync();
        var result = await f.Service.ListAsync(f.Target, new() { Status = "Inactive" });
        Assert.Equal(f.Subject.Id, Assert.Single(result.Items).UserId);
        var detail = await f.Service.DetailAsync(f.Target, f.Subject.Id);
        Assert.False(detail.HasActiveAccess);
        Assert.Empty(Assert.Single(detail.Assignments).RolePermissions);
    }

    [Fact]
    public async Task Pagination_is_bounded_and_keeps_total_count()
    {
        await using var f = await Fixture.Create();
        var one = await f.Service.ListAsync(f.Target, new() { PageSize = 1 });
        var two = await f.Service.ListAsync(f.Target, new() { PageSize = 1, Page = 2 });
        Assert.Equal(2, one.TotalCount);
        Assert.Single(one.Items);
        Assert.Single(two.Items);
        Assert.NotEqual(one.Items[0].UserId, two.Items[0].UserId);
    }

    [Fact]
    public async Task Role_filter_uses_canonical_assignment_not_role_name_guessing()
    {
        await using var f = await Fixture.Create();
        var result = await f.Service.ListAsync(f.Target, new() { RoleId = f.SubjectRole.Id });
        Assert.Equal(f.Subject.Id, Assert.Single(result.Items).UserId);
        Assert.Equal("Application reviewer", result.Items[0].PrimaryRoleName);
    }

    [Fact]
    public async Task Role_permissions_use_the_existing_registry_and_not_unknown_keys()
    {
        await using var f = await Fixture.Create();
        f.AddPermission(f.SubjectRole, "not.a.registered.permission");
        await f.Db.SaveChangesAsync();
        var result = await f.Service.DetailAsync(f.Target, f.Subject.Id);
        var role = Assert.Single(result.Assignments);
        Assert.Equal("Application reviewer", role.RoleName);
        Assert.Contains(role.RolePermissions, permission => permission.Key == ArtyPermissions.Artifact.View);
        Assert.DoesNotContain(role.RolePermissions, permission => permission.Key == "not.a.registered.permission");
    }

    [Fact]
    public async Task Revoked_grant_history_is_retained_without_effective_permissions()
    {
        await using var f = await Fixture.Create();
        f.Db.ThirdPartyAccessGrants.Add(new ThirdPartyAccessGrant
        {
            User = f.Subject, UserId = f.Subject.Id,
            TargetOrganization = f.Organization, TargetOrganizationId = f.Organization.Id,
            Role = f.SubjectRole, RoleId = f.SubjectRole.Id,
            AccessPath = AccessPath.ExternalGrant, Designation = AccessDesignation.Reviewer,
            RevokedAtUtc = DateTime.UtcNow.AddMinutes(-1), IsActive = false
        });
        await f.Db.SaveChangesAsync();
        var result = await f.Service.DetailAsync(f.Target, f.Subject.Id);
        var revoked = Assert.Single(result.Assignments, value => value.AccessPath == "ExternalGrant");
        Assert.False(revoked.IsActive);
        Assert.Empty(revoked.RolePermissions);
        Assert.NotNull(revoked.RevokedAtUtc);
    }

    [Fact]
    public async Task User_picker_contains_only_active_target_application_members()
    {
        await using var f = await Fixture.Create();
        f.Subject.IsActive = false;
        await f.Db.SaveChangesAsync();
        var result = await f.Service.OptionsAsync(f.Target, "User", null);
        Assert.Equal(f.Actor.Id, Assert.Single(result.Items).Id);
        Assert.All(result.Items, value => Assert.Equal("User", value.Kind));
    }

    [Fact]
    public async Task Role_picker_does_not_disclose_another_targets_role_catalog()
    {
        await using var f = await Fixture.Create();
        var result = await f.Service.OptionsAsync(f.Target, "Role", null);
        Assert.Contains(result.Items, value => value.DisplayName == f.SubjectRole.Name);
        Assert.DoesNotContain(result.Items, value => value.Id == f.OtherRole.Id.ToString());
    }

    [Theory]
    [InlineData("Device")]
    [InlineData("InventoryUser")]
    public async Task Picker_cannot_mix_inventory_or_unrecognized_principal_types(string kind)
    {
        await using var f = await Fixture.Create();
        var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
            f.Service.OptionsAsync(f.Target, kind, null));
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task Authentication_projection_does_not_disclose_an_unrelated_authority()
    {
        await using var f = await Fixture.Create();
        var tenant = Guid.NewGuid().ToString();
        var issuer = $"https://login.microsoftonline.com/{tenant}/v2.0";
        f.Db.OrganizationIdentityProviders.Add(new OrganizationIdentityProvider
        {
            Organization = f.OtherOrganization, OrganizationId = f.OtherOrganization.Id,
            ProviderType = IdentityProviderType.MicrosoftEntra, Issuer = issuer, ExternalTenantId = tenant
        });
        f.Db.UserExternalIdentities.Add(new UserExternalIdentity
        {
            User = f.Subject, UserId = f.Subject.Id, ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = issuer, Subject = "subject", ExternalTenantId = tenant,
            ExternalObjectId = Guid.NewGuid().ToString()
        });
        await f.Db.SaveChangesAsync();
        var result = await f.Service.DetailAsync(f.Target, f.Subject.Id);
        Assert.Empty(result.AuthenticationLinks);
    }

    [Fact]
    public async Task Directory_reads_do_not_mutate_canonical_identity_or_authorization()
    {
        await using var f = await Fixture.Create();
        var users = await f.Db.Users.CountAsync();
        var memberships = await f.Db.OrganizationMemberships.CountAsync();
        await f.Service.ListAsync(f.Target, new());
        await f.Service.DetailAsync(f.Target, f.Subject.Id);
        await f.Service.OptionsAsync(f.Target, "User", "subject");
        Assert.False(f.Db.ChangeTracker.HasChanges());
        Assert.Equal(users, await f.Db.Users.CountAsync());
        Assert.Equal(memberships, await f.Db.OrganizationMemberships.CountAsync());
        Assert.Empty(f.Db.SecurityAuditEvents);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtyDbContext Db { get; }
        public Organization Organization { get; } = new() { Name = "Target A", Slug = "a" };
        public Organization OtherOrganization { get; } = new() { Name = "Target B", Slug = "b" };
        public User Actor { get; } = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Admin", Email = "admin@example.test" };
        public User Subject { get; } = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Subject", Email = "subject@example.test" };
        public User OtherUser { get; } = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Other", Email = "other@example.test" };
        public ArtyRole ActorRole { get; } = new() { Name = "Directory viewer", Scope = "Organization" };
        public ArtyRole SubjectRole { get; } = new() { Name = "Application reviewer", Scope = "Organization" };
        public ArtyRole OtherRole { get; } = new() { Name = "Other target role", Scope = "Organization" };
        public OrganizationMembership ActorMembership { get; }
        // Each fixture owns its request context; no ambient AsyncLocal state
        // is written inside the asynchronous fixture factory.
        private sealed class FixtureHttpContextAccessor : IHttpContextAccessor
        {
            public HttpContext? HttpContext { get; set; } = new DefaultHttpContext();
        }

        private readonly FixtureHttpContextAccessor _accessor = new();
        public ApplicationUserDirectoryService Service { get; }
        public ApplicationUserDirectoryTarget Target => new("Organization", Organization.Id);

        private Fixture()
        {
            Db = new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            ActorMembership = Membership(Actor, Organization, ActorRole);
            Service = new(Db, new HttpCurrentSecurityContext(_accessor, Db));
            Db.AddRange(Organization, OtherOrganization, Actor, Subject, OtherUser,
                ActorRole, SubjectRole, OtherRole, ActorMembership,
                Membership(Subject, Organization, SubjectRole),
                Membership(OtherUser, OtherOrganization, OtherRole));
            AddPermission(ActorRole, ArtyPermissions.Users.View);
            AddPermission(SubjectRole, ArtyPermissions.Artifact.View);
            SetContext(Organization.Id, AccessPath.DirectMember);
        }

        public static async Task<Fixture> Create()
        {
            var fixture = new Fixture();
            await fixture.Db.SaveChangesAsync();

            // All scenarios start from valid persisted application authority.
            // Negative tests revoke or restrict it only after this check.
            var current = await new HttpCurrentSecurityContext(
                fixture._accessor, fixture.Db).GetCurrentAsync();

            Assert.NotNull(current);
            Assert.Equal(Guid.Parse(fixture.Actor.Id), current.UserId);
            Assert.Equal(fixture.Organization.Id, current.TargetOrganizationId);
            Assert.True(current.HasPermission(ArtyPermissions.Users.View));
            Assert.Equal(2, await fixture.Db.RolePermissions.AsNoTracking().CountAsync());
            Assert.False(fixture.Db.ChangeTracker.HasChanges());

            return fixture;
        }

        public void AddPermission(ArtyRole role, string name)
        {
            var permission = Db.Permissions.Local.SingleOrDefault(value => value.Name == name) ??
                new Permission { Name = name, Module = "test", Description = $"Permission: {name}" };
            // Explicit Add marks the new assignment and any new permission
            // as inserts even though their Guid keys are already populated.
            Db.RolePermissions.Add(new RolePermission { Role = role, RoleId = role.Id,
                Permission = permission, PermissionId = permission.Id });
        }

        public void SetContext(Guid target, AccessPath path, Guid? grantId = null)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, Actor.Id),
                new("targetOrganizationId", target.ToString()),
                new("accessPath", path.ToString())
            };
            if (grantId.HasValue) claims.Add(new("accessGrantId", grantId.Value.ToString()));
            _accessor.HttpContext!.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
        }

        public async Task<ThirdPartyAccessGrant> DelegateActor()
        {
            var grantRole = new ArtyRole { Name = "Delegated directory viewer", Scope = "Organization" };
            AddPermission(grantRole, ArtyPermissions.Users.View);
            var relationship = new OrganizationRelationship
            {
                SourceOrganization = Organization, SourceOrganizationId = Organization.Id,
                TargetOrganization = OtherOrganization, TargetOrganizationId = OtherOrganization.Id,
                RelationshipType = OrganizationRelationshipType.ProviderClient
            };
            var grant = new ThirdPartyAccessGrant
            {
                User = Actor, UserId = Actor.Id,
                TargetOrganization = OtherOrganization, TargetOrganizationId = OtherOrganization.Id,
                ActorOrganization = Organization, ActorOrganizationId = Organization.Id,
                OrganizationRelationship = relationship, OrganizationRelationshipId = relationship.Id,
                Role = grantRole, RoleId = grantRole.Id, AccessPath = AccessPath.ProviderDelegated
            };
            Db.AddRange(grantRole, relationship, grant);
            await Db.SaveChangesAsync();
            SetContext(OtherOrganization.Id, AccessPath.ProviderDelegated, grant.Id);
            return grant;
        }

        public async Task AssertDenied()
        {
            var error = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(() =>
                Service.ListAsync(Target, new()));
            Assert.Equal(403, error.StatusCode);
        }

        private static OrganizationMembership Membership(User user, Organization organization, ArtyRole role) =>
            new() { User = user, UserId = user.Id, Organization = organization,
                OrganizationId = organization.Id, Role = role, RoleId = role.Id };

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
