using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Integrations.SharePoint;

public sealed class SharePointIntegrationTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    private readonly SharePointGraphClient
        _graphClient;

    public SharePointIntegrationTenantService(
        ICurrentSecurityContext securityContext,
        SharePointGraphClient graphClient)
    {
        _securityContext =
            securityContext;

        _graphClient =
            graphClient;
    }

    public async Task<SharePointConnectionProfile>
        GetProfileAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireCurrentAsync(
                organizationId,
                cancellationToken);

        var resolved =
            await ResolveAsync(
                db,
                organizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        return resolved.Profile;
    }

    public async Task<SharePointItemDescriptor>
        GetItemAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string itemId,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireCurrentAsync(
                organizationId,
                cancellationToken);

        var resolved =
            await ResolveAsync(
                db,
                organizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        return await _graphClient
            .GetItemAsync(
                resolved,
                current,
                itemId,
                cancellationToken);
    }

    public async Task<SharePointChildrenResult>
        ListChildrenAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string itemId,
            int take,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequireCurrentAsync(
                organizationId,
                cancellationToken);

        var resolved =
            await ResolveAsync(
                db,
                organizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        return await _graphClient
            .ListChildrenAsync(
                resolved,
                current,
                itemId,
                take,
                cancellationToken);
    }

    public async Task<SharePointAuthorizedConnection>
        ResolveAuthorizedAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            IReadOnlyCollection<string>
                requiredPermissions,
            CancellationToken cancellationToken = default)
    {
        var current =
            await RequirePermissionsAsync(
                organizationId,
                requiredPermissions,
                cancellationToken);

        var resolved =
            await ResolveAsync(
                db,
                organizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        return new SharePointAuthorizedConnection(
            resolved,
            current);
    }

    private async Task<ActiveSecurityContext>
        RequirePermissionsAsync(
            Guid organizationId,
            IReadOnlyCollection<string>
                requiredPermissions,
            CancellationToken cancellationToken)
    {
        if (
            requiredPermissions is null ||
            requiredPermissions.Count == 0)
        {
            throw new UnauthorizedAccessException(
                "At least one explicit integration permission is required.");
        }

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId ||
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            throw new UnauthorizedAccessException(
                "SharePoint integration access is forbidden.");
        }

        foreach (
            var permission
            in requiredPermissions)
        {
            if (
                string.IsNullOrWhiteSpace(
                    permission) ||
                !current.HasPermission(
                    permission))
            {
                throw new UnauthorizedAccessException(
                    "Required SharePoint integration permission is missing.");
            }
        }

        return current;
    }
    private async Task<SharePointResolvedConnection>
        ResolveAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (
            organizationId ==
                Guid.Empty ||
            connectionId ==
                Guid.Empty ||
            connectionVersionId ==
                Guid.Empty)
        {
            throw new SharePointIntegrationValidationException(
                "sharepoint.connection.identity_required",
                "Organization, connection, and connection-version identities are required.");
        }

        var connectionService =
            new ArtimationConnectionTenantService(
                db);

        var descriptor =
            await connectionService
                .GetExecutableVersionAsync(
                    connectionId,
                    connectionVersionId,
                    organizationId,
                    cancellationToken);

        var persisted =
            await db
                .ArtimationConnectionVersions
                .AsNoTracking()
                .SingleAsync(
                    value =>
                        value.Id ==
                            connectionVersionId &&
                        value.ArtimationConnectionId ==
                            connectionId,
                    cancellationToken);

        if (
            string.IsNullOrWhiteSpace(
                persisted.CredentialReference))
        {
            throw new SharePointIntegrationValidationException(
                "sharepoint.connection.credential_required",
                "The SharePoint connection requires an opaque credential reference.");
        }

        var profile =
            SharePointIntegrationRules
                .ResolveConnectionProfile(
                    descriptor,
                    persisted.MetadataJson);

        if (
            profile.TargetOrganizationId !=
                organizationId)
        {
            throw new UnauthorizedAccessException(
                "SharePoint connection does not belong to the requested Target Organization.");
        }

        return new SharePointResolvedConnection(
            profile,
            persisted.CredentialReference);
    }

    private async Task<ActiveSecurityContext>
        RequireCurrentAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId ||
            !current.HasPermission(
                ArtyPermissions.Integration.View) ||
            current.AccessPath ==
                AccessPath.ExternalGrant)
        {
            throw new UnauthorizedAccessException(
                "SharePoint integration access is forbidden.");
        }

        return current;
    }
}