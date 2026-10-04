using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

internal sealed class ArtimationStoredActorAuthorityFixture : IAsyncDisposable
{
    internal ArtimationRunScheduleManagementFixture Management { get; }
    internal ArtimationApprovedSourceFixture Source => Management.Manual.Source;
    internal ActiveSecurityContext Current { get; private set; } = null!;
    internal ArtimationRunScheduleState Schedule { get; private set; } = null!;
    internal Clock Time { get; } = new();
    internal ArtimationStoredActorAuthority Authority => new(Source.Control, Time);
    internal Guid RoleId { get; } = Guid.NewGuid();
    internal Guid MembershipId { get; } = Guid.NewGuid();
    internal Guid RelationshipId { get; } = Guid.NewGuid();
    internal Guid? Assessment { get; private set; }
    private ArtimationStoredActorAuthorityFixture(ArtimationRunScheduleManagementFixture management) => Management = management;
    internal static async Task<ArtimationStoredActorAuthorityFixture> CreateAsync(bool delegated = false, bool providerRecipe = false,
        bool selectedAssessment = false, bool scopedGrant = false)
    {
        var f = new ArtimationStoredActorAuthorityFixture(await ArtimationRunScheduleManagementFixture.CreateAsync(providerRecipe));
        try
        {
            if (selectedAssessment) f.Assessment = await f.Management.Manual.AddAssessmentAsync();
            var actor = delegated ? (providerRecipe ? f.Management.Manual.Owner : Guid.NewGuid()) : f.Source.Target;
            f.Current = f.Management.Current with { ActorOrganizationId = actor,
                AccessPath = delegated ? AccessPath.ProviderDelegated : AccessPath.DirectMember,
                Designation = delegated ? AccessDesignation.Consultant : null,
                AccessGrantId = delegated ? Guid.NewGuid() : null,
                AssessmentId = scopedGrant ? f.Assessment : null };
            await SeedHumanAsync(f.Source, f.Current, f.RoleId, f.MembershipId, f.RelationshipId, f.Time.Now.UtcDateTime);
            f.Schedule = await f.Management.CreateScheduleAsync(draft: f.Management.Draft with
                { Selection = f.Management.Draft.Selection with { AssessmentId = f.Assessment } }, current: f.Current);
            return f;
        }
        catch { await f.DisposeAsync(); throw; }
    }

    internal static async Task SeedHumanAsync(ArtimationApprovedSourceFixture source, ActiveSecurityContext current,
        Guid roleId, Guid membershipId, Guid relationshipId, DateTime now)
    {
        await using var db = source.OpenControl();
        if (!await db.Organizations.AnyAsync(value => value.Id == current.ActorOrganizationId))
            db.Organizations.Add(new Organization { Id = current.ActorOrganizationId!.Value, Name = "Persisted Provider actor", Slug = "actor-" + current.ActorOrganizationId.Value.ToString("N") });
        var user = new User { Id = current.UserId.ToString("D"), DisplayName = "Synthetic persisted schedule authorizer", IsActive = true };
        var role = new ArtyRole { Id = roleId, Name = "schedule-authorizer-" + roleId.ToString("N") };
        db.AddRange(user, role);
        foreach (var name in current.Permissions.Concat(new[] { "*" }))
        {
            var permission = await db.Permissions.SingleOrDefaultAsync(value => value.Name == name);
            if (permission is null) { permission = new Permission { Name = name, Module = "Artimation", Description = "Synthetic current authority" }; db.Permissions.Add(permission); }
            db.RolePermissions.Add(new RolePermission { RoleId = roleId, PermissionId = permission.Id });
        }
        var membershipRole = roleId;
        if (current.AccessPath == AccessPath.ProviderDelegated)
        {
            var employee = new ArtyRole { Name = "actor-employee-" + roleId.ToString("N") }; db.ArtyRoles.Add(employee);
            membershipRole = employee.Id; // Actor membership establishes affiliation; grant Role alone supplies effective permissions.
            db.OrganizationRelationships.Add(new OrganizationRelationship { Id = relationshipId,
                SourceOrganizationId = current.ActorOrganizationId!.Value, TargetOrganizationId = current.TargetOrganizationId,
                RelationshipType = OrganizationRelationshipType.ProviderClient, EffectiveFromUtc = now.AddDays(-1), ExpiresAtUtc = now.AddDays(1) });
            db.ThirdPartyAccessGrants.Add(new ThirdPartyAccessGrant { Id = current.AccessGrantId!.Value, UserId = user.Id,
                ActorOrganizationId = current.ActorOrganizationId, TargetOrganizationId = current.TargetOrganizationId,
                RoleId = roleId, OrganizationRelationshipId = relationshipId, AssessmentId = current.AssessmentId,
                AccessPath = current.AccessPath, Designation = current.Designation, EffectiveFromUtc = now.AddDays(-1), ExpiresAtUtc = now.AddDays(1) });
        }
        db.OrganizationMemberships.Add(new OrganizationMembership { Id = membershipId, UserId = user.Id,
            OrganizationId = current.ActorOrganizationId!.Value, RoleId = membershipRole });
        await db.SaveChangesAsync();
    }

