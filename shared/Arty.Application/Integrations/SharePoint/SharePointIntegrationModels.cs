using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Technologies;

namespace Arty.Application.Integrations.SharePoint;

public sealed class SharePointIntegrationValidationException
    : Exception
{
    public SharePointIntegrationValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed record SharePointCloudProfile(
    string CloudEnvironment,
    Uri GraphRoot,
    Uri AuthorityRoot);

public sealed record SharePointConnectionMetadata(
    Guid DirectoryTenantId,
    Guid ClientId,
    string SiteId,
    string DriveId,
    string RootItemId);

public sealed record SharePointConnectionProfile(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid TargetOrganizationId,
    int VersionNumber,
    string CloudEnvironment,
    string AuthenticationMode,
    Uri GraphRoot,
    Uri AuthorityRoot,
    Guid DirectoryTenantId,
    Guid ClientId,
    string SiteId,
    string DriveId,
    string RootItemId,
    string PermissionModel,
    string ConnectionFingerprint);

public sealed record SharePointItemDescriptor(
    string StableItemId,
    string Name,
    string ItemType,
    long? Size,
    DateTimeOffset? LastModifiedAtUtc,
    string? ETag,
    string? WebUrl,
    string? MimeType);

public sealed record SharePointChildrenResult(
    string ParentStableItemId,
    IReadOnlyList<SharePointItemDescriptor> Items);

public static class SharePointIntegrationRules
{
    public const string ServiceType =
        "microsoft.graph";

    public const string RequiredPermission =
        "Sites.Selected";

    public const int MaximumItemsPerRequest =
        200;

    public const int MaximumGraphPages =
        10;

    private static readonly IReadOnlySet<string>
        DisallowedBroadSharePointPermissions =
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

    public static SharePointCloudProfile ResolveCloud(
        string cloudEnvironment)
    {
        if (string.IsNullOrWhiteSpace(
                cloudEnvironment))
        {
            throw Validation(
                "sharepoint.cloud.required",
                "SharePoint cloud environment is required.");
        }

        var canonical =
            TechnologyCloudEnvironments.All
                .FirstOrDefault(
                    value =>
                        string.Equals(
                            value,
                            cloudEnvironment.Trim(),
                            StringComparison.OrdinalIgnoreCase));

        return canonical switch
        {
            TechnologyCloudEnvironments.Commercial =>
                new SharePointCloudProfile(
                    canonical,
                    new Uri(
                        "https://graph.microsoft.com"),
                    new Uri(
                        "https://login.microsoftonline.com")),

            TechnologyCloudEnvironments.GCC =>
                new SharePointCloudProfile(
                    canonical,
                    new Uri(
                        "https://graph.microsoft.com"),
                    new Uri(
                        "https://login.microsoftonline.com")),

            TechnologyCloudEnvironments.GCCHigh =>
                new SharePointCloudProfile(
                    canonical,
                    new Uri(
                        "https://graph.microsoft.us"),
                    new Uri(
                        "https://login.microsoftonline.us")),

            _ =>
                throw Validation(
                    "sharepoint.cloud.unsupported",
                    "SharePoint integration supports Commercial, GCC, and GCC High Microsoft environments only.")
        };
    }

    public static SharePointConnectionProfile
        ResolveConnectionProfile(
            ArtimationConnectionVersionDescriptor descriptor,
            string metadataJson)
    {
        ArgumentNullException.ThrowIfNull(
            descriptor);

        if (
            descriptor.ConnectionId ==
                Guid.Empty ||
            descriptor.ConnectionVersionId ==
                Guid.Empty ||
            descriptor.TargetOrganizationId ==
                Guid.Empty ||
            descriptor.VersionNumber < 1)
        {
            throw Validation(
                "sharepoint.connection.identity_invalid",
                "SharePoint connection identity is invalid.");
        }

        if (
            !string.Equals(
                descriptor.ServiceType,
                ServiceType,
                StringComparison.Ordinal))
        {
            throw Validation(
                "sharepoint.connection.service_invalid",
                "SharePoint integration requires a microsoft.graph Artimation Connection.");
        }

        if (
            !string.Equals(
                descriptor.AuthenticationMode,
                ArtimationAuthenticationModes
                    .ApplicationOAuth,
                StringComparison.Ordinal))
        {
            throw Validation(
                "sharepoint.connection.auth_mode_invalid",
                "SharePoint integration currently requires ApplicationOAuth.");
        }

        var cloud =
            ResolveCloud(
                descriptor.CloudEnvironment);

        var approvedScopes =
            descriptor.ApprovedScopes
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        if (
            !approvedScopes.Contains(
                RequiredPermission))
        {
            throw Validation(
                "sharepoint.connection.sites_selected_required",
                "SharePoint integration requires the Sites.Selected application permission.");
        }

        var broadPermission =
            approvedScopes.FirstOrDefault(
                value =>
                    DisallowedBroadSharePointPermissions
                        .Contains(value));

        if (broadPermission is not null)
        {
            throw Validation(
                "sharepoint.connection.permission_too_broad",
                $"SharePoint integration rejects broad permission '{broadPermission}'. Use Sites.Selected.");
        }

        var approvedHosts =
            descriptor.ApprovedHosts
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        if (
            !approvedHosts.Contains(
                cloud.GraphRoot.Host))
        {
            throw Validation(
                "sharepoint.connection.graph_host_denied",
                $"The connection must explicitly approve Graph host '{cloud.GraphRoot.Host}'.");
        }

        if (
            !approvedHosts.Contains(
                cloud.AuthorityRoot.Host))
        {
            throw Validation(
                "sharepoint.connection.authority_host_denied",
                $"The connection must explicitly approve identity host '{cloud.AuthorityRoot.Host}'.");
        }

        var metadata =
            ParseMetadata(
                metadataJson);

        return new SharePointConnectionProfile(
            descriptor.ConnectionId,
            descriptor.ConnectionVersionId,
            descriptor.TargetOrganizationId,
            descriptor.VersionNumber,
            cloud.CloudEnvironment,
            descriptor.AuthenticationMode,
            cloud.GraphRoot,
            cloud.AuthorityRoot,
            metadata.DirectoryTenantId,
            metadata.ClientId,
            metadata.SiteId,
            metadata.DriveId,
            metadata.RootItemId,
            RequiredPermission,
            descriptor.Fingerprint);
    }

    public static SharePointConnectionMetadata
        ParseMetadata(
            string metadataJson)
    {
        if (string.IsNullOrWhiteSpace(
                metadataJson))
        {
            throw Validation(
                "sharepoint.connection.metadata_required",
                "SharePoint connection metadata is required.");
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
                throw Validation(
                    "sharepoint.connection.metadata_invalid",
                    "SharePoint connection metadata must be a JSON object.");
            }

            var root =
                document.RootElement;

            var tenantIdText =
                RequireString(
                    root,
                    "directoryTenantId",
                    100);

            var clientIdText =
                RequireString(
                    root,
                    "clientId",
                    100);

            if (
                !Guid.TryParse(
                    tenantIdText,
                    out var directoryTenantId) ||
                directoryTenantId ==
                    Guid.Empty)
            {
                throw Validation(
                    "sharepoint.connection.tenant_invalid",
                    "directoryTenantId must be a non-empty GUID.");
            }

            if (
                !Guid.TryParse(
                    clientIdText,
                    out var clientId) ||
                clientId ==
                    Guid.Empty)
            {
                throw Validation(
                    "sharepoint.connection.client_invalid",
                    "clientId must be a non-empty GUID.");
            }

            var siteId =
                RequireOpaqueId(
                    RequireString(
                        root,
                        "sharePointSiteId",
                        512),
                    "sharePointSiteId");

            var driveId =
                RequireOpaqueId(
                    RequireString(
                        root,
                        "sharePointDriveId",
                        512),
                    "sharePointDriveId");

            var rootItemId =
                OptionalString(
                    root,
                    "sharePointRootItemId",
                    512) ??
                "root";

            rootItemId =
                RequireOpaqueId(
                    rootItemId,
                    "sharePointRootItemId");

            return new SharePointConnectionMetadata(
                directoryTenantId,
                clientId,
                siteId,
                driveId,
                rootItemId);
        }
        catch (
            SharePointIntegrationValidationException)
        {
            throw;
        }
        catch (JsonException)
        {
            throw Validation(
                "sharepoint.connection.metadata_invalid",
                "SharePoint connection metadata contains invalid JSON.");
        }
    }

    public static string ValidateItemId(
        string itemId)
    {
        return RequireOpaqueId(
            itemId,
            "itemId");
    }

    public static void ValidateGraphUri(
        Uri uri,
        SharePointCloudProfile cloud)
    {
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(cloud);

        if (
            !uri.IsAbsoluteUri ||
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                uri.Host,
                cloud.GraphRoot.Host,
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
            throw Validation(
                "sharepoint.graph.uri_denied",
                "Microsoft Graph continuation URI escaped the approved cloud endpoint.");
        }
    }

    private static string RequireString(
        JsonElement root,
        string propertyName,
        int maximumLength)
    {
        var value =
            OptionalString(
                root,
                propertyName,
                maximumLength);

        if (value is null)
        {
            throw Validation(
                "sharepoint.connection.metadata_missing",
                $"SharePoint connection metadata property '{propertyName}' is required.");
        }

        return value;
    }

    private static string? OptionalString(
        JsonElement root,
        string propertyName,
        int maximumLength)
    {
        JsonElement value =
            default;

        var found =
            false;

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

                found =
                    true;

                break;
            }
        }

        if (
            !found ||
            value.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            value.ValueKind !=
                JsonValueKind.String)
        {
            throw Validation(
                "sharepoint.connection.metadata_invalid",
                $"SharePoint connection metadata property '{propertyName}' must be a string.");
        }

        var text =
            value.GetString()?.Trim();

        if (
            string.IsNullOrWhiteSpace(
                text) ||
            text.Length >
                maximumLength ||
            text.Contains('\0'))
        {
            throw Validation(
                "sharepoint.connection.metadata_invalid",
                $"SharePoint connection metadata property '{propertyName}' is invalid.");
        }

        return text;
    }

    private static string RequireOpaqueId(
        string value,
        string field)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            throw Validation(
                "sharepoint.identity.required",
                $"{field} is required.");
        }

        var normalized =
            value.Trim();

        if (
            normalized.Length > 512 ||
            normalized.Any(char.IsControl) ||
            normalized.Contains('/') ||
            normalized.Contains('\\') ||
            normalized.Contains('?') ||
            normalized.Contains('#'))
        {
            throw Validation(
                "sharepoint.identity.invalid",
                $"{field} is not a valid stable Microsoft Graph identifier.");
        }

        return normalized;
    }

    private static SharePointIntegrationValidationException
        Validation(
            string code,
            string message)
    {
        return new SharePointIntegrationValidationException(
            code,
            message);
    }
}