using Microsoft.AspNetCore.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed record ComplianceAzureCloudProfile(
    string CloudEnvironment,
    Uri ApiRoot,
    Uri TokenResourceRoot,
    Uri AuthorityRoot)
{
    public Uri ResourceManagerRoot =>
        ApiRoot;
}

public sealed record ComplianceAzureResolvedConnection(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid TargetOrganizationId,
    int VersionNumber,
    string CloudEnvironment,
    string AuthenticationMode,
    string Fingerprint,
    Uri ApiRoot,
    Uri TokenResourceRoot,
    Uri AuthorityRoot,
    Guid DirectoryTenantId,
    Guid ClientId,
    string CredentialReference,
    IReadOnlyList<string> ApprovedHosts,
    IReadOnlyList<string> ApprovedScopes,
    IReadOnlyList<Guid> SubscriptionIds)
{
    public string SourceAuthorityKey =>
        DirectoryTenantId.ToString("D");

    public Uri ResourceManagerRoot =>
        ApiRoot;
}

public sealed record ComplianceAzureTokenRequest(
    ComplianceAzureResolvedConnection Connection,
    IReadOnlyCollection<string> RequiredActions,
    ComplianceMicrosoftExecutionContext Execution);

public interface IComplianceAzureAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(
        ComplianceAzureTokenRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record ComplianceAzureResourceManagerPage(
    IReadOnlyList<JsonElement> Items,
    Uri? NextLink);

public sealed record ComplianceAzureCollectorContext(
    ComplianceAzureResolvedConnection Connection,
    ComplianceMicrosoftExecutionContext Execution,
    string Mode,
    string? CursorKind,
    string? CursorValue,
    Guid SyncRunId,
    IComplianceMicrosoftObservationSink Sink);

public sealed record ComplianceAzureCollectorResult(
    string? CursorKind = null,
    string? CursorValue = null,
    bool SnapshotAuthoritative = true,
    string? CapabilityLimitationCode = null);

public interface IComplianceAzureInventoryCollector
{
    string SourceKey { get; }

    string ScopeKey { get; }

    IReadOnlyCollection<string> RequiredActions { get; }

    Task<ComplianceAzureCollectorResult> CollectAsync(
        ComplianceAzureCollectorContext context,
        CancellationToken cancellationToken = default);
}

public interface IComplianceAzureSnapshotReconciliationCollector
{
    IReadOnlyCollection<string> SnapshotObjectKinds { get; }

    bool ShouldReconcileSnapshot(
        string mode);
}

public sealed record ComplianceAzureSyncCommand(
    Guid TargetOrganizationId,
    string SourceKey,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceAzureSyncResult(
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
public static class ComplianceAzureRuntimeRules
{
    public const string ServiceType =
        "microsoft.azure.resource-manager";

    public const string ApplicationOAuthAuthenticationMode =
        "ApplicationOAuth";

    public const string ResourceReadAction =
        "Microsoft.Resources/subscriptions/resources/read";

    public const string RoleAssignmentsReadAction =
        "Microsoft.Authorization/roleAssignments/read";

    public const string ResourcesApiVersion =
        "2021-04-01";

    public const string RoleAssignmentsApiVersion =
        "2022-04-01";

    private static readonly Regex ActionPattern =
        new(
            "^[A-Za-z][A-Za-z0-9._*/-]{0,299}$",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static ComplianceAzureCloudProfile ResolveCloud(
        string cloudEnvironment)
    {
        if (
            string.IsNullOrWhiteSpace(
                cloudEnvironment))
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.cloud.required",
                "Azure cloud environment is required.");
        }

        return cloudEnvironment.Trim() switch
        {
            "Commercial" =>
                new(
                    "Commercial",
                    new Uri(
                        "https://management.azure.com"),
                    new Uri(
                        "https://management.azure.com"),
                    new Uri(
                        "https://login.microsoftonline.com")),

            /*
             * GCC is a Microsoft 365 boundary, not by itself an
             * Azure Government subscription boundary. Preserve the
             * existing Arty cloud convention: GCC uses commercial
             * Azure control-plane endpoints unless the connection is
             * explicitly GCCHigh.
             */
            "GCC" =>
                new(
                    "GCC",
                    new Uri(
                        "https://management.azure.com"),
                    new Uri(
                        "https://management.azure.com"),
                    new Uri(
                        "https://login.microsoftonline.com")),

            "GCCHigh" =>
                new(
                    "GCCHigh",
                    new Uri(
                        "https://management.usgovcloudapi.net"),
                    new Uri(
                        "https://management.usgovcloudapi.net"),
                    new Uri(
                        "https://login.microsoftonline.us")),

            _ =>
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.azure.cloud.unsupported",
                    "Configured Azure cloud environment is not supported.")
        };
    }

    public static IReadOnlyList<string>
        NormalizeRequiredActions(
            ComplianceAzureResolvedConnection connection,
            IReadOnlyCollection<string> requiredActions)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        ArgumentNullException.ThrowIfNull(
            requiredActions);

        var normalized =
            requiredActions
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

        if (normalized.Length == 0)
        {
            throw Failure(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.azure.action.required",
                "Azure Resource Manager execution requires at least one governed RBAC action.");
        }

        foreach (var action in normalized)
        {
            if (
                !ActionPattern.IsMatch(
                    action))
            {
                throw Failure(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.azure.action.invalid",
                    "Azure Resource Manager RBAC action is invalid.");
            }

            if (
                !connection.ApprovedScopes.Contains(
                    action,
                    StringComparer.OrdinalIgnoreCase))
            {
                throw Failure(
                    StatusCodes.Status403Forbidden,
                    "compliance.azure.action.denied",
                    $"Artimation Connection does not approve Azure RBAC action '{action}'.");
            }
        }

        return normalized;
    }

    public static void ValidateApiUri(
        Uri uri,
        ComplianceAzureResolvedConnection connection)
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
            (!uri.IsDefaultPort &&
             uri.Port != 443) ||
            !string.IsNullOrEmpty(
                uri.UserInfo) ||
            !string.IsNullOrEmpty(
                uri.Fragment))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.azure.arm.uri_denied",
                "Azure Resource Manager URI is outside the governed connection boundary.");
        }

        var path =
            uri.AbsolutePath;

        if (
            !path.StartsWith(
                "/subscriptions/",
                StringComparison.OrdinalIgnoreCase) &&
            !path.StartsWith(
                "/providers/Microsoft.Management/managementGroups/",
                StringComparison.OrdinalIgnoreCase))
        {
            throw Failure(
                StatusCodes.Status403Forbidden,
                "compliance.azure.arm.uri_denied",
                "Azure Resource Manager URI is outside the governed resource scope.");
        }
    }

    public static void ValidateAccessToken(
        string accessToken,
        ComplianceAzureResolvedConnection connection,
        IReadOnlyCollection<string> requiredActions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            accessToken);

        ArgumentNullException.ThrowIfNull(
            connection);

        _ =
            NormalizeRequiredActions(
                connection,
                requiredActions);

        var parts =
            accessToken.Split(
                '.');

        if (parts.Length != 3)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.azure.token.invalid",
                "Azure Resource Manager access token is not a valid JWT.");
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
                root.ValueKind !=
                    JsonValueKind.Object)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.token.invalid",
                    "Azure Resource Manager access token payload is invalid.");
            }

            if (
                !root.TryGetProperty(
                    "tid",
                    out var tenantElement) ||
                tenantElement.ValueKind !=
                    JsonValueKind.String ||
                !Guid.TryParse(
                    tenantElement.GetString(),
                    out var tokenTenantId) ||
                tokenTenantId !=
                    connection.DirectoryTenantId)
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.token.tenant_mismatch",
                    "Azure Resource Manager access token tenant does not match the configured connection.");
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
                    "compliance.azure.token.audience_missing",
                    "Azure Resource Manager access token audience is missing.");
            }

            var expectedAudience =
                connection.TokenResourceRoot
                    .AbsoluteUri
                    .TrimEnd('/');

            var actualAudience =
                audienceElement
                    .GetString()?
                    .Trim()
                    .TrimEnd('/');

            if (
                !string.Equals(
                    actualAudience,
                    expectedAudience,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.azure.token.audience_mismatch",
                    "Azure Resource Manager access token audience does not match the configured cloud.");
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
                    "compliance.azure.token.expired",
                    "Azure Resource Manager access token is expired or missing expiration metadata.");
            }

            /*
             * Azure ARM access is authorized by Azure RBAC. The RBAC
             * action names approved above are not expected to appear
             * as OAuth application-role claims in the access token.
             */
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
                "compliance.azure.token.invalid",
                "Azure Resource Manager access token payload is invalid.");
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