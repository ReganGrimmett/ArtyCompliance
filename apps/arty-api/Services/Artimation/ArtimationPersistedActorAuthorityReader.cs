using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Server-only identity selection reconstructed from a verified immutable Binding or schedule version.</summary>
internal sealed record ArtimationPersistedActorSelection(Guid UserId, Guid ActorOrganizationId,
    Guid TargetOrganizationId, Guid? AssessmentId, string AccessPath, string? Designation, Guid? AccessGrantId);

/// <summary>Exact expiries materialized with the final joined Actor and private authority statement; no permission snapshot is issued.</summary>
internal sealed record ArtimationPersistedActorAuthoritySnapshot(ActiveSecurityContext Context,
    DateTime? GrantExpiresAtUtc, DateTime? RelationshipExpiresAtUtc, DateTime AuthorityExpiresAtUtc);

/// <summary>Fresh metadata reader shared by runner operations and fenced scheduling. Owns no context, lock, transaction or token.</summary>
internal static class ArtimationPersistedActorAuthorityReader
{
    internal static Task<ActiveSecurityContext?> ReadAsync(ArtyDbContext db, ArtimationPersistedActorSelection selection,
        CancellationToken cancellationToken = default) => ReadAtAsync(db, selection, DateTime.UtcNow, cancellationToken);

    internal static Task<ActiveSecurityContext?> ReadAtAsync(ArtyDbContext db, ArtimationPersistedActorSelection selection,
        DateTime nowUtc, CancellationToken cancellationToken = default) => ReadCoreAsync(db, selection, nowUtc, null, cancellationToken);

    // Server-only query composition: operations construct this predicate from their already-verified private
    // registration/workload/capacity pin. It is composed into the final Actor statement, never evaluated by this reader first.
    internal static Task<ActiveSecurityContext?> ReadGuardedAtAsync(ArtyDbContext db, ArtimationPersistedActorSelection selection,
        DateTime nowUtc, IQueryable<Guid> authorityIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(authorityIds);
        // A guard is an internal query from this exact canonical central context, never an in-memory
        // predicate or a query from a caller-selected database. Provider comparison performs no SQL.
        if (!ReferenceEquals(authorityIds.Provider, db.Organizations.AsQueryable().Provider))
            return Task.FromResult<ActiveSecurityContext?>(null);
        return ReadCoreAsync(db, selection, nowUtc, authorityIds, cancellationToken);
    }

    // The operation supplies both queries from the same private, verified predicate on this exact context.
    // The scalar MIN deadline and all Actor/role rows are loaded in the same final SQL statement.
    internal static async Task<ArtimationPersistedActorAuthoritySnapshot?> ReadBoundedGuardedAtAsync(
        ArtyDbContext db, ArtimationPersistedActorSelection selection, DateTime nowUtc,
        IQueryable<Guid> authorityIds, IQueryable<DateTime> authorityDeadlines, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(authorityIds);
        ArgumentNullException.ThrowIfNull(authorityDeadlines);
        var provider = db.Organizations.AsQueryable().Provider;
        if (!ReferenceEquals(authorityIds.Provider, provider) || !ReferenceEquals(authorityDeadlines.Provider, provider)) return null;
        var read = await ReadAuthorityCoreAsync(db, selection, nowUtc, authorityIds, authorityDeadlines, cancellationToken);
        if (read is null || !read.AuthorityExpiresAtUtc.HasValue) return null;
        var deadline = read.AuthorityExpiresAtUtc.Value;
        if (deadline.Kind != DateTimeKind.Utc || deadline <= nowUtc) return null;
        return new(read.Context, read.GrantExpiresAtUtc, read.RelationshipExpiresAtUtc, deadline);
    }

    private sealed record ActorRead(ActiveSecurityContext Context, DateTime? GrantExpiresAtUtc,
        DateTime? RelationshipExpiresAtUtc, DateTime? AuthorityExpiresAtUtc);

    private static async Task<ActiveSecurityContext?> ReadCoreAsync(ArtyDbContext db, ArtimationPersistedActorSelection selection,
        DateTime nowUtc, IQueryable<Guid>? authorityIds, CancellationToken cancellationToken) =>
        (await ReadAuthorityCoreAsync(db, selection, nowUtc, authorityIds, null, cancellationToken))?.Context;

