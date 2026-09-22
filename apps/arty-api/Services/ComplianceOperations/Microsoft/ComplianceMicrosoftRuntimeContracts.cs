using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class ComplianceMicrosoftRuntimeException
    : Exception
{
    public ComplianceMicrosoftRuntimeException(
        int statusCode,
        string code,
        string message,
        string? remoteCode = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        RemoteCode =
            string.IsNullOrWhiteSpace(
                remoteCode)
                ? null
                : remoteCode.Trim();
    }

    public int StatusCode { get; }

    public string Code { get; }

    /*
     * RemoteCode is intentionally limited to the provider's machine
     * error code. Remote error messages are never carried into Arty
     * runtime exceptions because they can contain tenant-specific data.
     */
    public string? RemoteCode { get; }
}

public sealed record ComplianceMicrosoftCloudProfile(
    string CloudEnvironment,
    Uri GraphRoot,
    Uri AuthorityRoot);

public sealed record ComplianceMicrosoftConnectionMetadata(
    Guid DirectoryTenantId,
    Guid ClientId);

public sealed record ComplianceMicrosoftResolvedConnection(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid TargetOrganizationId,
    int VersionNumber,
    string CloudEnvironment,
    string AuthenticationMode,
    string ConnectionFingerprint,
    Uri GraphRoot,
    Uri AuthorityRoot,
    Guid DirectoryTenantId,
    Guid ClientId,
    string CredentialReference,
    IReadOnlyList<string> ApprovedHosts,
    IReadOnlyList<string> ApprovedScopes)
{
    public string SourceAuthorityKey =>
        DirectoryTenantId.ToString("D");
}

public sealed record ComplianceMicrosoftExecutionContext(
    Guid TargetOrganizationId,
    Guid? RequestedByUserId,
    Guid? ActorOrganizationId,
    string? AccessPath,
    string? Designation,
    Guid? AccessGrantId);

public sealed record ComplianceMicrosoftTokenRequest(
    ComplianceMicrosoftResolvedConnection Connection,
    IReadOnlyCollection<string> RequiredPermissions,
    ComplianceMicrosoftExecutionContext Execution);

