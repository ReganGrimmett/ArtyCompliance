using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Administration;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Api.Services.Security;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Administration;

public sealed class ApplicationUserSynchronizationServiceTests
{
    [Fact]
    public async Task Synchronization_creates_pending_identity_and_membership_from_approved_role_only()
    {
        await using var f = await Fixture.Create();
        var item = f.User();
        f.Preview.Users = new[] { item };
        var result = await f.Sync();
        Assert.Equal(ApplicationUserSyncRunStatuses.Succeeded, result.Status);
        Assert.Equal(1, result.CreatedUserCount);
        Assert.Equal(1, result.CreatedIdentityCount);
        Assert.Equal(1, result.CreatedMembershipCount);
        var identity = Assert.Single(await f.Db.UserExternalIdentities.AsNoTracking().ToArrayAsync());
        Assert.Equal(item.DirectoryObjectId.ToString("D"), identity.ExternalObjectId);
        Assert.True(ProvisionedEntraIdentitySubject.IsExpected(identity.Subject, f.TenantId, item.DirectoryObjectId));
        var member = Assert.Single(await f.Db.OrganizationMemberships.AsNoTracking().ToArrayAsync(),
            value => value.UserId == identity.UserId);
        Assert.Equal(f.Role.Id, member.RoleId);
        Assert.DoesNotContain(item.AssignmentOrigins.Select(value => value.ApplicationRoleName),
            value => value == f.Role.Name);
    }

    [Fact]
    public async Task Replay_returns_receipt_without_second_remote_snapshot()
    {
        await using var f = await Fixture.Create();
        f.Preview.Users = new[] { f.User() };
        var first = await f.Sync();
        var calls = f.Preview.Calls;
        var replay = await f.Sync();
        Assert.True(replay.WasReplay);
        Assert.Equal(first.RunId, replay.RunId);
        Assert.Equal(calls, f.Preview.Calls);
    }

    [Fact]
    public async Task Idempotency_key_cannot_be_reused_for_different_reason()
    {
        await using var f = await Fixture.Create();
        await f.Sync();
        await f.Denied(409, () => f.Sync(f.SyncRequest with { Reason = "Different reason" }));
    }

    [Fact]
    public async Task Existing_identity_is_matched_by_tenant_and_object_not_email()
    {
        await using var f = await Fixture.Create();
        var objectId = Guid.NewGuid();
        var existing = await f.AddExistingIdentity(objectId, "old@example.test");
        f.Preview.Users = new[] { f.User(objectId, email: "new@example.test") };
        var result = await f.Sync();
        Assert.Equal(0, result.CreatedUserCount);
        Assert.Equal(0, result.CreatedIdentityCount);
        Assert.Equal(existing.Id, (await f.Db.Users.AsNoTracking().SingleAsync(value => value.Id == existing.Id)).Id);
        Assert.Equal("new@example.test", (await f.Db.Users.AsNoTracking().SingleAsync(value => value.Id == existing.Id)).Email);
    }

    [Fact]
    public async Task Matching_email_without_external_identity_does_not_join_users()
    {
        await using var f = await Fixture.Create();
        var unrelated = new User { Id = Guid.NewGuid().ToString(), DisplayName = "Unrelated", Email = "same@example.test" };
        f.Db.Users.Add(unrelated);
        await f.Db.SaveChangesAsync();
        f.Preview.Users = new[] { f.User(email: "same@example.test") };
        var result = await f.Sync();
        Assert.Equal(1, result.CreatedUserCount);
        Assert.Equal(2, await f.Db.Users.AsNoTracking().CountAsync(value => value.Email == "same@example.test"));
    }

