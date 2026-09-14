using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authority;
using Arty.Api.Services.ComplianceOperations;
using Arty.Application.Auditing;
using Arty.Application.ComplianceOperations;
using Arty.Application.ProviderOperations;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsAccessServiceTests
{
    [Fact]
    public async Task Direct_organization_resolves_its_existing_authority()
    {
        await using var f = await Fixture.Create();
        var access = await f.Service.RequireAsync(f.Target, P.Users.View);
        Assert.Equal(f.Target.Id, access.Authority.OrganizationId);
        Assert.Equal(f.InstanceId, access.Authority.InstanceId);
        Assert.Equal("Organization", access.Target.Kind);
    }

    [Fact]
    public async Task Provider_self_is_an_explicit_direct_target_not_a_customer_record()
    {
        await using var f = await Fixture.Create();
        var target = f.Target with { Kind = ComplianceOperationsTarget.ProviderSelf };
        var access = await f.Service.RequireAsync(target, P.Devices.View);
        Assert.Equal(f.Target.Id, access.Authority.OrganizationId);
        Assert.Equal(ComplianceOperationsTarget.ProviderSelf, access.Target.Kind);
        Assert.Empty(await f.Db.OrganizationRelationships.ToListAsync());
    }

    [Fact]
    public async Task Provider_self_requires_its_separate_explicit_permission()
    {
        await using var f = await Fixture.Create();
        await f.RemovePermission(P.Workspace.ViewProviderSelf);
        await f.Denied(f.Target with { Kind = ComplianceOperationsTarget.ProviderSelf });
    }

    [Fact]
    public async Task Provider_self_requires_the_existing_provider_operations_capability()
    {
        await using var f = await Fixture.Create();
        await f.RemovePermission(ArtyPermissions.ProviderOperations.View);
        await f.Denied(f.Target with { Kind = ComplianceOperationsTarget.ProviderSelf });
    }

    [Fact]
    public async Task Delegated_provider_resolves_customer_authority_not_actor_authority()
    {
        await using var f = await Fixture.Create(delegated: true);
        var access = await f.Service.RequireAsync(f.Target, P.Users.View);
        Assert.Equal(f.Target.Id, access.Authority.OrganizationId);
        Assert.NotEqual(f.Actor.Id, access.Authority.OrganizationId);
        Assert.Equal(f.Actor.Id, access.SecurityContext.ActorOrganizationId);
    }

    [Fact]
    public async Task Delegation_never_selects_provider_self()
    {
        await using var f = await Fixture.Create(delegated: true);
        await f.Denied(f.Target with { Kind = ComplianceOperationsTarget.ProviderSelf });
    }

    [Fact]
    public async Task A_foreign_target_is_denied_before_authority_resolution()
    {
        await using var f = await Fixture.Create();
        await f.Denied(f.Target with { Id = Guid.NewGuid() });
        Assert.Equal(1, await f.Db.OrganizationAuthorityStates.CountAsync());
    }

    [Fact]
    public async Task Unknown_or_numeric_target_kinds_are_rejected()
    {
        await using var f = await Fixture.Create();
        foreach (var kind in new[] { "providerself", "Customer", "0", "" })
        {
            var error = await Assert.ThrowsAsync<ComplianceOperationsAccessException>(
                () => f.Service.GetAccessAsync(f.Target with { Kind = kind }));
            Assert.Equal(400, error.StatusCode);
        }
    }

    [Fact]
    public async Task Empty_target_id_is_rejected()
    {
        await using var f = await Fixture.Create();
        var error = await Assert.ThrowsAsync<ComplianceOperationsAccessException>(
            () => f.Service.GetAccessAsync(f.Target with { Id = Guid.Empty }));
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task Missing_security_context_is_denied_and_audited()
    {
        await using var f = await Fixture.Create();
        f.Current.Value = null;
        await f.Denied();
        Assert.Equal(SecurityAuditOutcomes.Denied, Assert.Single(f.Audit.Requests).Outcome);
    }

    [Fact]
    public async Task Deleted_direct_membership_is_denied_with_a_retained_context()
    {
        await using var f = await Fixture.Create();
        f.Db.Remove(f.Membership);
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Inactive_user_is_denied()
    {
        await using var f = await Fixture.Create(delegated: false);
        f.User.IsActive = false;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Inactive_target_owner_is_denied()
    {
        await using var f = await Fixture.Create(delegated: false);
        f.Owner.IsActive = false;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Revoked_delegation_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.RevokedAtUtc = DateTime.UtcNow;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Inactive_delegation_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.IsActive = false;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Expired_delegation_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Future_delegation_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.EffectiveFromUtc = DateTime.UtcNow.AddDays(1);
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Revoked_provider_relationship_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Relationship!.RevokedAtUtc = DateTime.UtcNow;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Expired_provider_relationship_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Relationship!.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Future_provider_relationship_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Relationship!.EffectiveFromUtc = DateTime.UtcNow.AddDays(1);
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Inactive_actor_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Actor.IsActive = false;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Wrong_relationship_target_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Relationship!.TargetOrganizationId = Guid.NewGuid();
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Removed_actor_membership_is_denied()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Db.Remove(f.Membership);
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Assessment_scoped_context_never_enters_the_operational_workspace()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Current.Value = f.Current.Value! with { AssessmentId = Guid.NewGuid() };
        await f.Denied();
    }

    [Fact]
    public async Task Newly_scoped_stored_grant_is_denied_despite_retained_context()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.AssessmentId = Guid.NewGuid();
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task External_grant_cannot_bypass_the_boundary_using_all_permission_keys()
    {
        await using var f = await Fixture.Create();
        f.Current.Value = f.Current.Value! with {
            AccessPath = AccessPath.ExternalGrant, AccessGrantId = Guid.NewGuid(),
            Designation = AccessDesignation.Assessor
        };
        await f.Denied();
    }

    [Fact]
    public async Task Permitted_provider_designation_is_preserved_not_silently_rewritten()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.Designation = AccessDesignation.Consultant;
        await f.Db.SaveChangesAsync();
        f.Current.Value = f.Current.Value! with { Designation = AccessDesignation.Consultant };
        var response = await f.Service.GetAccessAsync(f.Target);
        Assert.Equal("Consultant", response.Designation);
    }

    [Fact]
    public async Task Changed_grant_designation_is_rejected()
    {
        await using var f = await Fixture.Create(delegated: true);
        f.Grant!.Designation = AccessDesignation.Consultant;
        await f.Db.SaveChangesAsync();
        await f.Denied();
    }

    [Fact]
    public async Task Removed_role_permission_is_effective_on_the_next_service_call()
    {
        await using var f = await Fixture.Create();
        Assert.NotNull(await f.Service.RequireAsync(f.Target, P.Users.Export));
        await f.RemovePermission(P.Users.Export);
        await f.Denied(permission: P.Users.Export);
        Assert.NotNull(await f.Service.RequireAsync(f.Target, P.Users.View));
    }

    [Fact]
    public async Task Provider_membership_permissions_do_not_augment_the_customer_grant()
    {
        await using var f = await Fixture.Create(delegated: true);
        await f.RemovePermission(P.Devices.Classify);
        await f.Denied(permission: P.Devices.Classify);
    }

    [Fact]
    public async Task Live_context_revocation_cannot_be_overridden_by_a_broader_stored_role()
    {
        await using var f = await Fixture.Create();
        f.Current.Value = f.Current.Value! with {
            Permissions = f.Current.Value!.Permissions.Where(key => key != P.Users.Classify).ToHashSet()
        };
        await f.Denied(permission: P.Users.Classify);
    }

    [Fact]
    public async Task Permission_prerequisites_are_required_even_if_the_action_grant_exists()
    {
        await using var f = await Fixture.Create();
        await f.RemovePermission(P.Users.View);
        await f.Denied(permission: P.Users.Classify);
    }

    [Fact]
    public async Task Subject_level_decision_is_enforced_independently()
    {
        await using var f = await Fixture.Create();
        await f.RemovePermission(P.Devices.ReviewChanges);
        var error = await Assert.ThrowsAsync<ComplianceOperationsAccessException>(() =>
            f.Service.RequireSubjectAsync(f.Target, P.ChangeReviews.Approve, "Devices"));
        Assert.Equal(403, error.StatusCode);
        Assert.NotNull(await f.Service.RequireSubjectAsync(f.Target, P.ChangeReviews.Approve, "Users"));
    }

    [Fact]
    public async Task Unstable_authority_remains_fail_closed()
    {
        await using var f = await Fixture.Create();
        var state = await f.Db.OrganizationAuthorityStates.SingleAsync(value => value.OrganizationId == f.Target.Id);
        state.Status = OrganizationAuthorityStatuses.Transitioning;
        await f.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<OrganizationDataAuthorityUnavailableException>(() => f.Service.GetAccessAsync(f.Target));
    }

    [Fact]
    public async Task Public_capabilities_do_not_serialize_physical_or_secret_authority_details()
    {
        await using var f = await Fixture.Create();
        var response = await f.Service.GetAccessAsync(f.Target);
        var json = JsonSerializer.Serialize(response);
        Assert.DoesNotContain("ServerHost", json);
        Assert.DoesNotContain("DatabaseName", json);
        Assert.DoesNotContain("Credential", json);
        Assert.DoesNotContain(f.InstanceId.ToString(), json);
        Assert.DoesNotContain("Secret", json);
        Assert.Contains(P.Users.Classify, response.GrantedPermissions);
    }

    [Fact]
    public async Task A_read_only_role_only_receives_its_individually_granted_views()
    {
        await using var f = await Fixture.Create();
        var keep = new[] { P.Workspace.View, P.Users.View };
        foreach (var key in f.PermissionRows.Keys.Where(key => !keep.Contains(key)).ToArray())
            await f.RemovePermission(key);
        var result = await f.Service.GetAccessAsync(f.Target);
        Assert.Equal(keep.OrderBy(value => value, StringComparer.Ordinal), result.GrantedPermissions);
    }

    [Fact]
    public async Task Cancelled_requests_do_not_evaluate_or_publish_access()
    {
        await using var f = await Fixture.Create();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Service.GetAccessAsync(f.Target, cts.Token));
        Assert.Empty(f.Audit.Requests);
    }

    [Fact]
    public async Task Direct_context_cannot_forge_another_actor()
    {
        await using var f = await Fixture.Create();
        f.Current.Value = f.Current.Value! with { ActorOrganizationId = Guid.NewGuid() };
        await f.Denied();
    }

    [Fact]
    public async Task Undefined_permission_is_denied_even_when_it_appears_in_a_context()
    {
        await using var f = await Fixture.Create();
        await f.Denied(permission: "compliance.operations.manage");
    }


    [Fact]
    public async Task Customer_delegation_cannot_be_used_as_a_provider_portfolio_authority()
    {
        await using var f = await Fixture.Create(delegated: true);
        await f.Denied(permission: P.Workspace.ViewPortfolio);
        Assert.DoesNotContain(P.Workspace.ViewPortfolio,
            (await f.Service.GetAccessAsync(f.Target)).GrantedPermissions);
    }

    [Fact]
    public async Task Portfolio_access_requires_the_explicit_provider_self_path()
    {
        await using var f = await Fixture.Create();
        await f.Denied(permission: P.Workspace.ViewPortfolio);
        var self = f.Target with { Kind = ComplianceOperationsTarget.ProviderSelf };
        Assert.NotNull(await f.Service.RequireAsync(self, P.Workspace.ViewPortfolio));
    }

    private sealed class Current : ICurrentSecurityContext
    {
        public ActiveSecurityContext? Value { get; set; }
        public Task<ActiveSecurityContext?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Value);
    }

    private sealed class Audit : ISecurityAuditWriter
    {
        public List<SecurityAuditWriteRequest> Requests { get; } = new();
        public Task WriteAsync(SecurityAuditWriteRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.CompletedTask;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required ArtyDbContext Db { get; init; }
        public required Current Current { get; init; }
        public required Audit Audit { get; init; }
        public required User User { get; init; }
        public required Organization Owner { get; init; }
        public required Organization Actor { get; init; }
        public required OrganizationMembership Membership { get; init; }
        public ThirdPartyAccessGrant? Grant { get; init; }
        public OrganizationRelationship? Relationship { get; init; }
        public required Guid InstanceId { get; init; }
        public required Dictionary<string, RolePermission> PermissionRows { get; init; }
        public required ComplianceOperationsAccessService Service { get; init; }
        public ComplianceOperationsTarget Target => new(ComplianceOperationsTarget.Organization, Owner.Id);

        public static async Task<Fixture> Create(bool delegated = false)
        {
            var db = new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase("compliance-access-" + Guid.NewGuid()).Options);
            var user = new User { Id = Guid.NewGuid().ToString("D"), IsActive = true };
            var owner = new Organization { Name = "Target owner", Slug = "target-" + Guid.NewGuid(), IsActive = true };
            var actor = delegated
                ? new Organization { Name = "Provider", Slug = "provider-" + Guid.NewGuid(), IsActive = true }
                : owner;
            var role = new ArtyRole { Name = "Granular target role", Scope = "Organization" };
            var actorRole = delegated ? new ArtyRole { Name = "Independent actor role", Scope = "Organization" } : role;
            var rows = new Dictionary<string, RolePermission>(StringComparer.Ordinal);
            db.AddRange(user, owner, role);
            if (delegated) db.AddRange(actor, actorRole);
            foreach (var key in ArtyPermissions.All)
            {
                var permission = new Permission { Name = key, Module = "Test" };
                var row = new RolePermission { Role = role, RoleId = role.Id,
                    Permission = permission, PermissionId = permission.Id };
                db.AddRange(permission, row);
                rows[key] = row;
                if (delegated) db.Add(new RolePermission {
                    Role = actorRole, RoleId = actorRole.Id, Permission = permission, PermissionId = permission.Id
                });
            }
            var membership = new OrganizationMembership {
                User = user, UserId = user.Id, Organization = actor, OrganizationId = actor.Id,
                Role = actorRole, RoleId = actorRole.Id
            };
            db.Add(membership);
            OrganizationRelationship? relationship = null;
            ThirdPartyAccessGrant? grant = null;
            if (delegated)
            {
                relationship = new OrganizationRelationship {
                    SourceOrganization = actor, SourceOrganizationId = actor.Id,
                    TargetOrganization = owner, TargetOrganizationId = owner.Id,
                    RelationshipType = OrganizationRelationshipType.ProviderClient,
                    EffectiveFromUtc = DateTime.UtcNow.AddDays(-1), IsActive = true
                };
                grant = new ThirdPartyAccessGrant {
                    User = user, UserId = user.Id,
                    TargetOrganization = owner, TargetOrganizationId = owner.Id,
                    ActorOrganization = actor, ActorOrganizationId = actor.Id,
                    OrganizationRelationship = relationship, OrganizationRelationshipId = relationship.Id,
                    Role = role, RoleId = role.Id, AccessPath = AccessPath.ProviderDelegated,
                    EffectiveFromUtc = DateTime.UtcNow.AddDays(-1), IsActive = true
                };
                db.AddRange(relationship, grant);
            }
            var instanceId = AddAuthority(db, owner.Id);
            if (delegated) AddAuthority(db, actor.Id);
            await db.SaveChangesAsync();
            var current = new Current { Value = new ActiveSecurityContext(
                Guid.Parse(user.Id), owner.Id, actor.Id, null,
                delegated ? AccessPath.ProviderDelegated : AccessPath.DirectMember,
                null, grant?.Id, ArtyPermissions.All.ToHashSet(StringComparer.Ordinal)) };
            var audit = new Audit();
            return new Fixture {
                Db = db, User = user, Owner = owner, Actor = actor,
                Membership = membership, Grant = grant, Relationship = relationship,
                InstanceId = instanceId, PermissionRows = rows, Current = current, Audit = audit,
                Service = new ComplianceOperationsAccessService(
                    db, current, new OrganizationDataAuthorityResolver(db), audit)
            };
        }

        private static Guid AddAuthority(ArtyDbContext db, Guid owner)
        {
            var instance = new OrganizationDataInstance {
                OrganizationId = owner, RegistrationIdempotencyKey = Guid.NewGuid(),
                HostingModel = OrganizationDataHostingModels.Hosted,
                Purpose = OrganizationDataInstancePurposes.Working,
                LifecycleState = OrganizationDataInstanceLifecycleStates.Ready,
                ServerHost = "authority.invalid", DatabaseName = "tenant_" + owner.ToString("N"),
                StorageBindingKey = "default"
            };
            db.AddRange(instance, new OrganizationAuthorityState {
                OrganizationId = owner, CurrentInstanceId = instance.Id,
                Status = OrganizationAuthorityStatuses.Stable, AuthorityEpoch = 1
            });
            return instance.Id;
        }

        public async Task RemovePermission(string key)
        {
            if (PermissionRows.Remove(key, out var row)) {
                Db.Remove(row);
                await Db.SaveChangesAsync();
            }
        }

        public async Task Denied(ComplianceOperationsTarget? target = null, string? permission = null)
        {
            var exception = await Assert.ThrowsAsync<ComplianceOperationsAccessException>(() =>
                Service.RequireAsync(target ?? Target, permission ?? P.Workspace.View));
            Assert.Equal(403, exception.StatusCode);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