public interface IComplianceMicrosoftAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(
        ComplianceMicrosoftTokenRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record ComplianceMicrosoftGraphPage(
    IReadOnlyList<JsonElement> Items,
    Uri? NextLink,
    Uri? DeltaLink);

public sealed record ComplianceMicrosoftObservationEnvelope(
    string ObjectKind,
    string SourceObjectId,
    string IdempotencyKey,
    string NormalizedPayloadJson,
    string TechnicalMetadataJson = "{}",
    string? SourceEventId = null,
    string? SourceVersion = null,
    DateTime? SourceModifiedAtUtc = null,
    DateTime? ObservedAtUtc = null,
    bool IsDeleted = false);

public interface IComplianceMicrosoftObservationSink
{
    Task AcceptAsync(
        ComplianceMicrosoftObservationEnvelope observation,
        CancellationToken cancellationToken = default);
}

public sealed record ComplianceMicrosoftCollectorContext(
    ComplianceMicrosoftResolvedConnection Connection,
    ComplianceMicrosoftExecutionContext Execution,
    string Mode,
    string? CursorKind,
    string? CursorValue,
    Guid SyncRunId,
    IComplianceMicrosoftObservationSink Sink);

public sealed record ComplianceMicrosoftCollectorResult(
    string? CursorKind = null,
    string? CursorValue = null,
    bool SnapshotAuthoritative = true,
    string? CapabilityLimitationCode = null);

public interface IComplianceMicrosoftInventoryCollector
{
    string SourceKey { get; }

    string ScopeKey { get; }

    IReadOnlyCollection<string> RequiredPermissions { get; }

    Task<ComplianceMicrosoftCollectorResult> CollectAsync(
        ComplianceMicrosoftCollectorContext context,
        CancellationToken cancellationToken = default);
}

public interface
    IComplianceMicrosoftSnapshotReconciliationCollector
{
    IReadOnlyCollection<string>
        SnapshotObjectKinds { get; }

    bool ShouldReconcileSnapshot(
        string mode);
}
public sealed record ComplianceMicrosoftSyncCommand(
    Guid TargetOrganizationId,
    string SourceKey,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceMicrosoftSyncResult(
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

public static class ComplianceMicrosoftRuntimeRules
{
    public const string MicrosoftGraphServiceType =
        "microsoft.graph";

    public const string ApplicationOAuthAuthenticationMode =
        "ApplicationOAuth";

    public const string MicrosoftGraphApplicationId =
        "00000003-0000-0000-c000-000000000000";

    private static readonly Regex PermissionPattern =
        new(
            "^[A-Za-z][A-Za-z0-9._-]{0,199}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static ComplianceMicrosoftCloudProfile ResolveCloud(
        string cloudEnvironment)
    {
        if (string.IsNullOrWhiteSpace(
                cloudEnvironment))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.cloud.required",
                "Microsoft cloud environment is required.");
        }

        var requested =
            cloudEnvironment.Trim();

        if (
            string.Equals(
                requested,
                "Commercial",
                StringComparison.OrdinalIgnoreCase))
        {
            return new(
                "Commercial",
                new Uri(
                    "https://graph.microsoft.com"),
                new Uri(
                    "https://login.microsoftonline.com"));
        }

        if (
            string.Equals(
                requested,
                "GCC",
                StringComparison.OrdinalIgnoreCase))
        {
            return new(
                "GCC",
                new Uri(
                    "https://graph.microsoft.com"),
                new Uri(
                    "https://login.microsoftonline.com"));
        }

        if (
            string.Equals(
                requested,
                "GCCHigh",
                StringComparison.OrdinalIgnoreCase))
        {
            return new(
                "GCCHigh",
                new Uri(
                    "https://graph.microsoft.us"),
                new Uri(
                    "https://login.microsoftonline.us"));
        }

        throw Failure(
            StatusCodes.Status422UnprocessableEntity,
            "compliance.microsoft.cloud.unsupported",
            "Compliance Microsoft runtime supports Commercial, GCC, and GCC High Microsoft environments.");
    }

    public static IReadOnlyList<string>
        NormalizeRequiredPermissions(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string>? requiredPermissions)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        if (
            requiredPermissions is null ||
            requiredPermissions.Count == 0)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.permissions.required",
                "Microsoft collection requires at least one explicit application permission.");
        }

        var normalized =
            requiredPermissions
                .Select(
                    value =>
                        value?.Trim() ??
                        string.Empty)
                .ToArray();

        if (
            normalized.Any(
                value =>
                    string.IsNullOrWhiteSpace(value) ||
                    !PermissionPattern.IsMatch(value)))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.microsoft.permissions.invalid",
                "Microsoft collection permissions contain an invalid application-permission value.");
        }

        var distinct =
            normalized
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        var approved =
            connection.ApprovedScopes
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        var denied =
            distinct.FirstOrDefault(
                value =>
                    !approved.Contains(value));

        if (denied is not null)
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.microsoft.permission.not_approved",
                $"Microsoft application permission '{denied}' is not approved by the configured Artimation Connection version.");
        }

        return distinct;
    }

    public static void ValidateGraphUri(
        Uri uri,
        ComplianceMicrosoftResolvedConnection connection)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(connection);

        if (
            !uri.IsAbsoluteUri ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                uri.Host,
                connection.GraphRoot.Host,
                StringComparison.OrdinalIgnoreCase) ||
            (
                !uri.IsDefaultPort &&
                uri.Port != 443
            ) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Fragment) ||
            (
                !uri.AbsolutePath.Equals(
                    "/v1.0",
                    StringComparison.Ordinal) &&
                !uri.AbsolutePath.StartsWith(
                    "/v1.0/",
                    StringComparison.Ordinal)
            ))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.microsoft.graph.uri_denied",
                "Microsoft Graph request or continuation URI escaped the approved cloud endpoint.");
        }
    }

    public static void ValidateAccessToken(
        string accessToken,
        ComplianceMicrosoftResolvedConnection connection,
        IReadOnlyCollection<string> requiredPermissions)
    {
        if (string.IsNullOrWhiteSpace(
                accessToken))
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.token.invalid",
                "Microsoft Graph access token is invalid.");
        }

        var required =
            NormalizeRequiredPermissions(
                connection,
                requiredPermissions);

        var segments =
            accessToken.Split('.');

        if (segments.Length < 2)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.token.invalid",
                "Microsoft Graph access token is not a JWT.");
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    DecodeBase64Url(
                        segments[1]));
        }
        catch (
            Exception exception)
            when (
                exception is FormatException ||
                exception is JsonException)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.token.invalid",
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
                    out var tenantId) ||
                tenantId !=
                    connection.DirectoryTenantId)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.token.tenant_mismatch",
                    "Microsoft Graph access token tenant does not match the configured directory.");
            }

            if (
                !root.TryGetProperty(
                    "aud",
                    out var audienceElement) ||
                audienceElement.ValueKind !=
                    JsonValueKind.String)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.token.audience_invalid",
                    "Microsoft Graph access token audience is missing.");
            }

            var audience =
                audienceElement.GetString() ??
                string.Empty;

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
                    "compliance.microsoft.token.audience_invalid",
                    "Microsoft Graph access token audience is invalid.");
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
                    "compliance.microsoft.token.expired",
                    "Microsoft Graph access token is expired or missing expiration metadata.");
            }

            if (
                !root.TryGetProperty(
                    "roles",
                    out var rolesElement) ||
                rolesElement.ValueKind !=
                    JsonValueKind.Array)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.token.roles_missing",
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

            var missing =
                required.FirstOrDefault(
                    value =>
                        !roles.Contains(value));

            if (missing is not null)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.microsoft.token.permission_missing",
                    $"Microsoft Graph token does not contain required application permission '{missing}'.");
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
