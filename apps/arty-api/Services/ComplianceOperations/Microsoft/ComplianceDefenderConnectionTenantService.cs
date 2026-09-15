using Microsoft.AspNetCore.Http;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceDefenderConnectionTenantService
{
    public async Task<ComplianceDefenderResolvedConnection>
        ResolveAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId == Guid.Empty ||
            connectionId == Guid.Empty ||
            connectionVersionId == Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.connection.identity_required",
                "Target Organization, Artimation Connection, and Connection Version identities are required.");
        }

        Arty.Application.Artimation
            .ArtimationConnectionVersionDescriptor descriptor;

        try
        {
            descriptor =
                await new
                    ArtimationConnectionTenantService(
                        db)
                    .GetExecutableVersionAsync(
                        connectionId,
                        connectionVersionId,
                        targetOrganizationId,
                        cancellationToken);
        }
        catch (
            ArtimationNotFoundException)
        {
            throw Failure(
                StatusCodes.Status404NotFound,
                "compliance.defender.connection.not_found",
                "Configured Microsoft Defender Artimation Connection version was not found.");
        }
        catch (
            ArtimationPolicyException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.defender.connection.not_executable",
                "Configured Microsoft Defender Artimation Connection version is not executable for the Target Organization.");
        }

        if (
            !string.Equals(
                descriptor.ServiceType,
                ComplianceDefenderRuntimeRules
                    .ServiceType,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.connection.service_invalid",
                $"Compliance Defender collection requires a {ComplianceDefenderRuntimeRules.ServiceType} Artimation Connection.");
        }

        if (
            !string.Equals(
                descriptor.AuthenticationMode,
                ComplianceMicrosoftRuntimeRules
                    .ApplicationOAuthAuthenticationMode,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.connection.auth_mode_invalid",
                "Compliance Defender collection currently requires ApplicationOAuth.");
        }

        var persisted =
            await db
                .ArtimationConnectionVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            connectionVersionId &&
                        value.ArtimationConnectionId ==
                            connectionId,
                    cancellationToken);

        if (persisted is null)
        {
            throw Failure(
                StatusCodes.Status404NotFound,
                "compliance.defender.connection.not_found",
                "Configured Microsoft Defender Artimation Connection version was not found.");
        }

        if (
            string.IsNullOrWhiteSpace(
                persisted.CredentialReference) ||
            !persisted.CredentialReference
                .Trim()
                .StartsWith(
                    "secretref:",
                    StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.connection.credential_reference_invalid",
                "Microsoft Defender connector credentials must use an opaque secretref reference.");
        }

        var cloud =
            ComplianceDefenderRuntimeRules
                .ResolveCloud(
                    descriptor.CloudEnvironment);

        var approvedHosts =
            descriptor.ApprovedHosts
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        RequireApprovedHost(
            approvedHosts,
            cloud.ApiRoot.Host,
            "compliance.defender.connection.api_host_denied",
            "Microsoft Defender API");

        RequireApprovedHost(
            approvedHosts,
            cloud.TokenResourceRoot.Host,
            "compliance.defender.connection.token_resource_host_denied",
            "Microsoft Defender token resource");

        RequireApprovedHost(
            approvedHosts,
            cloud.AuthorityRoot.Host,
            "compliance.defender.connection.authority_host_denied",
            "Microsoft identity");

        var approvedScopes =
            descriptor.ApprovedScopes
                .Where(
                    value =>
                        !string.IsNullOrWhiteSpace(
                            value))
                .Select(
                    value =>
                        value.Trim())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        var metadata =
            ComplianceMicrosoftConnectionTenantService
                .ParseMetadata(
                    persisted.MetadataJson);

        return new(
            descriptor.ConnectionId,
            descriptor.ConnectionVersionId,
            descriptor.TargetOrganizationId,
            descriptor.VersionNumber,
            cloud.CloudEnvironment,
            descriptor.AuthenticationMode,
            descriptor.Fingerprint,
            cloud.ApiRoot,
            cloud.TokenResourceRoot,
            cloud.AuthorityRoot,
            metadata.DirectoryTenantId,
            metadata.ClientId,
            persisted.CredentialReference.Trim(),
            approvedHosts,
            approvedScopes);
    }

    private static void RequireApprovedHost(
        IReadOnlyCollection<string> approvedHosts,
        string requiredHost,
        string code,
        string label)
    {
        if (
            approvedHosts.Contains(
                requiredHost,
                StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        throw Failure(
            StatusCodes.Status403Forbidden,
            code,
            $"Artimation Connection must explicitly approve {label} host '{requiredHost}'.");
    }

    private static ComplianceMicrosoftRuntimeException
        Failure(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);
}