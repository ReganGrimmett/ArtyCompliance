using System.Text;
using System.Text.Json;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Security;

namespace Arty.Api.Services.Integrations.SharePoint;

public sealed class SharePointIntegrationRuntimeException
    : Exception
{
    public SharePointIntegrationRuntimeException(
        int statusCode,
        string code,
        string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}

public sealed record SharePointResolvedConnection(
    SharePointConnectionProfile Profile,
    string CredentialReference);

public sealed record SharePointTokenRequest(
    SharePointResolvedConnection Connection,
    ActiveSecurityContext Actor);
public sealed record SharePointAuthorizedConnection(
    SharePointResolvedConnection Connection,
    ActiveSecurityContext Actor);

public static class SharePointAccessTokenGuard
{
    private static readonly IReadOnlySet<string>
        DisallowedBroadRoles =
            new HashSet<string>(
                new[]
                {
                    "Sites.Read.All",
                    "Sites.ReadWrite.All",
                    "Sites.FullControl.All",
                    "Files.Read.All",
                    "Files.ReadWrite.All"
                },
                StringComparer.OrdinalIgnoreCase);

    public static void Validate(
        string accessToken,
        Guid expectedDirectoryTenantId)
    {
        if (
            string.IsNullOrWhiteSpace(
                accessToken) ||
            expectedDirectoryTenantId ==
                Guid.Empty)
        {
            throw Failure(
                "sharepoint.token.invalid",
                "Microsoft Graph access token is invalid.");
        }

        var segments =
            accessToken.Split('.');

        if (segments.Length < 2)
        {
            throw Failure(
                "sharepoint.token.invalid",
                "Microsoft Graph access token is not a JWT.");
        }

        JsonDocument document;

        try
        {
            var payloadBytes =
                DecodeBase64Url(
                    segments[1]);

            document =
                JsonDocument.Parse(
                    payloadBytes);
        }
        catch (
            Exception exception)
            when (
                exception is FormatException ||
                exception is JsonException)
        {
            throw Failure(
                "sharepoint.token.invalid",
                "Microsoft Graph access token payload is invalid.");
        }

        using (document)
        {
            var root =
                document.RootElement;

            if (
                !root.TryGetProperty(
                    "tid",
                    out var tenantElement) ||
                tenantElement.ValueKind !=
                    JsonValueKind.String ||
                !Guid.TryParse(
                    tenantElement.GetString(),
                    out var actualTenantId) ||
                actualTenantId !=
                    expectedDirectoryTenantId)
            {
                throw Failure(
                    "sharepoint.token.tenant_mismatch",
                    "Microsoft Graph access token tenant does not match the configured SharePoint directory.");
            }

            if (
                !root.TryGetProperty(
                    "roles",
                    out var rolesElement) ||
                rolesElement.ValueKind !=
                    JsonValueKind.Array)
            {
                throw Failure(
                    "sharepoint.token.roles_missing",
                    "Microsoft Graph application roles are missing.");
            }

            var roles =
                rolesElement
                    .EnumerateArray()
                    .Where(
                        value =>
                            value.ValueKind ==
                                JsonValueKind.String)
                    .Select(
                        value =>
                            value.GetString() ??
                            string.Empty)
                    .Where(
                        value =>
                            !string.IsNullOrWhiteSpace(
                                value))
                    .ToHashSet(
                        StringComparer.OrdinalIgnoreCase);

            if (
                !roles.Contains(
                    SharePointIntegrationRules
                        .RequiredPermission))
            {
                throw Failure(
                    "sharepoint.token.sites_selected_missing",
                    "Microsoft Graph token does not contain Sites.Selected.");
            }

            var broadRole =
                roles.FirstOrDefault(
                    role =>
                        DisallowedBroadRoles
                            .Contains(role));

            if (broadRole is not null)
            {
                throw Failure(
                    "sharepoint.token.permission_too_broad",
                    $"Microsoft Graph token contains broad SharePoint role '{broadRole}'.");
            }
        }
    }

    private static byte[] DecodeBase64Url(
        string value)
    {
        var normalized =
            value
                .Replace('-', '+')
                .Replace('_', '/');

        normalized +=
            (normalized.Length % 4) switch
            {
                0 => string.Empty,
                2 => "==",
                3 => "=",
                _ => throw new FormatException(
                    "Invalid Base64Url payload.")
            };

        return Convert.FromBase64String(
            normalized);
    }

    private static SharePointIntegrationRuntimeException
        Failure(
            string code,
            string message)
    {
        return new SharePointIntegrationRuntimeException(
            StatusCodes.Status502BadGateway,
            code,
            message);
    }
}