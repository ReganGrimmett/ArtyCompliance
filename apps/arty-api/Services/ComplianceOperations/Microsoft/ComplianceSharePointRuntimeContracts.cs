using Arty.Application.Integrations.SharePoint;
using Arty.Api.Services.Integrations.SharePoint;
using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record ComplianceSharePointResolvedConnection(
    SharePointConnectionProfile Profile,
    string CredentialReference,
    IReadOnlyList<string> ApprovedHosts,
    IReadOnlyList<string> ApprovedScopes)
{
    public Guid ConnectionId =>
        Profile.ConnectionId;

    public Guid ConnectionVersionId =>
        Profile.ConnectionVersionId;

    public Guid TargetOrganizationId =>
        Profile.TargetOrganizationId;

    public int VersionNumber =>
        Profile.VersionNumber;

    public string CloudEnvironment =>
        Profile.CloudEnvironment;

    public string AuthenticationMode =>
        Profile.AuthenticationMode;

    public string ConnectionFingerprint =>
        Profile.ConnectionFingerprint;

    public Uri GraphRoot =>
        Profile.GraphRoot;

    public Uri AuthorityRoot =>
        Profile.AuthorityRoot;

    public Guid DirectoryTenantId =>
        Profile.DirectoryTenantId;

    public Guid ClientId =>
        Profile.ClientId;

    public string SourceAuthorityKey =>
        DirectoryTenantId.ToString("D");
}

public sealed record ComplianceSharePointTokenRequest(
    ComplianceSharePointResolvedConnection Connection,
    IReadOnlyCollection<string> RequiredPermissions,
    ComplianceMicrosoftExecutionContext Execution);

public interface IComplianceSharePointAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(
        ComplianceSharePointTokenRequest request,
        CancellationToken cancellationToken = default);
}

public enum ComplianceSharePointGraphRequestKind
{
    SiteGrantPermissions = 1,
    LibraryPermissions = 2
}

public sealed record ComplianceSharePointGraphPage(
    IReadOnlyList<JsonElement> Items,
    Uri? NextLink);

public sealed record ComplianceSharePointCollectorContext(
    ComplianceSharePointResolvedConnection Connection,
    ComplianceMicrosoftExecutionContext Execution,
    string Mode,
    string? CursorKind,
    string? CursorValue,
    Guid SyncRunId,
    IComplianceMicrosoftObservationSink Sink);

public sealed record ComplianceSharePointCollectorResult(
    string? CursorKind = null,
    string? CursorValue = null,
    bool SnapshotAuthoritative = true,
    string? CapabilityLimitationCode = null);

public interface IComplianceSharePointInventoryCollector
{
    string SourceKey { get; }

    string ScopeKey { get; }

    IReadOnlyCollection<string>
        RequiredPermissions { get; }

    Task<ComplianceSharePointCollectorResult> CollectAsync(
        ComplianceSharePointCollectorContext context,
        CancellationToken cancellationToken = default);
}

public interface
    IComplianceSharePointSnapshotReconciliationCollector
{
    IReadOnlyCollection<string>
        SnapshotObjectKinds { get; }

    bool ShouldReconcileSnapshot(
        string mode);
}

