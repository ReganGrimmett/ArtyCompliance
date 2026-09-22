using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record ComplianceDefenderCloudProfile(
    string CloudEnvironment,
    Uri ApiRoot,
    Uri TokenResourceRoot,
    Uri AuthorityRoot);

public sealed record ComplianceDefenderResolvedConnection(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid TargetOrganizationId,
    int VersionNumber,
    string CloudEnvironment,
    string AuthenticationMode,
    string ConnectionFingerprint,
    Uri ApiRoot,
    Uri TokenResourceRoot,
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

public sealed record ComplianceDefenderTokenRequest(
    ComplianceDefenderResolvedConnection Connection,
    IReadOnlyCollection<string> RequiredPermissions,
    ComplianceMicrosoftExecutionContext Execution);

public interface IComplianceDefenderAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(
        ComplianceDefenderTokenRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record ComplianceDefenderApiPage(
    IReadOnlyList<JsonElement> Items,
    Uri? NextLink);

public sealed record ComplianceDefenderCollectorContext(
    ComplianceDefenderResolvedConnection Connection,
    ComplianceMicrosoftExecutionContext Execution,
    string Mode,
    string? CursorKind,
    string? CursorValue,
    Guid SyncRunId,
    IComplianceMicrosoftObservationSink Sink);

public sealed record ComplianceDefenderCollectorResult(
    string? CursorKind = null,
    string? CursorValue = null,
    bool SnapshotAuthoritative = true,
    string? CapabilityLimitationCode = null);

public interface IComplianceDefenderInventoryCollector
{
    string SourceKey { get; }

    string ScopeKey { get; }

    IReadOnlyCollection<string> RequiredPermissions { get; }

    Task<ComplianceDefenderCollectorResult> CollectAsync(
        ComplianceDefenderCollectorContext context,
        CancellationToken cancellationToken = default);
}

public interface IComplianceDefenderSnapshotReconciliationCollector
{
    IReadOnlyCollection<string> SnapshotObjectKinds { get; }

    bool ShouldReconcileSnapshot(
        string mode);
}

public sealed record ComplianceDefenderSyncCommand(
    Guid TargetOrganizationId,
    string SourceKey,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceDefenderSyncResult(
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
public static class ComplianceDefenderRuntimeRules
{
    public const string ServiceType =
        "microsoft.defender.endpoint";

    public const string ApplicationPermissionMachineRead =
        "Machine.Read.All";

    public const int MaximumMachinePageSize =
        10000;

    public const int MaximumRequestsPerMinute =
        100;

    public const int MaximumRequestsPerHour =
        1500;

    private static readonly Regex PermissionPattern =
        new(
            "^[A-Za-z][A-Za-z0-9._-]{0,199}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static ComplianceDefenderCloudProfile
        ResolveCloud(
            string cloudEnvironment)
    {
        if (
            string.IsNullOrWhiteSpace(
                cloudEnvironment))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.cloud.required",
                "Microsoft Defender cloud environment is required.");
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
                    "https://api.security.microsoft.com"),
                new Uri(
                    "https://api.securitycenter.microsoft.com"),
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
                    "https://api-gcc.securitycenter.microsoft.us"),
                new Uri(
                    "https://api-gcc.securitycenter.microsoft.us"),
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
                    "https://api-gov.securitycenter.microsoft.us"),
                new Uri(
                    "https://api-gov.securitycenter.microsoft.us"),
                new Uri(
                    "https://login.microsoftonline.us"));
        }

        throw Failure(
            StatusCodes.Status422UnprocessableEntity,
            "compliance.defender.cloud.unsupported",
            "Microsoft Defender runtime supports Commercial, GCC, and GCC High environments.");
    }

    public static IReadOnlyList<string>
        NormalizeRequiredPermissions(
            ComplianceDefenderResolvedConnection connection,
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
                "compliance.defender.permissions.required",
                "Microsoft Defender collection requires at least one explicit application permission.");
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
                    string.IsNullOrWhiteSpace(
                        value) ||
                    !PermissionPattern.IsMatch(
                        value)))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.defender.permissions.invalid",
                "Microsoft Defender collection permissions contain an invalid application-permission value.");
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
                    !approved.Contains(
                        value));

        if (denied is not null)
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.defender.permission.not_approved",
                $"Microsoft Defender application permission '{denied}' is not approved by the configured Artimation Connection version.");
        }

        return distinct;
    }

    public static void ValidateApiUri(
        Uri uri,
        ComplianceDefenderResolvedConnection connection)
    {
        ArgumentNullException.ThrowIfNull(
            uri);

        ArgumentNullException.ThrowIfNull(
            connection);

        if (
            !uri.IsAbsoluteUri ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                uri.Host,
                connection.ApiRoot.Host,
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
                    "/api",
                    StringComparison.Ordinal) &&
                !uri.AbsolutePath.StartsWith(
                    "/api/",
                    StringComparison.Ordinal)
            ))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.defender.api.uri_denied",
                "Microsoft Defender request or continuation URI escaped the approved Defender API endpoint.");
        }
    }

    public static void ValidateAccessToken(
        string accessToken,
        ComplianceDefenderResolvedConnection connection,
        IReadOnlyCollection<string> requiredPermissions)
    {
        if (
            string.IsNullOrWhiteSpace(
                accessToken))
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.defender.token.invalid",
                "Microsoft Defender access token is invalid.");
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
                "compliance.defender.token.invalid",
                "Microsoft Defender access token is not a JWT.");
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
                "compliance.defender.token.invalid",
                "Microsoft Defender access token payload is invalid.");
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
                    "compliance.defender.token.tenant_mismatch",
                    "Microsoft Defender access token tenant does not match the configured directory.");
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
                    "compliance.defender.token.audience_invalid",
                    "Microsoft Defender access token audience is missing.");
            }

            var audience =
                (
                    audienceElement.GetString() ??
                    string.Empty
                )
                .Trim()
                .TrimEnd('/');

            var expectedAudience =
                connection.TokenResourceRoot
                    .AbsoluteUri
                    .TrimEnd('/');

            if (
                !string.Equals(
                    audience,
                    expectedAudience,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.defender.token.audience_invalid",
                    "Microsoft Defender access token audience is invalid.");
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
                    "compliance.defender.token.expired",
                    "Microsoft Defender access token is expired or missing expiration metadata.");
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
                    "compliance.defender.token.roles_missing",
                    "Microsoft Defender application roles are missing.");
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
                        !roles.Contains(
                            value));

            if (missing is not null)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.defender.token.permission_missing",
                    $"Microsoft Defender token does not contain required application permission '{missing}'.");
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