    [Fact]
    public async Task Unassignment_removes_only_the_membership_owned_by_this_source()
    {
        await using var f = await Fixture.Create();
        f.Preview.Users = new[] { f.User() };
        await f.Sync();
        f.Preview.Users = Array.Empty<ApplicationUserSyncPreviewItem>();
        var result = await f.Sync(f.NextRequest());
        Assert.Equal(1, result.RemovedMembershipCount);
        Assert.Single(await f.Db.UserExternalIdentities.AsNoTracking().ToArrayAsync());
        Assert.Equal(1, await f.Db.OrganizationMemberships.AsNoTracking().CountAsync());
        Assert.False((await f.Db.ApplicationUserSyncManagedPrincipals.AsNoTracking().SingleAsync()).IsCurrent);
    }

    [Fact]
    public async Task Disabled_directory_account_revokes_source_owned_membership_without_deleting_identity()
    {
        await using var f = await Fixture.Create();
        var objectId = Guid.NewGuid();
        f.Preview.Users = new[] { f.User(objectId) };
        await f.Sync();
        f.Preview.Users = new[] { f.User(objectId, enabled: false) };
        var result = await f.Sync(f.NextRequest());
        Assert.Equal(1, result.DisabledDirectoryUserCount);
        Assert.Equal(1, result.RemovedMembershipCount);
        Assert.Single(await f.Db.UserExternalIdentities.AsNoTracking().ToArrayAsync());
    }

    [Fact]
    public async Task Manual_role_change_is_preserved_and_clears_source_ownership()
    {
        await using var f = await Fixture.Create();
        var objectId = Guid.NewGuid();
        f.Preview.Users = new[] { f.User(objectId) };
        await f.Sync();
        var alternate = await f.AddRole("Manual role", ArtyPermissions.Users.View);
        var membership = await f.Db.OrganizationMemberships.SingleAsync(value => value.UserId != f.Actor.Id);
        membership.RoleId = alternate.Id;
        membership.Role = alternate;
        await f.Db.SaveChangesAsync();
        f.Preview.Users = Array.Empty<ApplicationUserSyncPreviewItem>();
        var result = await f.Sync(f.NextRequest());
        Assert.Equal(0, result.RemovedMembershipCount);
        Assert.Equal(alternate.Id, (await f.Db.OrganizationMemberships.AsNoTracking()
            .SingleAsync(value => value.UserId == membership.UserId)).RoleId);
        var link = await f.Db.ApplicationUserSyncManagedPrincipals.AsNoTracking().SingleAsync();
        Assert.False(link.OwnsMembership);
        Assert.Null(link.ManagedRoleId);
    }

    [Fact]
    public async Task Preexisting_membership_is_never_overwritten_or_owned_by_sync()
    {
        await using var f = await Fixture.Create();
        var objectId = Guid.NewGuid();
        var user = await f.AddExistingIdentity(objectId, "member@example.test");
        var alternate = await f.AddRole("Existing role", ArtyPermissions.Users.View);
        f.Db.OrganizationMemberships.Add(new OrganizationMembership {
            UserId = user.Id, User = user, OrganizationId = f.Organization.Id, RoleId = alternate.Id, Role = alternate });
        await f.Db.SaveChangesAsync();
        f.Preview.Users = new[] { f.User(objectId, email: "member@example.test") };
        await f.Sync();
        var membership = await f.Db.OrganizationMemberships.AsNoTracking().SingleAsync(value => value.UserId == user.Id);
        Assert.Equal(alternate.Id, membership.RoleId);
        Assert.False((await f.Db.ApplicationUserSyncManagedPrincipals.AsNoTracking().SingleAsync()).OwnsMembership);
    }

    [Fact]
    public async Task Inactive_canonical_user_is_not_reactivated_or_given_membership()
    {
        await using var f = await Fixture.Create();
        var objectId = Guid.NewGuid();
        var user = await f.AddExistingIdentity(objectId, "inactive@example.test", active: false);
        f.Preview.Users = new[] { f.User(objectId) };
        var result = await f.Sync();
        Assert.Equal(1, result.CanonicalInactiveUserCount);
        Assert.False((await f.Db.Users.AsNoTracking().SingleAsync(value => value.Id == user.Id)).IsActive);
        Assert.False(await f.Db.OrganizationMemberships.AsNoTracking().AnyAsync(value => value.UserId == user.Id));
    }

