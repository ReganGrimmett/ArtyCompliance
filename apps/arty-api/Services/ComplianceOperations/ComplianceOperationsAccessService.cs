using System.Collections.Frozen;
using Arty.Api.Data;
using Arty.Api.Services.Authority;
using Arty.Application.Auditing;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Contracts.ComplianceOperations;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class ComplianceOperationsAccessException : Exception
{
    public ComplianceOperationsAccessException(int statusCode, string code)
        : base("Compliance Operations access is unavailable for this target and operation.")
    {
        StatusCode = statusCode;
        Code = code;
    }
    public int StatusCode { get; }
    public string Code { get; }
}

/// <summary>In-process authority handle. HTTP endpoints return the separate public DTO,
/// never connection coordinates, secret references, or this handle.</summary>
public sealed class AuthorizedComplianceOperationsTarget
{
    internal AuthorizedComplianceOperationsTarget(
        ComplianceOperationsTarget target,
        ActiveSecurityContext securityContext,
        ResolvedOrganizationDataAuthority authority,
        string targetName,
        string actorName,
        DateTime evaluatedAtUtc)
    {
        Target = target;
        SecurityContext = securityContext;
        Authority = authority;
        TargetName = targetName;
        ActorName = actorName;
        EvaluatedAtUtc = evaluatedAtUtc;
    }
    public ComplianceOperationsTarget Target { get; }
    public ActiveSecurityContext SecurityContext { get; }
    public ResolvedOrganizationDataAuthority Authority { get; }
    public string TargetName { get; }
    public string ActorName { get; }
    public DateTime EvaluatedAtUtc { get; }

    public bool Can(string permission) =>
        ComplianceOperationsTargetPolicy.CanOperate(
            SecurityContext, Target, SecurityContext.Permissions, permission);

    public bool CanAccessSubject(string permission, string subject) =>
        ComplianceOperationsPermissionCatalog.CanAccessSubject(
            SecurityContext.Permissions, permission, subject);
}

public sealed class ComplianceOperationsAccessService
{
    private readonly ArtyDbContext _db;
    private readonly ICurrentSecurityContext _security;
    private readonly OrganizationDataAuthorityResolver _authority;
    private readonly ISecurityAuditWriter _audit;

    public ComplianceOperationsAccessService(
        ArtyDbContext db,
        ICurrentSecurityContext security,
        OrganizationDataAuthorityResolver authority,
        ISecurityAuditWriter audit)
    {
        _db = db;
        _security = security;
        _authority = authority;
        _audit = audit;
    }

    public async Task<AuthorizedComplianceOperationsTarget> RequireAsync(
        ComplianceOperationsTarget target,
        string permission,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!target.IsValid)
            throw new ComplianceOperationsAccessException(400, "compliance.target_invalid");

        var current = await _security.GetCurrentAsync(cancellationToken);
        if (!ComplianceOperationsTargetPolicy.Matches(current, target) ||
            !ComplianceOperationsPermissionCatalog.IsDefined(permission))
            throw await DeniedAsync(current, permission, "compliance.context_denied", cancellationToken);

        // Null was rejected by Matches; no caller-supplied permission or actor is accepted.
        var verified = current!;
        var userId = verified.UserId.ToString("D");
        var now = DateTime.UtcNow;
        string targetName;
        string actorName;
        IEnumerable<string> rolePermissions;

        if (verified.AccessPath == AccessPath.DirectMember)
        {
            var membership = await _db.OrganizationMemberships.AsNoTracking()
                .Include(value => value.User)
                .Include(value => value.Organization)
                .Include(value => value.Role).ThenInclude(value => value.RolePermissions)
                    .ThenInclude(value => value.Permission)
                .SingleOrDefaultAsync(value => value.UserId == userId &&
                    value.OrganizationId == target.Id, cancellationToken);

            if (membership is null || membership.User is null || !membership.User.IsActive ||
                membership.Organization is null || !membership.Organization.IsActive ||
                membership.Role is null)
                throw await DeniedAsync(verified, permission, "compliance.membership_denied", cancellationToken);

            targetName = membership.Organization.Name;
            actorName = targetName;
            rolePermissions = membership.Role.RolePermissions.Select(value => value.Permission.Name);
        }
        else
        {
            // ProviderSelf never enters this branch. A delegated request owns the customer's
            // records, not the provider's records, even for provider-hosted data instances.
            var grant = await _db.ThirdPartyAccessGrants.AsNoTracking()
                .Include(value => value.User)
                .Include(value => value.TargetOrganization)
                .Include(value => value.ActorOrganization)
                .Include(value => value.OrganizationRelationship)
                .Include(value => value.Role).ThenInclude(value => value.RolePermissions)
                    .ThenInclude(value => value.Permission)
                .SingleOrDefaultAsync(value =>
                    value.Id == verified.AccessGrantId &&
                    value.UserId == userId &&
                    value.TargetOrganizationId == target.Id &&
                    value.ActorOrganizationId == verified.ActorOrganizationId &&
                    value.AccessPath == AccessPath.ProviderDelegated &&
                    !value.AssessmentId.HasValue, cancellationToken);

            if (grant is null || !grant.IsActive || grant.RevokedAtUtc.HasValue ||
                grant.EffectiveFromUtc > now ||
                (grant.ExpiresAtUtc.HasValue && grant.ExpiresAtUtc.Value <= now) ||
                grant.Designation != verified.Designation ||
                grant.User is null || !grant.User.IsActive ||
                grant.TargetOrganization is null || !grant.TargetOrganization.IsActive ||
                grant.ActorOrganization is null || !grant.ActorOrganization.IsActive ||
                grant.Role is null || grant.OrganizationRelationship is null)
                throw await DeniedAsync(verified, permission, "compliance.grant_denied", cancellationToken);

            var relationship = grant.OrganizationRelationship;
            if (!relationship.IsActive || relationship.RevokedAtUtc.HasValue ||
                relationship.EffectiveFromUtc > now ||
                (relationship.ExpiresAtUtc.HasValue && relationship.ExpiresAtUtc.Value <= now) ||
                relationship.RelationshipType != OrganizationRelationshipType.ProviderClient ||
                relationship.SourceOrganizationId != verified.ActorOrganizationId ||
                relationship.TargetOrganizationId != target.Id)
                throw await DeniedAsync(verified, permission, "compliance.relationship_denied", cancellationToken);

            var activeActorMembership = await _db.OrganizationMemberships.AsNoTracking()
                .AnyAsync(value => value.UserId == userId &&
                    value.OrganizationId == verified.ActorOrganizationId &&
                    value.User.IsActive && value.Organization.IsActive, cancellationToken);
            if (!activeActorMembership)
                throw await DeniedAsync(verified, permission, "compliance.actor_membership_denied", cancellationToken);

            targetName = grant.TargetOrganization.Name;
            actorName = grant.ActorOrganization.Name;
            rolePermissions = grant.Role.RolePermissions.Select(value => value.Permission.Name);
        }

