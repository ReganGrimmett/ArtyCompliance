using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Application.Integrations.SharePoint;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class
    ComplianceSharePointConnectionTenantService
{
    public async Task<ComplianceSharePointResolvedConnection>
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
                "compliance.sharepoint.connection.identity_required",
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
                "compliance.sharepoint.connection.not_found",
                "Configured SharePoint Artimation Connection version was not found.");
        }
        catch (ArtimationPolicyException)
        {
            throw Failure(
                StatusCodes.Status409Conflict,
                "compliance.sharepoint.connection.not_executable",
                "Configured SharePoint Artimation Connection version is not executable for the Target Organization.");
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
                "compliance.sharepoint.connection.not_found",
                "Configured SharePoint Artimation Connection version was not found.");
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
                "compliance.sharepoint.connection.credential_reference_invalid",
                "SharePoint connector credentials must use an opaque secretref reference.");
        }

        SharePointConnectionProfile profile;

        try
        {
            profile =
                SharePointIntegrationRules
                    .ResolveConnectionProfile(
                        descriptor,
                        persisted.MetadataJson);
        }
        catch (SharePointIntegrationValidationException exception)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance." +
                    exception.Code,
                exception.Message);
        }

        if (
            profile.TargetOrganizationId !=
                targetOrganizationId)
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.sharepoint.connection.target_mismatch",
                "SharePoint connection does not belong to the requested Target Organization.");
        }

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

        return new(
            profile,
            persisted.CredentialReference.Trim(),
            approvedHosts,
            approvedScopes);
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