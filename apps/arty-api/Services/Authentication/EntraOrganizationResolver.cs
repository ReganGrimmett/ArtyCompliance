using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Contracts.Identity;
using Arty.Contracts.Organizations;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Authentication;

public sealed class EntraOrganizationResolver
    : IEntraOrganizationResolver
{
    private readonly ArtyDbContext _dbContext;

    public EntraOrganizationResolver(
        ArtyDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OrganizationResponse>>
        GetOrganizationsAsync(
            string userId,
            string tenantId,
            CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeTenantId(
                userId,
                tenantId,
                out var normalizedTenantId))
        {
            return Array.Empty<OrganizationResponse>();
        }

        return await _dbContext.OrganizationMemberships
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId &&
                x.User.IsActive &&
                x.Organization.IsActive &&
                x.Organization.IdentityProviders.Any(provider =>
                    provider.ProviderType ==
                        IdentityProviderType.MicrosoftEntra &&
                    provider.ExternalTenantId ==
                        normalizedTenantId &&
                    provider.IsEnabled))
            .OrderBy(x => x.Organization.Name)
            .Select(x => new OrganizationResponse
            {
                Id = x.OrganizationId,
                Name = x.Organization.Name,
                Slug = x.Organization.Slug,
                Role = x.Role.Name
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkspaceContextResponse>>
        GetWorkspacesAsync(
            string userId,
            string tenantId,
            CancellationToken cancellationToken = default)
    {
        if (!TryNormalizeTenantId(
                userId,
                tenantId,
                out var normalizedTenantId))
        {
            return Array.Empty<WorkspaceContextResponse>();
        }

        var now = DateTime.UtcNow;

        var direct =
            await _dbContext.OrganizationMemberships
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    x.User.IsActive &&
                    x.Organization.IsActive &&
                    x.Organization.IdentityProviders.Any(provider =>
                        provider.ProviderType ==
                            IdentityProviderType.MicrosoftEntra &&
                        provider.ExternalTenantId ==
                            normalizedTenantId &&
                        provider.IsEnabled))
                .Select(x => new WorkspaceContextResponse
                {
                    TargetOrganizationId =
                        x.OrganizationId,

                    TargetOrganizationName =
                        x.Organization.Name,

                    TargetOrganizationSlug =
                        x.Organization.Slug,

                    ActorOrganizationId =
                        x.OrganizationId,

                    ActorOrganizationName =
                        x.Organization.Name,

                    Role =
                        x.Role.Name,

                    AccessPath =
                        AccessPath.DirectMember.ToString(),

                    Designation =
                        null,

                    AccessGrantId =
                        null
                })
                .ToListAsync(cancellationToken);

        var delegated =
            await _dbContext.ThirdPartyAccessGrants
                .AsNoTracking()
                .Where(x =>
                    x.UserId == userId &&
                    x.User.IsActive &&
                    x.TargetOrganization.IsActive &&
                    x.IsActive &&
                    x.RevokedAtUtc == null &&
                    x.EffectiveFromUtc <= now &&
                    (
                        x.ExpiresAtUtc == null ||
                        x.ExpiresAtUtc > now
                    ) &&
                    (
                        (
                            x.AccessPath ==
                                AccessPath.ExternalGrant &&
                            x.Designation != null &&
                            x.ActorOrganizationId == null &&
                            x.OrganizationRelationshipId == null
                        )
                        ||
                        (
                            x.AccessPath ==
                                AccessPath.ProviderDelegated &&
                            x.ActorOrganizationId != null &&
                            x.ActorOrganization != null &&
                            x.ActorOrganization.IsActive &&
                            x.OrganizationRelationshipId != null &&
                            x.OrganizationRelationship != null &&
                            x.OrganizationRelationship.IsActive &&
                            x.OrganizationRelationship.RevokedAtUtc == null &&
                            x.OrganizationRelationship.EffectiveFromUtc <= now &&
                            (
                                x.OrganizationRelationship.ExpiresAtUtc == null ||
                                x.OrganizationRelationship.ExpiresAtUtc > now
                            ) &&
                            x.OrganizationRelationship.RelationshipType ==
                                OrganizationRelationshipType.ProviderClient &&
                            x.OrganizationRelationship.SourceOrganizationId ==
                                x.ActorOrganizationId &&
                            x.OrganizationRelationship.TargetOrganizationId ==
                                x.TargetOrganizationId &&
                            _dbContext.OrganizationMemberships.Any(membership =>
                                membership.UserId == userId &&
                                membership.OrganizationId ==
                                    x.ActorOrganizationId &&
                                membership.User.IsActive &&
                                membership.Organization.IsActive) &&
                            x.ActorOrganization.IdentityProviders.Any(provider =>
                                provider.ProviderType ==
                                    IdentityProviderType.MicrosoftEntra &&
                                provider.ExternalTenantId ==
                                    normalizedTenantId &&
                                provider.IsEnabled)
                        )
                    ))
                .Select(x => new WorkspaceContextResponse
                {
                    TargetOrganizationId =
                        x.TargetOrganizationId,

                    TargetOrganizationName =
                        x.TargetOrganization.Name,

                    TargetOrganizationSlug =
                        x.TargetOrganization.Slug,

                    ActorOrganizationId =
                        x.ActorOrganizationId,

                    ActorOrganizationName =
                        x.ActorOrganization != null
                            ? x.ActorOrganization.Name
                            : null,

                    Role =
                        x.Role.Name,

                    AccessPath =
                        x.AccessPath.ToString(),

                    Designation =
                        x.Designation.HasValue
                            ? x.Designation.Value.ToString()
                            : null,

                    AccessGrantId =
                        x.Id
                })
                .ToListAsync(cancellationToken);

        return direct
            .Concat(delegated)
            .OrderBy(x => x.TargetOrganizationName)
            .ThenBy(x => x.AccessPath)
            .ThenBy(x => x.ActorOrganizationName)
            .ToList();
    }

    private static bool TryNormalizeTenantId(
        string userId,
        string tenantId,
        out string normalizedTenantId)
    {
        normalizedTenantId = string.Empty;

        if (string.IsNullOrWhiteSpace(userId) ||
            !Guid.TryParse(
                tenantId,
                out var parsedTenantId))
        {
            return false;
        }

        normalizedTenantId =
            parsedTenantId.ToString("D");

        return true;
    }
}