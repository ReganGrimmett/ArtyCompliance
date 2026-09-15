using Microsoft.AspNetCore.Http;
using Arty.Api.Data.Tenant;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceAzureConnectionTenantService
{
    public async Task<ComplianceAzureResolvedConnection>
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
                "compliance.azure.connection.identity_required",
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
        catch (ArtimationNotFoundException)
        {
            throw Failure(
                StatusCodes.Status404NotFound,
                "compliance.azure.connection.not_found",
                "Configured Azure Artimation Connection version was not found.");
        }
        catch (ArtimationPolicyException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.azure.connection.not_executable",
                "Configured Azure Artimation Connection version is not executable for the Target Organization.");
        }

        if (
            !string.Equals(
                descriptor.ServiceType,
                ComplianceAzureRuntimeRules
                    .ServiceType,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.connection.service_invalid",
                "Azure collection requires a microsoft.azure.resource-manager Artimation Connection.");
        }

        if (
            !string.Equals(
                descriptor.AuthenticationMode,
                ComplianceAzureRuntimeRules
                    .ApplicationOAuthAuthenticationMode,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.connection.auth_mode_invalid",
                "Azure Resource Manager collection requires ApplicationOAuth.");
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
                "compliance.azure.connection.not_found",
                "Configured Azure Artimation Connection version was not found.");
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
                "compliance.azure.connection.credential_reference_invalid",
                "Azure connector credentials must use an opaque secretref reference.");
        }

        var cloud =
            ComplianceAzureRuntimeRules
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
            "compliance.azure.connection.arm_host_denied",
            "Azure Resource Manager");

        RequireApprovedHost(
            approvedHosts,
            cloud.TokenResourceRoot.Host,
            "compliance.azure.connection.token_resource_host_denied",
            "Azure token resource");

        RequireApprovedHost(
            approvedHosts,
            cloud.AuthorityRoot.Host,
            "compliance.azure.connection.authority_host_denied",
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

        /*
         * Reuse the canonical Microsoft identity-metadata parser.
         * It validates directoryTenantId/clientId and recursively
         * rejects secret-bearing metadata keys before Azure-specific
         * subscription metadata is consumed.
         */
        var metadata =
            ComplianceMicrosoftConnectionTenantService
                .ParseMetadata(
                    persisted.MetadataJson);

        var subscriptionIds =
            ParseSubscriptionIds(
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
            approvedScopes,
            subscriptionIds);
    }

    private static IReadOnlyList<Guid>
        ParseSubscriptionIds(
            string metadataJson)
    {
        try
        {
            using var document =
                JsonDocument.Parse(
                    metadataJson);

            if (
                document.RootElement.ValueKind !=
                    JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(
                    "subscriptionIds",
                    out var subscriptions) ||
                subscriptions.ValueKind !=
                    JsonValueKind.Array)
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.azure.connection.subscriptions_required",
                    "Azure Artimation Connection metadata must contain subscriptionIds.");
            }

            var values =
                new HashSet<Guid>();

            foreach (
                var subscription
                in subscriptions.EnumerateArray())
            {
                if (
                    subscription.ValueKind !=
                        JsonValueKind.String ||
                    !Guid.TryParse(
                        subscription.GetString(),
                        out var subscriptionId) ||
                    subscriptionId ==
                        Guid.Empty)
                {
                    throw Failure(
                        StatusCodes.Status422UnprocessableEntity,
                        "compliance.azure.connection.subscription_invalid",
                        "Azure subscriptionIds must contain non-empty GUID values.");
                }

                values.Add(
                    subscriptionId);
            }

            if (values.Count == 0)
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.azure.connection.subscriptions_required",
                    "Azure Artimation Connection must govern at least one subscription.");
            }

            if (values.Count > 250)
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.azure.connection.subscription_limit_exceeded",
                    "Azure Artimation Connection exceeds the permitted subscription count.");
            }

            return values
                .OrderBy(
                    value =>
                        value)
                .ToArray();
        }
        catch (ComplianceMicrosoftRuntimeException)
        {
            throw;
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.connection.metadata_invalid",
                "Azure connection metadata contains invalid JSON.");
        }
    }

    private static void RequireApprovedHost(
        IReadOnlyCollection<string> approvedHosts,
        string host,
        string code,
        string label)
    {
        if (
            approvedHosts.Contains(
                host,
                StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        throw Failure(
            StatusCodes.Status403Forbidden,
            code,
            $"Artimation Connection must explicitly approve {label} host '{host}'.");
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