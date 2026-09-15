using Microsoft.AspNetCore.Http;
using Arty.Api.Data.Tenant;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceMicrosoftConnectionTenantService
{
    private static readonly IReadOnlySet<string>
        SecretBearingMetadataKeys =
            new HashSet<string>(
                new[]
                {
                    "password",
                    "secret",
                    "clientsecret",
                    "accesstoken",
                    "refreshtoken",
                    "credentialvalue",
                    "secretvalue",
                    "authorizationheader"
                },
                StringComparer.Ordinal);

    public async Task<ComplianceMicrosoftResolvedConnection>
        ResolveAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (
            targetOrganizationId == Guid.Empty ||
            connectionId == Guid.Empty ||
            connectionVersionId == Guid.Empty)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.connection.identity_required",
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
                "compliance.microsoft.connection.not_found",
                "Configured Microsoft Artimation Connection version was not found.");
        }
        catch (
            ArtimationPolicyException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.microsoft.connection.not_executable",
                "Configured Microsoft Artimation Connection version is not executable for the Target Organization.");
        }

        if (
            !string.Equals(
                descriptor.ServiceType,
                ComplianceMicrosoftRuntimeRules
                    .MicrosoftGraphServiceType,
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.connection.service_invalid",
                "Compliance Microsoft collection requires a microsoft.graph Artimation Connection.");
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
                "compliance.microsoft.connection.auth_mode_invalid",
                "Compliance Microsoft collection currently requires ApplicationOAuth.");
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
                "compliance.microsoft.connection.not_found",
                "Configured Microsoft Artimation Connection version was not found.");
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
                "compliance.microsoft.connection.credential_reference_invalid",
                "Microsoft connector credentials must use an opaque secretref reference.");
        }

        var cloud =
            ComplianceMicrosoftRuntimeRules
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

        if (
            !approvedHosts.Contains(
                cloud.GraphRoot.Host,
                StringComparer.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.microsoft.connection.graph_host_denied",
                $"Artimation Connection must explicitly approve Microsoft Graph host '{cloud.GraphRoot.Host}'.");
        }

        if (
            !approvedHosts.Contains(
                cloud.AuthorityRoot.Host,
                StringComparer.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.microsoft.connection.authority_host_denied",
                $"Artimation Connection must explicitly approve Microsoft identity host '{cloud.AuthorityRoot.Host}'.");
        }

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
            ParseMetadata(
                persisted.MetadataJson);

        return new(
            descriptor.ConnectionId,
            descriptor.ConnectionVersionId,
            descriptor.TargetOrganizationId,
            descriptor.VersionNumber,
            cloud.CloudEnvironment,
            descriptor.AuthenticationMode,
            descriptor.Fingerprint,
            cloud.GraphRoot,
            cloud.AuthorityRoot,
            metadata.DirectoryTenantId,
            metadata.ClientId,
            persisted.CredentialReference.Trim(),
            approvedHosts,
            approvedScopes);
    }

    public static ComplianceMicrosoftConnectionMetadata
        ParseMetadata(
            string metadataJson)
    {
        if (string.IsNullOrWhiteSpace(
                metadataJson))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.connection.metadata_required",
                "Microsoft Artimation Connection metadata is required.");
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    metadataJson);

            if (
                document.RootElement.ValueKind !=
                    JsonValueKind.Object)
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.microsoft.connection.metadata_invalid",
                    "Microsoft connection metadata must be a JSON object.");
            }

            EnsureNoSecretBearingMetadata(
                document.RootElement);

            var tenantText =
                RequireString(
                    document.RootElement,
                    "directoryTenantId");

            var clientText =
                RequireString(
                    document.RootElement,
                    "clientId");

            if (
                !Guid.TryParse(
                    tenantText,
                    out var directoryTenantId) ||
                directoryTenantId ==
                    Guid.Empty)
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.microsoft.connection.tenant_invalid",
                    "directoryTenantId must be a non-empty GUID.");
            }

            if (
                !Guid.TryParse(
                    clientText,
                    out var clientId) ||
                clientId ==
                    Guid.Empty)
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.microsoft.connection.client_invalid",
                    "clientId must be a non-empty GUID.");
            }

            return new(
                directoryTenantId,
                clientId);
        }
        catch (ComplianceMicrosoftRuntimeException)
        {
            throw;
        }
        catch (JsonException)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.connection.metadata_invalid",
                "Microsoft connection metadata contains invalid JSON.");
        }
    }

    private static string RequireString(
        JsonElement root,
        string propertyName)
    {
        JsonElement value =
            default;

        var count =
            0;

        foreach (
            var property
            in root.EnumerateObject())
        {
            if (
                string.Equals(
                    property.Name,
                    propertyName,
                    StringComparison.OrdinalIgnoreCase))
            {
                value =
                    property.Value;

                count++;
            }
        }

        if (
            count != 1 ||
            value.ValueKind !=
                JsonValueKind.String)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.connection.metadata_missing",
                $"Microsoft connection metadata property '{propertyName}' is required exactly once.");
        }

        var text =
            value.GetString()?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(text) ||
            text.Length > 100)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.connection.metadata_invalid",
                $"Microsoft connection metadata property '{propertyName}' is invalid.");
        }

        return text;
    }

    private static void EnsureNoSecretBearingMetadata(
        JsonElement element)
    {
        if (
            element.ValueKind ==
                JsonValueKind.Object)
        {
            foreach (
                var property
                in element.EnumerateObject())
            {
                var normalizedName =
                    new string(
                        property.Name
                            .Where(
                                char.IsLetterOrDigit)
                            .Select(
                                char.ToLowerInvariant)
                            .ToArray());

                if (
                    SecretBearingMetadataKeys
                        .Contains(
                            normalizedName))
                {
                    throw Failure(
                        StatusCodes.Status422UnprocessableEntity,
                        "compliance.microsoft.connection.metadata_secret_forbidden",
                        "Microsoft connection metadata cannot contain secret-bearing properties.");
                }

                EnsureNoSecretBearingMetadata(
                    property.Value);
            }

            return;
        }

        if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var item
                in element.EnumerateArray())
            {
                EnsureNoSecretBearingMetadata(
                    item);
            }
        }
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