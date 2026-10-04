using System.Collections.Frozen;
using System.Data;
using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Reloads current persisted human authority from identifiers. Never authenticates a background JWT or reuses saved permissions.</summary>
public sealed partial class ArtimationStoredActorAuthority(IArtimationConnectionControlPlaneScopeFactory controlPlanes, TimeProvider clock)
    : IArtimationStoredActorAuthority
{
    private sealed record PermissionRow(Guid MappingId, Guid PermissionId, string Name);
    private sealed record AuthoritySnapshot(Guid MembershipId, Guid RoleId, Guid? RelationshipId,
        IReadOnlyList<PermissionRow> Permissions, ActiveSecurityContext Context);

    public async Task<ArtimationStoredActorAuthorityLease> AcquireAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        Guid scheduleId, Guid scheduleVersionId, string expectedScheduleFingerprint,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(targetDb);
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(publication);
        var resources = new List<IAsyncDisposable>();
        try
        {
            var selected = await ArtimationRunScheduleService.RequireRuntimeAuthorizerAsync(targetDb, targetOrganizationId,
                scheduleId, scheduleVersionId, expectedScheduleFingerprint, connection, publication, cancellationToken);
            var control = await controlPlanes.OpenAsync(cancellationToken);
            resources.Add(control);
            var central = control.Db;
            ArtimationRunAdmissionFences.RequireProvider(central);
            if (central.ChangeTracker.HasChanges() || central.Database.CurrentTransaction is not null) throw Unavailable();
            if (central.Database.IsRelational())
                resources.Add(await central.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken));
            var version = selected.Version;
            // The exact live publication covers Target and canonical owner. Never take a second independent
            // SHARE behind a queued Organization writer when Actor equals either already-fenced Organization.
            await RequireOrganizationAsync(central, targetOrganizationId, connection, publication, cancellationToken);
            if (version.ActorOrganizationId != targetOrganizationId)
                await RequireOrganizationAsync(central, version.ActorOrganizationId, connection, publication, cancellationToken);
            await LockStringIdAsync<User>(central, version.RequestedByUserId.ToString("D"), cancellationToken);
            var snapshot = await ReadAuthorityAsync(central, version, selected.RequiresScript, null, true, cancellationToken);
            async Task RequireForCommitAsync(CancellationToken token)
            {
                try
                {
                    var currentVersion = await ArtimationRunScheduleService.RequireRuntimeAuthorizerAsync(targetDb, targetOrganizationId,
                        scheduleId, scheduleVersionId, expectedScheduleFingerprint, connection, publication, token);
                    if (central.Database.IsRelational() && central.Database.CurrentTransaction is null) throw Unavailable();
                    // Expiry is time-based and does not wait on row locks. Validate after the final staging/save await
                    // immediately before the one owned tenant commit, while the same central fences remain held.
                    await ReadAuthorityAsync(central, currentVersion.Version, currentVersion.RequiresScript, snapshot, false, token);
                    token.ThrowIfCancellationRequested();
                }
                catch (DbException) { throw Unavailable(); }
            }
            var lease = new ArtimationStoredActorAuthorityLease(snapshot.Context, resources.ToArray(), RequireForCommitAsync);
            resources.Clear();
            return lease;
        }
        catch (DbException) { throw Unavailable(); }
        catch (ArtimationConnectionAuthorityUnavailableException) { throw Unavailable(); }
        catch (UnauthorizedAccessException) { throw Denied(); }
        finally
        {
            Exception? failure = null;
            foreach (var resource in resources.AsEnumerable().Reverse())
            {
                try { await resource.DisposeAsync(); }
                catch (Exception exception) { failure ??= exception; }
            }
            if (failure is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private sealed record StoredActorPins(Guid UserId, Guid ActorOrganizationId, Guid TargetOrganizationId,
        Guid? AssessmentId, Guid? AuthorizerAssessmentId, string AccessPath, string? Designation, Guid? AccessGrantId);

    private Task<AuthoritySnapshot> ReadAuthorityAsync(ArtyDbContext db, ArtimationRunScheduleVersion version,
        bool requiresScript, AuthoritySnapshot? previous, bool acquireFences, CancellationToken token) =>
        ReadAuthorityAsync(db, new StoredActorPins(version.RequestedByUserId, version.ActorOrganizationId,
            version.TargetOrganizationId, version.AssessmentId, version.AuthorizerAssessmentId,
            version.AccessPath, version.Designation, version.AccessGrantId),
            context => ArtimationRunScheduleAuthority.Require(context, version.TargetOrganizationId,
                version.AssessmentId, "Create", requiresScript), previous, acquireFences, token);

    private async Task<AuthoritySnapshot> ReadAuthorityAsync(ArtyDbContext db, StoredActorPins pins,
        Action<ActiveSecurityContext> require, AuthoritySnapshot? previous, bool acquireFences, CancellationToken token)
    {
        var userId = pins.UserId.ToString("D");
        Guid roleId;
        OrganizationMembership membership;
        ThirdPartyAccessGrant? grant = null;
        OrganizationRelationship? relationship = null;
        if (pins.AccessPath == nameof(AccessPath.DirectMember))
        {
            if (pins.AuthorizerAssessmentId.HasValue) throw Denied();
            membership = await RequireMembershipAsync(db, userId, pins.TargetOrganizationId, acquireFences, token);
            roleId = membership.RoleId;
        }
        else if (pins.AccessPath == nameof(AccessPath.ProviderDelegated) && pins.AccessGrantId.HasValue)
        {
            if (acquireFences) await ArtimationRunAdmissionFences.LockAsync<ThirdPartyAccessGrant>(db, pins.AccessGrantId.Value, token);
            grant = await db.ThirdPartyAccessGrants.AsNoTracking().SingleOrDefaultAsync(value => value.Id == pins.AccessGrantId, token);
            if (grant is null || grant.AssessmentId != pins.AuthorizerAssessmentId || !grant.OrganizationRelationshipId.HasValue)
                throw Denied();
            if (acquireFences) await ArtimationRunAdmissionFences.LockAsync<OrganizationRelationship>(db, grant.OrganizationRelationshipId.Value, token);
            relationship = await db.OrganizationRelationships.AsNoTracking().SingleOrDefaultAsync(value => value.Id == grant.OrganizationRelationshipId, token)
                ?? throw Denied();
            membership = await RequireMembershipAsync(db, userId, pins.ActorOrganizationId, acquireFences, token);
            roleId = grant.RoleId;
        }
        else throw Denied();
        if (previous is not null && (previous.MembershipId != membership.Id || previous.RoleId != roleId ||
            previous.RelationshipId != relationship?.Id)) throw Denied();
        if (roleId == Guid.Empty) throw Denied();
        if (acquireFences) await ArtimationRunAdmissionFences.LockAsync<ArtyRole>(db, roleId, token);
        if (!await db.ArtyRoles.AsNoTracking().AnyAsync(value => value.Id == roleId, token)) throw Denied();
        var rows = acquireFences ? await ReadLockedPermissionsAsync(db, roleId, token) :
            await ReadPreviousPermissionsAsync(db, roleId, previous!.Permissions, token);
        var selection = new ArtimationPersistedActorSelection(pins.UserId, pins.ActorOrganizationId,
            pins.TargetOrganizationId, pins.AssessmentId, pins.AccessPath, pins.Designation, pins.AccessGrantId);
        // One canonical reader owns membership/grant/relationship liveness and AccessPermissionPolicy.
        // Its fresh names are intersected with the exact mapping/Permission rows captured under this operation's fences.
        var current = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(db, selection, clock.GetUtcNow().UtcDateTime, token)
            ?? throw Denied();
        var lockedNames = rows.Select(value => value.Name).ToHashSet(StringComparer.Ordinal);
        var effective = current.Permissions.Where(lockedNames.Contains);
        if (previous is not null) effective = effective.Where(previous.Context.Permissions.Contains);
        var context = current with { Permissions = effective.ToFrozenSet(StringComparer.Ordinal) };
        if (context.AssessmentId != pins.AuthorizerAssessmentId) throw Denied();
        try { require(context); }
        catch (UnauthorizedAccessException) { throw Denied(); }
        // Several database awaits may cross an expiry boundary. Recheck captured, fenced periods at the last possible point.
        if ((grant is not null && !IsCurrent(grant.IsActive, grant.RevokedAtUtc, grant.EffectiveFromUtc, grant.ExpiresAtUtc)) ||
            (relationship is not null && !IsCurrent(relationship.IsActive, relationship.RevokedAtUtc, relationship.EffectiveFromUtc, relationship.ExpiresAtUtc)))
            throw Denied();
        token.ThrowIfCancellationRequested();
        return new(membership.Id, roleId, relationship?.Id, rows, context);
    }
    private static async Task<OrganizationMembership> RequireMembershipAsync(ArtyDbContext db, string userId, Guid organizationId,
        bool acquireFence, CancellationToken token)
    {
        var selected = await db.OrganizationMemberships.AsNoTracking().SingleOrDefaultAsync(value =>
            value.UserId == userId && value.OrganizationId == organizationId, token) ?? throw Denied();
        if (acquireFence) await ArtimationRunAdmissionFences.LockAsync<OrganizationMembership>(db, selected.Id, token);
        var current = await db.OrganizationMemberships.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == selected.Id && value.UserId == userId && value.OrganizationId == organizationId, token) ?? throw Denied();
        return current;
    }
    private static async Task RequireOrganizationAsync(ArtyDbContext db, Guid organizationId,
        ArtimationConnectionAuthorityLease connection, ArtimationPublishedRecipeAdmissionLease publication, CancellationToken token)
    {
        var covered = publication.HoldsOrganizationFence(organizationId) ||
            (organizationId == connection.State.Descriptor.TargetOrganizationId && connection.HoldsTargetOrganizationFence);
        if (!covered) await ArtimationRunAdmissionFences.LockAsync<Organization>(db, organizationId, token);
        if (!await db.Organizations.AsNoTracking().AnyAsync(value => value.Id == organizationId && value.IsActive, token)) throw Denied();
    }
    private bool IsCurrent(bool active, DateTime? revoked, DateTime effective, DateTime? expires)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return active && !revoked.HasValue && effective.Kind == DateTimeKind.Utc && effective <= now &&
            (!expires.HasValue || (expires.Value.Kind == DateTimeKind.Utc && expires > now));
    }
    private static ArtimationStoredActorAuthorityException Denied() => ArtimationRunScheduleService.ActorDenied();
    private static ArtimationStoredActorAuthorityException Unavailable() => ArtimationRunScheduleService.ActorAuthorityUnavailable();
}