    [Fact]
    public async Task Disabled_approved_source_cannot_synchronize()
    {
        await using var f = await Fixture.Create();
        await f.SourceService.DisableAsync(f.Target, f.SourceId,
            new(Guid.NewGuid(), f.Approved.Source.ConcurrencyToken, "Pause synchronization."));
        await f.Denied(409, () => f.Sync());
    }

    [Fact]
    public async Task Stale_source_concurrency_token_fails_before_remote_read()
    {
        await using var f = await Fixture.Create();
        var calls = f.Preview.Calls;
        await f.Denied(409, () => f.Sync(f.SyncRequest with { ExpectedSourceConcurrencyToken = Guid.NewGuid() }));
        Assert.Equal(calls, f.Preview.Calls);
    }

    [Fact]
    public async Task Changed_role_permissions_fail_closed_before_remote_read()
    {
        await using var f = await Fixture.Create();
        f.AddPermission(f.Role, ArtyPermissions.Work.View);
        await f.Db.SaveChangesAsync();
        var calls = f.Preview.Calls;
        await f.Denied(409, () => f.Sync());
        Assert.Equal(calls, f.Preview.Calls);
    }

    [Fact]
    public async Task Changed_connection_fingerprint_fails_closed()
    {
        await using var f = await Fixture.Create();
        f.Connections.Value = f.Connections.Value with { ConnectionFingerprint = "changed" };
        await f.Denied(409, () => f.Sync());
    }

    [Fact]
    public async Task Changed_application_snapshot_marks_run_failed_and_exposes_health()
    {
        await using var f = await Fixture.Create();
        f.Preview.ApplicationName = "Different application";
        await f.Denied(409, () => f.Sync());
        var health = await f.SyncService.HealthAsync(f.Target, f.SourceId);
        Assert.Equal(ApplicationUserSyncRunStatuses.Failed, health.RunStatus);
        Assert.NotNull(health.FailureCode);
    }