public sealed record ComplianceSharePointSyncCommand(
    Guid TargetOrganizationId,
    string SourceKey,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceSharePointSyncResult(
    Guid SyncRunId,
    string Status,
    string SourceKey,
    string SourceAuthorityKey,
    string ScopeKey,
    string Mode,
    Guid ConnectionId,
    Guid ConnectionVersionId,
    bool WasReplay,
    string? CapabilityLimitationCode = null);

public static class ComplianceSharePointRuntimeRules
{
    public const string RequiredPermission =
        "Sites.Selected";

    public const string MicrosoftGraphApplicationId =
        "00000003-0000-0000-c000-000000000000";

    public static IReadOnlyList<string>
        NormalizeRequiredPermissions(
            ComplianceSharePointResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        ArgumentNullException.ThrowIfNull(
            requiredPermissions);

        var required =
            requiredPermissions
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
            required.Length != 1 ||
            !string.Equals(
                required[0],
                RequiredPermission,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.permission.invalid",
                "Compliance SharePoint collection requires only Sites.Selected.");
        }

        if (
            !connection.ApprovedScopes.Contains(
                RequiredPermission,
                StringComparer.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.sharepoint.permission.not_approved",
                "The configured Artimation Connection does not approve Sites.Selected.");
        }

        return required;
    }

    public static Uri BuildSiteGrantPermissionsUri(
        ComplianceSharePointResolvedConnection connection)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        var siteId =
            Uri.EscapeDataString(
                connection.Profile.SiteId);

        var uri =
            new Uri(
                $"{connection.GraphRoot.AbsoluteUri.TrimEnd('/')}/v1.0/sites/{siteId}/permissions",
                UriKind.Absolute);

        ValidateGraphUri(
            uri,
            connection,
            ComplianceSharePointGraphRequestKind
                .SiteGrantPermissions);

        return uri;
    }

    public static Uri BuildLibraryPermissionsUri(
        ComplianceSharePointResolvedConnection connection)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        if (
            !string.Equals(
                connection.Profile.RootItemId,
                "root",
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.library_root_required",
                "Compliance Operations SharePoint access inventory currently requires the governed SharePoint root item to be the document-library root.");
        }

        var driveId =
            Uri.EscapeDataString(
                connection.Profile.DriveId);

        var uri =
            new Uri(
                $"{connection.GraphRoot.AbsoluteUri.TrimEnd('/')}/v1.0/drives/{driveId}/root/permissions?$select=id,roles,grantedTo,grantedToIdentities,grantedToV2,grantedToIdentitiesV2,inheritedFrom,expirationDateTime,invitation,link",
                UriKind.Absolute);

        ValidateGraphUri(
            uri,
            connection,
            ComplianceSharePointGraphRequestKind
                .LibraryPermissions);

        return uri;
    }

    public static void ValidateGraphUri(
        Uri uri,
        ComplianceSharePointResolvedConnection connection,
        ComplianceSharePointGraphRequestKind requestKind)
    {
        ArgumentNullException.ThrowIfNull(
            uri);

        ArgumentNullException.ThrowIfNull(
            connection);

        var cloud =
            SharePointIntegrationRules
                .ResolveCloud(
                    connection.CloudEnvironment);

        try
        {
            SharePointIntegrationRules
                .ValidateGraphUri(
                    uri,
                    cloud);
        }
        catch (SharePointIntegrationValidationException exception)
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.sharepoint.graph.uri_denied",
                $"SharePoint Graph URI failed the governed cloud boundary: {exception.Code}.");
        }

        string expectedPath;

        switch (requestKind)
        {
            case ComplianceSharePointGraphRequestKind
                .SiteGrantPermissions:
            {
                expectedPath =
                    "/v1.0/sites/" +
                    Uri.EscapeDataString(
                        connection.Profile.SiteId) +
                    "/permissions";

                break;
            }

            case ComplianceSharePointGraphRequestKind
                .LibraryPermissions:
            {
                if (
                    !string.Equals(
                        connection.Profile.RootItemId,
                        "root",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw Failure(
                        StatusCodes.Status422UnprocessableEntity,
                        "compliance.sharepoint.library_root_required",
                        "Compliance Operations SharePoint access inventory currently requires the governed document-library root.");
                }

                expectedPath =
                    "/v1.0/drives/" +
                    Uri.EscapeDataString(
                        connection.Profile.DriveId) +
                    "/root/permissions";

                break;
            }

            default:
                throw Failure(
                    StatusCodes.Status500InternalServerError,
                    "compliance.sharepoint.graph.request_kind_invalid",
                    "SharePoint Graph request kind is invalid.");
        }

        if (
            !string.Equals(
                uri.AbsolutePath,
                expectedPath,
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.sharepoint.graph.uri_denied",
                "SharePoint Graph request or continuation URI escaped the configured site/library permission boundary.");
        }
    }

    public static void ValidateAccessToken(
        string accessToken,
        ComplianceSharePointResolvedConnection connection,
        IReadOnlyCollection<string> requiredPermissions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            accessToken);

        ArgumentNullException.ThrowIfNull(
            connection);

        _ =
            NormalizeRequiredPermissions(
                connection,
                requiredPermissions);

        try
        {
            SharePointAccessTokenGuard
                .Validate(
                    accessToken,
                    connection.DirectoryTenantId);
        }
        catch (SharePointIntegrationRuntimeException exception)
        {
            throw Failure(
                exception.StatusCode,
                "compliance." +
                    exception.Code,
                exception.Message);
        }

        var parts =
            accessToken.Split(
                '.');

        if (parts.Length != 3)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.sharepoint.token.invalid",
                "SharePoint access token is not a valid JWT.");
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    DecodeBase64Url(
                        parts[1]));

            var root =
                document.RootElement;

            if (
                !root.TryGetProperty(
                    "aud",
                    out var audienceElement) ||
                audienceElement.ValueKind !=
                    JsonValueKind.String)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.sharepoint.token.audience_missing",
                    "SharePoint Microsoft Graph token audience is missing.");
            }

            var audience =
                audienceElement.GetString()?
                    .Trim()
                    .TrimEnd('/');

            var graphAudience =
                connection.GraphRoot.AbsoluteUri
                    .TrimEnd('/');

            if (
                !string.Equals(
                    audience,
                    MicrosoftGraphApplicationId,
                    StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(
                    audience,
                    graphAudience,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.sharepoint.token.audience_mismatch",
                    "SharePoint access token audience does not match Microsoft Graph.");
            }

            if (
                !root.TryGetProperty(
                    "exp",
                    out var expirationElement) ||
                expirationElement.ValueKind !=
                    JsonValueKind.Number ||
                !expirationElement.TryGetInt64(
                    out var expirationSeconds) ||
                DateTimeOffset
                    .FromUnixTimeSeconds(
                        expirationSeconds) <=
                    DateTimeOffset.UtcNow)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.sharepoint.token.expired",
                    "SharePoint access token is expired or missing expiration metadata.");
            }
        }
        catch (ComplianceMicrosoftRuntimeException)
        {
            throw;
        }
        catch (
            Exception exception)
            when (
                exception is
                    JsonException ||
                exception is
                    FormatException ||
                exception is
                    ArgumentException)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.sharepoint.token.invalid",
                "SharePoint access token payload is invalid.");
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

    internal static ComplianceMicrosoftRuntimeException
        Failure(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);
}