    internal async Task<Held> OpenHeldAsync()
    {
        var db = Source.Open(); ArtimationConnectionAuthorityLease? connection = null; ArtimationPublishedRecipeAdmissionLease? publication = null;
        try
        {
            connection = await Source.Authority.AcquireAsync(db, Source.Target, Schedule.Version.ConnectionId,
                Schedule.Version.ConnectionVersionId, Schedule.Version.ConnectionFingerprint);
            publication = await new ArtimationPublishedRecipeAdmissionResolver(Source.Control,
                new ArtimationRunScheduleManagementFixture.Scopes(Management)).AcquireAsync(db, Source.Target,
                    Schedule.Version.ArtifactDefinitionId, Schedule.Version.ArtifactDefinitionVersionId, connection);
            return new(this, db, connection, publication);
        }
        catch { try { if (publication is not null) await publication.DisposeAsync(); }
            finally { try { if (connection is not null) await connection.DisposeAsync(); } finally { await db.DisposeAsync(); } } throw; }
    }
    internal async Task RemovePermissionAsync(string name)
    {
        await using var db = Source.OpenControl();
        var row = await db.RolePermissions.Include(value => value.Permission).SingleAsync(value => value.RoleId == RoleId && value.Permission.Name == name);
        db.RolePermissions.Remove(row); await db.SaveChangesAsync();
    }
    internal async Task MutateAsync(string change)
    {
        await using var db = Source.OpenControl();
        var grant = Current.AccessGrantId.HasValue ? await db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == Current.AccessGrantId) : null;
        var relationship = grant is not null ? await db.OrganizationRelationships.SingleAsync(value => value.Id == RelationshipId) : null;
        var member = await db.OrganizationMemberships.SingleAsync(value => value.Id == MembershipId);
        switch (change)
        {
            case "user": (await db.Users.SingleAsync()).IsActive = false; break;
            case "target": (await db.Organizations.SingleAsync(value => value.Id == Source.Target)).IsActive = false; break;
            case "actor": (await db.Organizations.SingleAsync(value => value.Id == Current.ActorOrganizationId)).IsActive = false; break;
            case "membership": db.OrganizationMemberships.Remove(member); break;
            case "role-remap":
                var empty = new ArtyRole { Name = "removed-current-authority-" + Guid.NewGuid().ToString("N") }; db.ArtyRoles.Add(empty);
                if (grant is null) member.RoleId = empty.Id; else grant.RoleId = empty.Id; break;
            case "grant-removed": db.ThirdPartyAccessGrants.Remove(grant!); break;
            case "grant-inactive": grant!.IsActive = false; break;
            case "grant-revoked": grant!.RevokedAtUtc = Time.Now.UtcDateTime; break;
            case "grant-future": grant!.EffectiveFromUtc = Time.Now.UtcDateTime.AddMinutes(1); break;
            case "grant-expired": grant!.ExpiresAtUtc = Time.Now.UtcDateTime; break;
            case "grant-user": grant!.UserId = Guid.NewGuid().ToString("D"); break;
            case "grant-target": grant!.TargetOrganizationId = Source.ForeignTarget; break;
            case "grant-actor": grant!.ActorOrganizationId = Source.ForeignTarget; break;
            case "grant-path": grant!.AccessPath = AccessPath.ExternalGrant; break;
            case "grant-designation": grant!.Designation = AccessDesignation.Reviewer; break;
            case "grant-scope": grant!.AssessmentId = Guid.NewGuid(); break;
            case "relationship-removed": db.OrganizationRelationships.Remove(relationship!); break;
            case "relationship-inactive": relationship!.IsActive = false; break;
            case "relationship-revoked": relationship!.RevokedAtUtc = Time.Now.UtcDateTime; break;
            case "relationship-future": relationship!.EffectiveFromUtc = Time.Now.UtcDateTime.AddMinutes(1); break;
            case "relationship-expired": relationship!.ExpiresAtUtc = Time.Now.UtcDateTime; break;
            case "relationship-direction": relationship!.SourceOrganizationId = Source.Target; relationship.TargetOrganizationId = Current.ActorOrganizationId!.Value; break;
            default: throw new ArgumentException("Unknown synthetic authority mutation.", nameof(change));
        }
        await db.SaveChangesAsync();
    }
    internal async Task AssertNoRunAsync()
    {
        Assert.Empty(await Management.Db.ArtimationJobs.ToArrayAsync()); Assert.Empty(await Management.Db.ArtimationExecutionBindings.ToArrayAsync());
        Assert.Empty(await Management.Db.ArtimationRunAdmissions.ToArrayAsync());
        Assert.Single(await Management.Db.ArtimationRunScheduleVersions.ToArrayAsync());
        Assert.Single(await Management.Db.ArtimationRunScheduleAudits.ToArrayAsync());
        Assert.Equal(Schedule, await Management.Service.GetAsync(Management.Db, Source.Target, Schedule.Id, Current));
    }
    internal sealed class Clock : TimeProvider
    {
        internal DateTimeOffset Now { get; set; } = new(2026, 10, 4, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
    internal sealed class Held(ArtimationStoredActorAuthorityFixture fixture, TenantDbContext db,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication) : IAsyncDisposable
    {
        internal TenantDbContext Db => db;
        internal ArtimationConnectionAuthorityLease Connection => connection;
        internal ArtimationPublishedRecipeAdmissionLease Publication => publication;
        internal ArtimationStoredActorAuthorityLease? Actor { get; private set; }
        internal async Task<ArtimationStoredActorAuthorityLease> AcquireAsync(IArtimationStoredActorAuthority? authority = null) =>
            Actor = await (authority ?? fixture.Authority).AcquireAsync(db, fixture.Source.Target, fixture.Schedule.Id,
                fixture.Schedule.Version.Id, fixture.Schedule.Version.Fingerprint, connection, publication);
        public async ValueTask DisposeAsync()
        {
            try { if (Actor is not null) await Actor.DisposeAsync(); }
            finally { try { await publication.DisposeAsync(); }
                finally { try { await connection.DisposeAsync(); } finally { await db.DisposeAsync(); } } }
        }
    }
    public ValueTask DisposeAsync() => Management.DisposeAsync();
}