    private static async Task<ActorRead?> ReadAuthorityCoreAsync(ArtyDbContext db, ArtimationPersistedActorSelection selection,
        DateTime nowUtc, IQueryable<Guid>? authorityIds, IQueryable<DateTime>? authorityDeadlines,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(selection);
        cancellationToken.ThrowIfCancellationRequested();
        if (selection.UserId == Guid.Empty || selection.ActorOrganizationId == Guid.Empty ||
            selection.TargetOrganizationId == Guid.Empty || selection.AssessmentId == Guid.Empty || nowUtc.Kind != DateTimeKind.Utc)
            return null;
        var user = selection.UserId.ToString("D");
        if (selection.AccessPath == nameof(AccessPath.DirectMember))
        {
            if (selection.ActorOrganizationId != selection.TargetOrganizationId || selection.AccessGrantId.HasValue ||
                selection.Designation is not null) return null;
            var members = db.OrganizationMemberships.AsNoTracking()
                .Include(value => value.User).Include(value => value.Organization)
                .Include(value => value.Role).ThenInclude(value => value.RolePermissions).ThenInclude(value => value.Permission)
                .AsSingleQuery();
            if (authorityIds is not null) members = members.Where(_ => authorityIds.Any());
            var selected = members.Where(value => value.UserId == user && value.OrganizationId == selection.TargetOrganizationId);
            OrganizationMembership? member;
            DateTime? authorityExpiry = null;
            if (authorityDeadlines is null) member = await selected.SingleOrDefaultAsync(cancellationToken);
            else
            {
                var bounded = await selected.Select(value => new
                {
                    Entity = value,
                    Deadline = authorityDeadlines.Select(deadline => (DateTime?)deadline).Min()
                }).SingleOrDefaultAsync(cancellationToken);
                member = bounded?.Entity;
                authorityExpiry = bounded?.Deadline;
            }
            if (member is null || member.User is null || !member.User.IsActive ||
                member.Organization is null || !member.Organization.IsActive || member.Role is null) return null;
            var directContext = new ActiveSecurityContext(selection.UserId, selection.TargetOrganizationId, selection.TargetOrganizationId,
                null, AccessPath.DirectMember, null, null, AccessPermissionPolicy.Apply(AccessPath.DirectMember,
                    null, member.Role.RolePermissions.Select(value => value.Permission.Name)));
            return new(directContext, null, null, authorityExpiry);
        }
        if (selection.AccessPath != nameof(AccessPath.ProviderDelegated) ||
            selection.ActorOrganizationId == selection.TargetOrganizationId || !selection.AccessGrantId.HasValue ||
            selection.AccessGrantId == Guid.Empty) return null;
        var grants = db.ThirdPartyAccessGrants.AsNoTracking().Include(value => value.User)
            .Include(value => value.TargetOrganization).Include(value => value.ActorOrganization)
            .Include(value => value.OrganizationRelationship).Include(value => value.Role)
                .ThenInclude(value => value.RolePermissions).ThenInclude(value => value.Permission)
            .AsSingleQuery();
        if (authorityIds is not null) grants = grants.Where(_ => authorityIds.Any());
        var selectedGrants = grants.Where(value => value.Id == selection.AccessGrantId &&
            value.UserId == user && value.TargetOrganizationId == selection.TargetOrganizationId &&
            value.ActorOrganizationId == selection.ActorOrganizationId && value.AccessPath == AccessPath.ProviderDelegated &&
            db.OrganizationMemberships.Any(member => member.UserId == user &&
                member.OrganizationId == selection.ActorOrganizationId && member.User.IsActive && member.Organization.IsActive));
        ThirdPartyAccessGrant? grant;
        DateTime? grantAuthorityExpiry = null;
        if (authorityDeadlines is null) grant = await selectedGrants.SingleOrDefaultAsync(cancellationToken);
        else
        {
            var bounded = await selectedGrants.Select(value => new
            {
                Entity = value,
                Deadline = authorityDeadlines.Select(deadline => (DateTime?)deadline).Min()
            }).SingleOrDefaultAsync(cancellationToken);
            grant = bounded?.Entity;
            grantAuthorityExpiry = bounded?.Deadline;
        }
        if (grant is null || grant.Designation?.ToString() != selection.Designation ||
            (grant.AssessmentId.HasValue && grant.AssessmentId != selection.AssessmentId) ||
            !Current(grant.IsActive, grant.RevokedAtUtc, grant.EffectiveFromUtc, grant.ExpiresAtUtc, nowUtc) ||
            grant.User is null || !grant.User.IsActive || grant.TargetOrganization is null || !grant.TargetOrganization.IsActive ||
            grant.ActorOrganization is null || !grant.ActorOrganization.IsActive || grant.Role is null ||
            !grant.OrganizationRelationshipId.HasValue || grant.OrganizationRelationship is null) return null;
        var relationship = grant.OrganizationRelationship;
        if (relationship.Id != grant.OrganizationRelationshipId ||
            relationship.SourceOrganizationId != selection.ActorOrganizationId ||
            relationship.TargetOrganizationId != selection.TargetOrganizationId ||
            relationship.RelationshipType != OrganizationRelationshipType.ProviderClient ||
            !Current(relationship.IsActive, relationship.RevokedAtUtc, relationship.EffectiveFromUtc, relationship.ExpiresAtUtc, nowUtc))
            return null;
        // Affiliation is an EXISTS predicate in the same final joined grant/role/permission snapshot.

        var providerContext = new ActiveSecurityContext(selection.UserId, selection.TargetOrganizationId, selection.ActorOrganizationId,
            grant.AssessmentId, grant.AccessPath, grant.Designation, grant.Id,
            AccessPermissionPolicy.Apply(grant.AccessPath, grant.Designation,
                grant.Role.RolePermissions.Select(value => value.Permission.Name)));
        return new(providerContext, grant.ExpiresAtUtc, relationship.ExpiresAtUtc, grantAuthorityExpiry);
    }

    private static bool Current(bool active, DateTime? revoked, DateTime effective, DateTime? expires, DateTime now) =>
        active && !revoked.HasValue && effective.Kind == DateTimeKind.Utc && effective <= now &&
        (!expires.HasValue || (expires.Value.Kind == DateTimeKind.Utc && expires > now));
}
