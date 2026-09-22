using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Services.Administration;

/// <summary>
/// Projects friendly, target-authorized synchronization configuration choices.
/// It does not call Microsoft, dereference secrets, or mutate identity state.
/// </summary>
public sealed class ApplicationUserSyncConfigurationService(
    ArtyDbContext db,
    ApplicationUserDirectoryService directory,
    IApplicationUserSyncConfigurationCatalog catalog,
    IConfiguration configuration)
{
    private const int MaximumAuthorities = 10;
    private const int MaximumRoles = 100;

    public async Task<ApplicationUserSyncConfigurationOptionsResult> GetAsync(
        ApplicationUserDirectoryTarget target,
        CancellationToken cancellationToken = default)
    {
        var issued =
            await directory.RequireManagementAsync(
                target,
                cancellationToken);

        var applicationText =
            configuration["Entra:ClientId"];

        if (!Guid.TryParse(
                applicationText,
                out var enterpriseApplicationId) ||
            enterpriseApplicationId == Guid.Empty)
        {
            throw Error(
                409,
                "enterprise_application_unavailable",
                "Arty authentication is not configured with a valid Enterprise Application identity.");
        }

        var authorityRows =
            await db.OrganizationIdentityProviders
                .AsNoTracking()
                .Where(value =>
                    value.OrganizationId == target.Id &&
                    value.ProviderType ==
                        IdentityProviderType.MicrosoftEntra &&
                    value.IsEnabled &&
                    value.Organization.IsActive)
                .OrderBy(value => value.Issuer)
                .ThenBy(value => value.Id)
                .Take(MaximumAuthorities + 1)
                .ToArrayAsync(cancellationToken);

        if (authorityRows.Length > MaximumAuthorities)
        {
            throw Error(
                409,
                "authority_limit",
                "Too many enabled Microsoft Entra authorities are configured for this target.");
        }

        var authorities =
            authorityRows
                .Select(value =>
                    Guid.TryParse(
                            value.ExternalTenantId,
                            out var tenantId) &&
                        tenantId != Guid.Empty
                        ? new
                        {
                            Provider = value,
                            TenantId = tenantId
                        }
                        : null)
                .Where(value => value is not null)
                .Select(value => value!)
                .ToArray();

        IReadOnlySet<string>? actorCeiling = null;

        if (issued.AccessPath == AccessPath.ProviderDelegated)
        {
            if (!issued.ActorOrganizationId.HasValue)
            {
                throw Error(
                    403,
                    "actor_missing",
                    "Delegated application-user management requires a valid provider actor.");
            }

            var actorPermissions =
                await db.OrganizationMemberships
                    .AsNoTracking()
                    .Where(member =>
                        member.OrganizationId ==
                            issued.ActorOrganizationId.Value &&
                        member.UserId ==
                            issued.UserId.ToString() &&
                        member.User.IsActive &&
                        member.Organization.IsActive)
                    .SelectMany(member =>
                        member.Role.RolePermissions
                            .Select(value =>
                                value.Permission.Name))
                    .ToArrayAsync(cancellationToken);

            actorCeiling =
                actorPermissions.ToHashSet(
                    StringComparer.Ordinal);
        }

        var roleRows =
            await db.ArtyRoles
                .AsNoTracking()
                .Include(value => value.RolePermissions)
                    .ThenInclude(value => value.Permission)
                .Where(role =>
                    db.OrganizationMemberships.Any(member =>
                        member.OrganizationId == target.Id &&
                        member.RoleId == role.Id &&
                        member.User.IsActive &&
                        member.Organization.IsActive))
                .OrderBy(role => role.Name)
                .ThenBy(role => role.Id)
                .Take(MaximumRoles + 1)
                .ToArrayAsync(cancellationToken);

        if (roleRows.Length > MaximumRoles)
        {
            throw Error(
                409,
                "role_limit",
                "Too many assigned Arty roles are available for synchronization configuration.");
        }

        var roles =
            roleRows
                .Select(role => new
                {
                    Role = role,
                    Permissions =
                        role.RolePermissions
                            .Select(value =>
                                value.Permission.Name)
                            .OrderBy(
                                value => value,
                                StringComparer.Ordinal)
                            .ToArray()
                })
                .Where(value =>
                    !string.IsNullOrWhiteSpace(
                        value.Role.Name) &&
                    value.Role.Name.Length <= 100 &&
                    value.Permissions.All(
                        ArtyPermissions.IsDefined) &&
                    value.Permissions
                        .Distinct(
                            StringComparer.Ordinal)
                        .Count() ==
                        value.Permissions.Length &&
                    value.Permissions.All(
                        issued.HasPermission) &&
                    (actorCeiling is null ||
                        value.Permissions.All(
                            actorCeiling.Contains)))
                .Select(value =>
                    new ApplicationUserSyncRoleOption(
                        value.Role.Id,
                        value.Role.Name,
                        value.Role.Description))
                .ToArray();

        var connections =
            await catalog.ListConnectionsAsync(
                target.Id,
                cancellationToken);

        var authorityTenants =
            authorities
                .Select(value => value.TenantId)
                .ToHashSet();

        var connectionOptions =
            connections
                .Where(value =>
                    authorityTenants.Contains(
                        value.DirectoryTenantId))
                .OrderBy(value =>
                    value.ConnectionKey,
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(value =>
                    value.VersionNumber)
                .Select(value =>
                    new ApplicationUserSyncConnectionOption(
                        value.ConnectionId,
                        value.ConnectionVersionId,
                        $"{value.ConnectionKey} Â· {value.CloudEnvironment} Â· version {value.VersionNumber}",
                        value.VersionNumber,
                        value.CloudEnvironment))
                .ToArray();

        var current =
            await directory.RequireManagementAsync(
                target,
                cancellationToken);

        RequireSame(
            issued,
            current);

        var authorityOptions =
            authorities
                .Select(
                    (value, index) =>
                        new ApplicationUserSyncAuthorityOption(
                            value.Provider.Id,
                            authorities.Length == 1
                                ? "Microsoft Entra ID"
                                : $"Microsoft Entra ID authority {index + 1}"))
                .ToArray();

        return new(
            target.Kind,
            target.Id,
            enterpriseApplicationId,
            "Arty enterprise application",
            authorityOptions,
            connectionOptions,
            roles);
    }

    private static void RequireSame(
        ActiveSecurityContext issued,
        ActiveSecurityContext current)
    {
        if (issued.UserId != current.UserId ||
            issued.TargetOrganizationId !=
                current.TargetOrganizationId ||
            issued.ActorOrganizationId !=
                current.ActorOrganizationId ||
            issued.AssessmentId != current.AssessmentId ||
            issued.AccessPath != current.AccessPath ||
            issued.Designation != current.Designation ||
            issued.AccessGrantId != current.AccessGrantId)
        {
            throw Error(
                409,
                "context_changed",
                "The administrative context changed while synchronization choices were loading.");
        }
    }

    private static ApplicationUserDirectoryException Error(
        int statusCode,
        string code,
        string message) =>
        new(
            statusCode,
            "users.sync-options." + code,
            message);
}
