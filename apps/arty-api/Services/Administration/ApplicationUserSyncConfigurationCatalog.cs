using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Services;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Administration;

/// <summary>
/// Reads only executable, current Microsoft Graph connection versions from the
/// target tenant database. Secret references remain opaque and are never
/// returned to the caller.
/// </summary>
public sealed class ApplicationUserSyncConfigurationCatalog(
    TenantDbContextResolver databases,
    ComplianceMicrosoftConnectionTenantService connections)
    : IApplicationUserSyncConfigurationCatalog
{
    private const int MaximumConnections = 100;

    private static readonly IReadOnlySet<string> RequiredPermissions =
        new HashSet<string>(
            new[]
            {
                "Application.Read.All",
                "GroupMember.Read.All",
                "User.Read.All"
            },
            StringComparer.Ordinal);

    public static IReadOnlySet<string> RequiredGraphPermissions =>
        RequiredPermissions;

    public async Task<IReadOnlyList<ApplicationUserSyncConnectionCatalogItem>>
        ListConnectionsAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        if (targetOrganizationId == Guid.Empty)
        {
            throw Error(
                400,
                "target_invalid",
                "A valid target organization is required.");
        }

        await using var tenant =
            await databases.CreateAsync(
                targetOrganizationId,
                cancellationToken);

        var candidates =
            await tenant.ArtimationConnectionVersions
                .AsNoTracking()
                .Include(value => value.Connection)
                .Where(value =>
                    value.Connection.TargetOrganizationId ==
                        targetOrganizationId &&
                    value.Connection.ServiceType ==
                        ComplianceMicrosoftRuntimeRules
                            .MicrosoftGraphServiceType &&
                    value.Connection.Status ==
                        ArtimationConnectionStatuses.Active &&
                    value.Connection.CurrentPublishedVersionNumber ==
                        value.VersionNumber &&
                    value.AuthenticationMode ==
                        ComplianceMicrosoftRuntimeRules
                            .ApplicationOAuthAuthenticationMode)
                .OrderBy(value => value.Connection.Key)
                .ThenBy(value => value.VersionNumber)
                .ThenBy(value => value.Id)
                .Take(MaximumConnections + 1)
                .ToArrayAsync(cancellationToken);

        if (candidates.Length > MaximumConnections)
        {
            throw Error(
                409,
                "connection_limit",
                "Too many executable Microsoft Graph connections are configured for this target.");
        }

        var result =
            new List<ApplicationUserSyncConnectionCatalogItem>(
                candidates.Length);

        foreach (var candidate in candidates)
        {
            ComplianceMicrosoftResolvedConnection resolved;

            try
            {
                resolved =
                    await connections.ResolveAsync(
                        tenant,
                        targetOrganizationId,
                        candidate.Connection.Id,
                        candidate.Id,
                        cancellationToken);
            }
            catch (ComplianceMicrosoftRuntimeException)
            {
                // Invalid, stale, or non-executable connection versions are
                // not offered as management choices.
                continue;
            }

            if (resolved.DirectoryTenantId == Guid.Empty ||
                RequiredPermissions.Any(required =>
                    !resolved.ApprovedScopes.Contains(
                        required,
                        StringComparer.Ordinal)))
            {
                continue;
            }

            var key =
                string.IsNullOrWhiteSpace(candidate.Connection.Key)
                    ? "Microsoft Graph"
                    : candidate.Connection.Key.Trim();

            var cloud =
                string.IsNullOrWhiteSpace(resolved.CloudEnvironment)
                    ? "Microsoft cloud"
                    : resolved.CloudEnvironment.Trim();

            result.Add(
                new ApplicationUserSyncConnectionCatalogItem(
                    resolved.ConnectionId,
                    resolved.ConnectionVersionId,
                    key,
                    resolved.VersionNumber,
                    cloud,
                    resolved.DirectoryTenantId));
        }

        return result;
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
