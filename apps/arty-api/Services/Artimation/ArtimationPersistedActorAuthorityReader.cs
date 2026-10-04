using Arty.Api.Data;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

/// <summary>Server-only identity selection reconstructed from a verified immutable Binding or schedule version.</summary>
internal sealed record ArtimationPersistedActorSelection(Guid UserId, Guid ActorOrganizationId,
    Guid TargetOrganizationId, Guid? AssessmentId, string AccessPath, string? Designation, Guid? AccessGrantId);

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

    private static async Task<ActiveSecurityContext?> ReadCoreAsync(ArtyDbContext db, ArtimationPersistedActorSelection selection,
        DateTime nowUtc, IQueryable<Guid>? authorityIds, CancellationToken cancellationToken)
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
            var member = await members.SingleOrDefaultAsync(value => value.UserId == user &&
                    value.OrganizationId == selection.TargetOrganizationId, cancellationToken);
            if (member is null || member.User is null || !member.User.IsActive ||
                member.Organization is null || !member.Organization.IsActive || member.Role is null) return null;
            return new(selection.UserId, selection.TargetOrganizationId, selection.TargetOrganizationId,
                null, AccessPath.DirectMember, null, null, AccessPermissionPolicy.Apply(AccessPath.DirectMember,
                    null, member.Role.RolePermissions.Select(value => value.Permission.Name)));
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
        var grant = await grants.SingleOrDefaultAsync(value => value.Id == selection.AccessGrantId &&
                value.UserId == user && value.TargetOrganizationId == selection.TargetOrganizationId &&
                value.ActorOrganizationId == selection.ActorOrganizationId && value.AccessPath == AccessPath.ProviderDelegated &&
                db.OrganizationMemberships.Any(member => member.UserId == user &&
                    member.OrganizationId == selection.ActorOrganizationId && member.User.IsActive && member.Organization.IsActive),
                cancellationToken);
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

        return new(selection.UserId, selection.TargetOrganizationId, selection.ActorOrganizationId,
            grant.AssessmentId, grant.AccessPath, grant.Designation, grant.Id,
            AccessPermissionPolicy.Apply(grant.AccessPath, grant.Designation,
                grant.Role.RolePermissions.Select(value => value.Permission.Name)));
    }

    private static bool Current(bool active, DateTime? revoked, DateTime effective, DateTime? expires, DateTime now) =>
        active && !revoked.HasValue && effective.Kind == DateTimeKind.Utc && effective <= now &&
        (!expires.HasValue || (expires.Value.Kind == DateTimeKind.Utc && expires > now));
}