    [Fact]
    public async Task Scheduled_synchronization_uses_server_owned_preview_entry_point()
    {
        await using var f =
            await Fixture.Create();

        f.Preview.Users =
            new[]
            {
                f.User()
            };

        var interactiveCalls =
            f.Preview.Calls;

        var scheduledCalls =
            f.Preview.ScheduledCalls;

        var result =
            await f.SyncService.SynchronizeScheduledAsync(
                f.Organization.Id,
                f.SourceId,
                Guid.NewGuid());

        Assert.Equal(
            ApplicationUserSyncRunStatuses.Succeeded,
            result.Status);

        Assert.Equal(
            interactiveCalls,
            f.Preview.Calls);

        Assert.Equal(
            scheduledCalls + 1,
            f.Preview.ScheduledCalls);

        Assert.Equal(
            1,
            result.CreatedMembershipCount);
    }
    private sealed class Accessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; } = new DefaultHttpContext();
    }

    private sealed class Preview : IApplicationUserSyncPreviewService
    {
        public Guid ServicePrincipalId { get; } = Guid.NewGuid();
        public string ApplicationName { get; set; } = "Arty enterprise application";
        public bool AssignmentRequired { get; set; } = true;
        public IReadOnlyList<ApplicationUserSyncPreviewItem> Users { get; set; } = Array.Empty<ApplicationUserSyncPreviewItem>();
        public int Calls { get; private set; }
        public int ScheduledCalls { get; private set; }

        public Task<ApplicationUserSyncPreviewResult> PreviewAsync(
            ApplicationUserDirectoryTarget target, ApplicationUserSyncPreviewRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Result(target, request);
        }

        public Task<ApplicationUserSyncPreviewResult> PreviewScheduledAsync(
            ApplicationUserDirectoryTarget target, ApplicationUserSyncPreviewRequest request,
            CancellationToken cancellationToken = default)
        {
            ScheduledCalls++;
            return Result(target, request);
        }

        private Task<ApplicationUserSyncPreviewResult> Result(
            ApplicationUserDirectoryTarget target,
            ApplicationUserSyncPreviewRequest request)
        {
            var now = DateTime.UtcNow;

            return Task.FromResult(
                new ApplicationUserSyncPreviewResult(
                    target.Kind,
                    target.Id,
                    request.IdentityProviderId,
                    request.EnterpriseApplicationId,
                    ServicePrincipalId,
                    ApplicationName,
                    true,
                    AssignmentRequired,
                    request.ConnectionId,
                    request.ConnectionVersionId,
                    now.AddMilliseconds(-10),
                    now,
                    2,
                    1,
                    1,
                    Users));
        }
    }

    private sealed class Connections : IApplicationUserSyncConnectionResolver
    {
        public required ComplianceMicrosoftResolvedConnection Value { get; set; }

        public Task<ComplianceMicrosoftResolvedConnection> ResolveAsync(
            Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
            CancellationToken cancellationToken) =>
            Task.FromResult(Value);

        public Task<ComplianceMicrosoftResolvedConnection>
            ResolveForScheduledSynchronizationAsync(
                Guid targetOrganizationId,
                Guid connectionId,
                Guid connectionVersionId,
                CancellationToken cancellationToken) =>
            Task.FromResult(Value);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ArtyDbContext Db { get; }
        public Organization Organization { get; } = new() { Name = "Organization", Slug = "sync-org" };
        public User Actor { get; } = new() { Id = Guid.NewGuid().ToString(), DisplayName = "Admin" };
        public ArtyRole Role { get; } = new() { Name = "User administrator", Scope = "Organization" };
        public OrganizationIdentityProvider Provider { get; }
        public Guid TenantId { get; }
        public Guid EnterpriseApplicationId { get; } = Guid.NewGuid();
        public Guid SourceId { get; } = Guid.NewGuid();
        public ApplicationUserDirectoryTarget Target { get; }
        public Preview Preview { get; } = new();
        public Connections Connections { get; }
        public ApplicationUserSyncSourceService SourceService { get; }
        public ApplicationUserSynchronizationService SyncService { get; }
        public ApplicationUserSyncSourceChangeResult Approved { get; private set; } = null!;
        public SynchronizeApplicationUsersRequest SyncRequest { get; private set; } = null!;
        private readonly Accessor _accessor = new();

        private Fixture()
        {
            Db = new(new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
            TenantId = Guid.NewGuid();
            Target = new("Organization", Organization.Id);
            Provider = new() { Organization = Organization, OrganizationId = Organization.Id,
                ProviderType = IdentityProviderType.MicrosoftEntra,
                ExternalTenantId = TenantId.ToString("D"),
                Issuer = $"https://login.microsoftonline.com/{TenantId:D}/v2.0" };
            Connections = new() { Value = new(Guid.NewGuid(), Guid.NewGuid(), Organization.Id, 1,
                "Commercial", "ApplicationOAuth", "published-fingerprint",
                new Uri("https://graph.microsoft.com"), new Uri("https://login.microsoftonline.com"),
                TenantId, Guid.NewGuid(), "secretref:test:opaque",
                new[] { "graph.microsoft.com", "login.microsoftonline.com" },
                new[] { "Application.Read.All", "GroupMember.Read.All", "User.Read.All" }) };
            Db.AddRange(Organization, Actor, Role, Provider, new OrganizationMembership {
                User = Actor, UserId = Actor.Id, Organization = Organization,
                OrganizationId = Organization.Id, Role = Role, RoleId = Role.Id });
            AddPermission(Role, ArtyPermissions.Users.View);
            AddPermission(Role, ArtyPermissions.Users.Manage);
            AddPermission(Role, ArtyPermissions.Work.View);
            SetContext();
            var directory = new ApplicationUserDirectoryService(Db, new HttpCurrentSecurityContext(_accessor, Db));
            SourceService = new(Db, directory, Preview, Connections);
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> {
                ["Entra:ClientId"] = EnterpriseApplicationId.ToString("D") }).Build();
            SyncService = new(Db, directory, Preview, Connections, configuration);
        }

        public static async Task<Fixture> Create()
        {
            var f = new Fixture();
            await f.Db.SaveChangesAsync();
            f.Approved = await f.SourceService.ApproveAsync(f.Target, f.SourceId,
                new(Guid.NewGuid(), null, f.Provider.Id, f.EnterpriseApplicationId,
                    f.Connections.Value.ConnectionId, f.Connections.Value.ConnectionVersionId,
                    f.Role.Id, "Approve application assignments for synchronization."));
            f.SyncRequest = new(Guid.NewGuid(), f.Approved.Source.ConcurrencyToken,
                "Synchronize approved Enterprise Application assignments.");
            return f;
        }

        public ApplicationUserSyncPreviewItem User(
            Guid? objectId = null, string? email = "person@example.test", bool enabled = true) =>
            new(objectId ?? Guid.NewGuid(), "Assigned Person", email, email, enabled, "NotProvisioned", null,
                new[] { new ApplicationUserAssignmentOrigin(Guid.NewGuid().ToString("D"), Guid.NewGuid(),
                    "External Application Role", "external.role", null, null) });

        public Task<ApplicationUserSynchronizationRunResult> Sync(SynchronizeApplicationUsersRequest? request = null) =>
            SyncService.SynchronizeAsync(Target, SourceId, request ?? SyncRequest);

        public SynchronizeApplicationUsersRequest NextRequest() =>
            SyncRequest with { IdempotencyKey = Guid.NewGuid(), Reason = "Run subsequent reconciliation." };

        public async Task<User> AddExistingIdentity(Guid objectId, string email, bool active = true)
        {
            var user = new User { Id = Guid.NewGuid().ToString(), DisplayName = "Existing", Email = email, IsActive = active };
            Db.AddRange(user, new UserExternalIdentity {
                User = user, UserId = user.Id, ProviderType = IdentityProviderType.MicrosoftEntra,
                Issuer = Provider.Issuer, Subject = "existing-" + Guid.NewGuid().ToString("N"),
                ExternalTenantId = TenantId.ToString("D"), ExternalObjectId = objectId.ToString("D") });
            await Db.SaveChangesAsync();
            return user;
        }

        public async Task<ArtyRole> AddRole(string name, params string[] permissions)
        {
            var role = new ArtyRole { Name = name, Scope = "Organization" };
            Db.ArtyRoles.Add(role);
            foreach (var permission in permissions) AddPermission(role, permission);
            await Db.SaveChangesAsync();
            return role;
        }

        public void AddPermission(ArtyRole role, string key)
        {
            var permission = Db.Permissions.Local.SingleOrDefault(value => value.Name == key) ??
                new Permission { Name = key, Module = "test", Description = key };
            Db.RolePermissions.Add(new RolePermission { Role = role, RoleId = role.Id,
                Permission = permission, PermissionId = permission.Id });
        }

        public async Task Denied(int status, Func<Task> action)
        {
            var exception = await Assert.ThrowsAsync<ApplicationUserDirectoryException>(action);
            Assert.Equal(status, exception.StatusCode);
        }

        private void SetContext()
        {
            _accessor.HttpContext!.User = new ClaimsPrincipal(new ClaimsIdentity(new[] {
                new Claim(ClaimTypes.NameIdentifier, Actor.Id),
                new Claim("targetOrganizationId", Organization.Id.ToString()),
                new Claim("accessPath", AccessPath.DirectMember.ToString()) }, "Test"));
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