        // Intersect with, never augment, the current canonical request context.
        // A removed permission takes effect even if an upstream consumer retained a context.
        var effective = AccessPermissionPolicy.Apply(
                verified.AccessPath, verified.Designation, rolePermissions)
            .Where(verified.Permissions.Contains).ToHashSet(StringComparer.Ordinal);

        if (!ComplianceOperationsTargetPolicy.CanOperate(verified, target, effective, permission))
            throw await DeniedAsync(verified, permission, "compliance.permission_denied", cancellationToken);

        // Both logical branches use their OWN existing authoritative data instance.
        // The Organization identity is the owner, not an invented customer relationship.
        var resolvedAuthority = await _authority.ResolveAsync(target.Id, cancellationToken);
        if (resolvedAuthority.OrganizationId != target.Id)
            throw await DeniedAsync(verified, permission, "compliance.authority_denied", cancellationToken);

        return new AuthorizedComplianceOperationsTarget(target,
            verified with { Permissions = effective.ToFrozenSet(StringComparer.Ordinal) }, resolvedAuthority, targetName, actorName, now);
    }

    public async Task<AuthorizedComplianceOperationsTarget> RequireSubjectAsync(
        ComplianceOperationsTarget target,
        string permission,
        string subject,
        CancellationToken cancellationToken = default)
    {
        var access = await RequireAsync(target, permission, cancellationToken);
        if (!access.CanAccessSubject(permission, subject))
            throw await DeniedAsync(access.SecurityContext, permission,
                "compliance.subject_permission_denied", cancellationToken);
        return access;
    }

    public async Task<ComplianceOperationsAccessResponse> GetAccessAsync(
        ComplianceOperationsTarget target,
        CancellationToken cancellationToken = default)
    {
        var access = await RequireAsync(target, P.Workspace.View, cancellationToken);
        return new ComplianceOperationsAccessResponse(
            access.Target.Kind, access.Target.Id, access.TargetName,
            access.SecurityContext.UserId, access.SecurityContext.ActorOrganizationId!.Value,
            access.ActorName, access.SecurityContext.AccessPath.ToString(),
            access.SecurityContext.Designation?.ToString(),
            access.SecurityContext.AccessGrantId,
            Array.AsReadOnly(ComplianceOperationsPermissionCatalog.EffectivePermissions(access.SecurityContext.Permissions)
                .Where(access.Can).ToArray()),
            ComplianceOperationsPermissionCatalog.Definitions.ToDictionary(
                value => value.Key, value => value.RequiredPermissions, StringComparer.Ordinal),
            access.EvaluatedAtUtc);
    }

    private async Task<ComplianceOperationsAccessException> DeniedAsync(
        ActiveSecurityContext? current, string permission, string code,
        CancellationToken cancellationToken)
    {
        await _audit.WriteAsync(new SecurityAuditWriteRequest(
            EventType: SecurityAuditEventTypes.PermissionDenied,
            Outcome: SecurityAuditOutcomes.Denied,
            UserId: current?.UserId.ToString("D"),
            TargetOrganizationId: current?.TargetOrganizationId,
            ActorOrganizationId: current?.ActorOrganizationId,
            AccessPath: current?.AccessPath.ToString(),
            Designation: current?.Designation?.ToString(),
            AccessGrantId: current?.AccessGrantId,
            Permission: permission,
            Reason: code), cancellationToken);
        return new ComplianceOperationsAccessException(403, code);
    }
}
