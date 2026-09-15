using Arty.Application.ComplianceOperations;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public sealed class
    ComplianceSharePointPermissionIdentityObservation
{
    public string Kind { get; set; } =
        string.Empty;

    public string? ObjectId { get; set; }
}

public sealed class
    ComplianceSharePointPermissionObservationPayload
{
    public string PermissionId { get; set; } =
        string.Empty;

    public string SiteId { get; set; } =
        string.Empty;

    public string DriveId { get; set; } =
        string.Empty;

    public string RootItemId { get; set; } =
        string.Empty;

    public IReadOnlyList<string> Roles { get; set; } =
        Array.Empty<string>();

    public IReadOnlyList<
        ComplianceSharePointPermissionIdentityObservation>
        Identities { get; set; } =
            Array.Empty<
                ComplianceSharePointPermissionIdentityObservation>();

    public bool IsInherited { get; set; }

    public string? InheritedFromDriveId { get; set; }

    public string? InheritedFromItemId { get; set; }

    public string? LinkType { get; set; }

    public string? LinkScope { get; set; }

    public bool HasInvitation { get; set; }

    public DateTime? ExpirationUtc { get; set; }
}

internal static class ComplianceSharePointCollectorSupport
{
    private const int MaximumPages =
        1000;

    private static readonly JsonSerializerOptions
        JsonOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,

                PropertyNameCaseInsensitive =
                    false
            };

    public static void RequireSnapshotMode(
        string mode)
    {
        if (
            string.Equals(
                mode,
                ComplianceOperationsSyncModes.Full,
                StringComparison.Ordinal) ||
            string.Equals(
                mode,
                ComplianceOperationsSyncModes.Manual,
                StringComparison.Ordinal))
        {
            return;
        }

        throw Failure(
            StatusCodes.Status422UnprocessableEntity,
            "compliance.sharepoint.snapshot_mode_required",
            "SharePoint permission inventory requires a Full or Manual snapshot synchronization.");
    }

    public static async Task<IReadOnlyList<JsonElement>>
        ReadAllPagesAsync(
            ComplianceSharePointGraphClient client,
            ComplianceSharePointResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            Uri startUri,
            ComplianceSharePointGraphRequestKind requestKind,
            CancellationToken cancellationToken)
    {
        var values =
            new List<JsonElement>();

        var visited =
            new HashSet<string>(
                StringComparer.Ordinal);

        Uri? current =
            startUri;

        for (
            var page = 1;
            current is not null &&
            page <= MaximumPages;
            page++)
        {
            if (
                !visited.Add(
                    current.AbsoluteUri))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.sharepoint.pagination.cycle",
                    "Microsoft Graph returned a repeated SharePoint continuation URI.");
            }

            var result =
                await client.GetPageAsync(
                    connection,
                    requiredPermissions,
                    execution,
                    current,
                    requestKind,
                    cancellationToken);

            values.AddRange(
                result.Items);

            current =
                result.NextLink;
        }

        if (current is not null)
        {
            throw Failure(
                StatusCodes.Status503ServiceUnavailable,
                "compliance.sharepoint.pagination.limit_exceeded",
                "SharePoint permission enumeration exceeded the permitted page limit.");
        }

        return values;
    }

    public static void EnsureAuthoritativeSiteGrant(
        IReadOnlyList<JsonElement> permissions,
        Guid clientId)
    {
        foreach (var permission in permissions)
        {
            var roles =
                Roles(
                    permission);

            if (
                !roles.Contains(
                    "fullcontrol",
                    StringComparer.OrdinalIgnoreCase) &&
                !roles.Contains(
                    "owner",
                    StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (
                var applicationId
                in ApplicationIds(
                    permission))
            {
                if (
                    applicationId ==
                        clientId)
                {
                    return;
                }
            }
        }

        throw Failure(
            StatusCodes.Status403Forbidden,
            "compliance.sharepoint.site_grant_insufficient",
            "The configured Sites.Selected application does not have a site-specific fullcontrol or owner grant required for authoritative SharePoint ACL inventory.");
    }

    public static IReadOnlyList<string> Roles(
        JsonElement permission)
    {
        if (
            !permission.TryGetProperty(
                "roles",
                out var element) ||
            element.ValueKind ==
                JsonValueKind.Null)
        {
            return Array.Empty<string>();
        }

        if (
            element.ValueKind !=
                JsonValueKind.Array)
        {
            throw InvalidResponse(
                "roles");
        }

        var roles =
            new List<string>();

        foreach (var item in element.EnumerateArray())
        {
            if (
                item.ValueKind !=
                    JsonValueKind.String)
            {
                throw InvalidResponse(
                    "roles");
            }

            var value =
                item.GetString()?
                    .Trim();

            if (
                string.IsNullOrWhiteSpace(
                    value) ||
                value.Length > 100)
            {
                throw InvalidResponse(
                    "roles");
            }

            roles.Add(
                value);
        }

        return roles
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .OrderBy(
                value =>
                    value,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<
        ComplianceSharePointPermissionIdentityObservation>
        Identities(
            JsonElement permission)
    {
        var identities =
            new List<
                ComplianceSharePointPermissionIdentityObservation>();

        AddIdentitySetProperty(
            permission,
            "grantedToV2",
            identities);

        AddIdentitySetArrayProperty(
            permission,
            "grantedToIdentitiesV2",
            identities);

        /*
         * Maintain read compatibility while Microsoft completes the
         * transition from legacy grantedTo/grantedToIdentities.
         */
        if (identities.Count == 0)
        {
            AddIdentitySetProperty(
                permission,
                "grantedTo",
                identities);

            AddIdentitySetArrayProperty(
                permission,
                "grantedToIdentities",
                identities);
        }

        return identities
            .GroupBy(
                value =>
                    value.Kind +
                    "\u001f" +
                    (value.ObjectId ??
                     string.Empty),
                StringComparer.OrdinalIgnoreCase)
            .Select(
                group =>
                    group.First())
            .OrderBy(
                value =>
                    value.Kind,
                StringComparer.Ordinal)
            .ThenBy(
                value =>
                    value.ObjectId,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<Guid> ApplicationIds(
        JsonElement permission)
    {
        return Identities(
                permission)
            .Where(
                value =>
                    string.Equals(
                        value.Kind,
                        "Application",
                        StringComparison.Ordinal))
            .Select(
                value =>
                {
                    if (
                        Guid.TryParse(
                            value.ObjectId,
                            out var parsed))
                    {
                        return parsed;
                    }

                    return Guid.Empty;
                })
            .Where(
                value =>
                    value !=
                    Guid.Empty)
            .Distinct()
            .ToArray();
    }

    public static IReadOnlyList<
        (string Kind, Guid PrincipalId, string Origin)>
        EntraPrincipals(
            JsonElement permission)
    {
        var results =
            new List<
                (string Kind, Guid PrincipalId, string Origin)>();

        AddEntraPrincipals(
            permission,
            "grantedToV2",
            isArray:
                false,
            results);

        AddEntraPrincipals(
            permission,
            "grantedToIdentitiesV2",
            isArray:
                true,
            results);

        if (results.Count == 0)
        {
            AddEntraPrincipals(
                permission,
                "grantedTo",
                isArray:
                    false,
                results);

            AddEntraPrincipals(
                permission,
                "grantedToIdentities",
                isArray:
                    true,
                results);
        }

        return results
            .GroupBy(
                value =>
                    value.Kind +
                    "\u001f" +
                    value.PrincipalId
                        .ToString("D"),
                StringComparer.Ordinal)
            .Select(
                group =>
                    group.First())
            .OrderBy(
                value =>
                    value.Kind,
                StringComparer.Ordinal)
            .ThenBy(
                value =>
                    value.PrincipalId)
            .ToArray();
    }

    public static string RequiredPermissionId(
        JsonElement permission)
    {
        if (
            !permission.TryGetProperty(
                "id",
                out var element) ||
            element.ValueKind !=
                JsonValueKind.String)
        {
            throw InvalidResponse(
                "id");
        }

        var value =
            element.GetString()?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(
                value) ||
            value.Length > 1000)
        {
            throw InvalidResponse(
                "id");
        }

        return value;
    }

    public static DateTime? OptionalUtc(
        JsonElement element,
        string propertyName)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            property.ValueKind !=
                JsonValueKind.String ||
            !DateTimeOffset.TryParse(
                property.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            throw InvalidResponse(
                propertyName);
        }

        return parsed.UtcDateTime;
    }

    public static string? OptionalNestedString(
        JsonElement element,
        string objectName,
        string propertyName,
        int maximumLength = 1000)
    {
        if (
            !element.TryGetProperty(
                objectName,
                out var nested) ||
            nested.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            nested.ValueKind !=
                JsonValueKind.Object ||
            !nested.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            property.ValueKind !=
                JsonValueKind.String)
        {
            throw InvalidResponse(
                $"{objectName}.{propertyName}");
        }

        var value =
            property.GetString()?
                .Trim();

        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        if (value.Length > maximumLength)
        {
            throw InvalidResponse(
                $"{objectName}.{propertyName}");
        }

        return value;
    }

    public static string StableRelationshipId(
        ComplianceSharePointResolvedConnection connection,
        string permissionId,
        string principalKind,
        Guid principalId)
    {
        var identity =
            string.Join(
                "\n",
                connection.Profile.SiteId,
                connection.Profile.DriveId,
                connection.Profile.RootItemId,
                permissionId,
                principalKind,
                principalId.ToString("D"));

        var hash =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
                .ToLowerInvariant();

        return
            "sharepoint-access:" +
            hash;
    }

    public static ComplianceMicrosoftObservationEnvelope
        Observation(
            string objectKind,
            string sourceObjectId,
            object payload,
            object metadata,
            string idempotencyPrefix)
    {
        var payloadJson =
            JsonSerializer.Serialize(
                payload,
                JsonOptions);

        var metadataJson =
            JsonSerializer.Serialize(
                metadata,
                JsonOptions);

        var identity =
            string.Join(
                "\n",
                objectKind,
                sourceObjectId,
                payloadJson,
                metadataJson);

        var hash =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
                .ToLowerInvariant();

        return new(
            objectKind,
            sourceObjectId,
            $"{idempotencyPrefix}:{hash}",
            payloadJson,
            metadataJson,
            SourceEventId:
                null,
            SourceVersion:
                null,
            SourceModifiedAtUtc:
                null,
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                false);
    }

    public static ComplianceMicrosoftRuntimeException
        Failure(
            int statusCode,
            string code,
            string message) =>
        new(
            statusCode,
            code,
            message);

    private static void AddIdentitySetProperty(
        JsonElement permission,
        string propertyName,
        ICollection<
            ComplianceSharePointPermissionIdentityObservation>
            output)
    {
        if (
            !permission.TryGetProperty(
                propertyName,
                out var identitySet) ||
            identitySet.ValueKind ==
                JsonValueKind.Null)
        {
            return;
        }

        if (
            identitySet.ValueKind !=
                JsonValueKind.Object)
        {
            throw InvalidResponse(
                propertyName);
        }

        AddIdentitySet(
            identitySet,
            output);
    }

    private static void AddIdentitySetArrayProperty(
        JsonElement permission,
        string propertyName,
        ICollection<
            ComplianceSharePointPermissionIdentityObservation>
            output)
    {
        if (
            !permission.TryGetProperty(
                propertyName,
                out var array) ||
            array.ValueKind ==
                JsonValueKind.Null)
        {
            return;
        }

        if (
            array.ValueKind !=
                JsonValueKind.Array)
        {
            throw InvalidResponse(
                propertyName);
        }

        foreach (var identitySet in array.EnumerateArray())
        {
            if (
                identitySet.ValueKind !=
                    JsonValueKind.Object)
            {
                throw InvalidResponse(
                    propertyName);
            }

            AddIdentitySet(
                identitySet,
                output);
        }
    }

    private static void AddIdentitySet(
        JsonElement identitySet,
        ICollection<
            ComplianceSharePointPermissionIdentityObservation>
            output)
    {
        AddIdentity(
            identitySet,
            "user",
            "User",
            output);

        AddIdentity(
            identitySet,
            "group",
            "Group",
            output);

        AddIdentity(
            identitySet,
            "sharePointGroup",
            "SharePointGroup",
            output);

        AddIdentity(
            identitySet,
            "siteGroup",
            "SiteGroup",
            output);

        AddIdentity(
            identitySet,
            "siteUser",
            "SiteUser",
            output);

        AddIdentity(
            identitySet,
            "application",
            "Application",
            output);

        AddIdentity(
            identitySet,
            "device",
            "Device",
            output);
    }

    private static void AddIdentity(
        JsonElement identitySet,
        string propertyName,
        string kind,
        ICollection<
            ComplianceSharePointPermissionIdentityObservation>
            output)
    {
        if (
            !identitySet.TryGetProperty(
                propertyName,
                out var identity) ||
            identity.ValueKind ==
                JsonValueKind.Null)
        {
            return;
        }

        if (
            identity.ValueKind !=
                JsonValueKind.Object)
        {
            throw InvalidResponse(
                propertyName);
        }

        string? id = null;

        if (
            identity.TryGetProperty(
                "id",
                out var idElement) &&
            idElement.ValueKind ==
                JsonValueKind.String)
        {
            id =
                idElement.GetString()?
                    .Trim();

            if (
                id?.Length >
                    1000)
            {
                throw InvalidResponse(
                    $"{propertyName}.id");
            }
        }

        output.Add(
            new()
            {
                Kind =
                    kind,

                ObjectId =
                    string.IsNullOrWhiteSpace(
                        id)
                        ? null
                        : id
            });
    }

    private static void AddEntraPrincipals(
        JsonElement permission,
        string propertyName,
        bool isArray,
        ICollection<
            (string Kind, Guid PrincipalId, string Origin)>
            output)
    {
        if (
            !permission.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null)
        {
            return;
        }

        if (isArray)
        {
            if (
                property.ValueKind !=
                    JsonValueKind.Array)
            {
                throw InvalidResponse(
                    propertyName);
            }

            foreach (var identitySet in property.EnumerateArray())
            {
                AddEntraPrincipalSet(
                    identitySet,
                    propertyName,
                    output);
            }

            return;
        }

        AddEntraPrincipalSet(
            property,
            propertyName,
            output);
    }

    private static void AddEntraPrincipalSet(
        JsonElement identitySet,
        string origin,
        ICollection<
            (string Kind, Guid PrincipalId, string Origin)>
            output)
    {
        if (
            identitySet.ValueKind !=
                JsonValueKind.Object)
        {
            throw InvalidResponse(
                origin);
        }

        AddEntraPrincipal(
            identitySet,
            "user",
            ComplianceOperationsPrincipalKinds.User,
            origin,
            output);

        AddEntraPrincipal(
            identitySet,
            "group",
            ComplianceOperationsPrincipalKinds.Group,
            origin,
            output);
    }

    private static void AddEntraPrincipal(
        JsonElement identitySet,
        string propertyName,
        string kind,
        string origin,
        ICollection<
            (string Kind, Guid PrincipalId, string Origin)>
            output)
    {
        if (
            !identitySet.TryGetProperty(
                propertyName,
                out var identity) ||
            identity.ValueKind ==
                JsonValueKind.Null)
        {
            return;
        }

        if (
            identity.ValueKind !=
                JsonValueKind.Object ||
            !identity.TryGetProperty(
                "id",
                out var idElement) ||
            idElement.ValueKind !=
                JsonValueKind.String ||
            !Guid.TryParse(
                idElement.GetString(),
                out var principalId) ||
            principalId ==
                Guid.Empty)
        {
            /*
             * SharePoint-native identities remain preserved in the raw
             * SharePointPermission observation. Only valid Entra GUID
             * principals are promoted to canonical SharePointAccess.
             */
            return;
        }

        output.Add(
            (
                kind,
                principalId,
                origin
            ));
    }

    private static ComplianceMicrosoftRuntimeException
        InvalidResponse(
            string propertyName) =>
        Failure(
            StatusCodes.Status502BadGateway,
            "compliance.sharepoint.graph.response_invalid",
            $"SharePoint permission property '{propertyName}' is invalid.");
}

public sealed class ComplianceSharePointAccessCollector
    : IComplianceSharePointInventoryCollector,
      IComplianceSharePointSnapshotReconciliationCollector
{
    private static readonly IReadOnlyCollection<string>
        Required =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceSharePointRuntimeRules
                        .RequiredPermission
                });

    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .SharePointPermission,

                    ComplianceOperationsSourceObjectKinds
                        .SharePointAccess
                });

    private readonly ComplianceSharePointGraphClient
        _client;

    public ComplianceSharePointAccessCollector(
        ComplianceSharePointGraphClient client)
    {
        _client =
            client ??
            throw new ArgumentNullException(
                nameof(client));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.SharePoint;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes.SharePointAccess;

    public IReadOnlyCollection<string>
        RequiredPermissions =>
        Required;

    public IReadOnlyCollection<string>
        SnapshotObjectKinds =>
        SnapshotKinds;

    public bool ShouldReconcileSnapshot(
        string mode) =>
        string.Equals(
            mode,
            ComplianceOperationsSyncModes.Full,
            StringComparison.Ordinal) ||
        string.Equals(
            mode,
            ComplianceOperationsSyncModes.Manual,
            StringComparison.Ordinal);

    public async Task<ComplianceSharePointCollectorResult>
        CollectAsync(
            ComplianceSharePointCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            context);

        ComplianceSharePointCollectorSupport
            .RequireSnapshotMode(
                context.Mode);

        _ =
            ComplianceSharePointRuntimeRules
                .BuildLibraryPermissionsUri(
                    context.Connection);

        var sitePermissions =
            await ComplianceSharePointCollectorSupport
                .ReadAllPagesAsync(
                    _client,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    ComplianceSharePointRuntimeRules
                        .BuildSiteGrantPermissionsUri(
                            context.Connection),
                    ComplianceSharePointGraphRequestKind
                        .SiteGrantPermissions,
                    cancellationToken);

        ComplianceSharePointCollectorSupport
            .EnsureAuthoritativeSiteGrant(
                sitePermissions,
                context.Connection.ClientId);

        var permissions =
            await ComplianceSharePointCollectorSupport
                .ReadAllPagesAsync(
                    _client,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    ComplianceSharePointRuntimeRules
                        .BuildLibraryPermissionsUri(
                            context.Connection),
                    ComplianceSharePointGraphRequestKind
                        .LibraryPermissions,
                    cancellationToken);

        foreach (var permission in permissions)
        {
            await AcceptPermissionAsync(
                context,
                permission,
                cancellationToken);
        }

        return new();
    }

    private static async Task AcceptPermissionAsync(
        ComplianceSharePointCollectorContext context,
        JsonElement permission,
        CancellationToken cancellationToken)
    {
        var permissionId =
            ComplianceSharePointCollectorSupport
                .RequiredPermissionId(
                    permission);

        var roles =
            ComplianceSharePointCollectorSupport
                .Roles(
                    permission);

        var identities =
            ComplianceSharePointCollectorSupport
                .Identities(
                    permission);

        var expiration =
            ComplianceSharePointCollectorSupport
                .OptionalUtc(
                    permission,
                    "expirationDateTime");

        var inheritedDrive =
            ComplianceSharePointCollectorSupport
                .OptionalNestedString(
                    permission,
                    "inheritedFrom",
                    "driveId");

        var inheritedItem =
            ComplianceSharePointCollectorSupport
                .OptionalNestedString(
                    permission,
                    "inheritedFrom",
                    "id");

        var raw =
            new ComplianceSharePointPermissionObservationPayload
            {
                PermissionId =
                    permissionId,

                SiteId =
                    context.Connection
                        .Profile.SiteId,

                DriveId =
                    context.Connection
                        .Profile.DriveId,

                RootItemId =
                    context.Connection
                        .Profile.RootItemId,

                Roles =
                    roles,

                Identities =
                    identities,

                IsInherited =
                    inheritedDrive is not null ||
                    inheritedItem is not null,

                InheritedFromDriveId =
                    inheritedDrive,

                InheritedFromItemId =
                    inheritedItem,

                LinkType =
                    ComplianceSharePointCollectorSupport
                        .OptionalNestedString(
                            permission,
                            "link",
                            "type"),

                LinkScope =
                    ComplianceSharePointCollectorSupport
                        .OptionalNestedString(
                            permission,
                            "link",
                            "scope"),

                HasInvitation =
                    permission.TryGetProperty(
                        "invitation",
                        out var invitation) &&
                    invitation.ValueKind ==
                        JsonValueKind.Object,

                ExpirationUtc =
                    expiration
            };

        var rawSourceId =
            "sharepoint-permission:" +
            StableHash(
                context.Connection
                    .Profile.SiteId,
                context.Connection
                    .Profile.DriveId,
                context.Connection
                    .Profile.RootItemId,
                permissionId);

        await context.Sink.AcceptAsync(
            ComplianceSharePointCollectorSupport
                .Observation(
                    ComplianceOperationsSourceObjectKinds
                        .SharePointPermission,
                    rawSourceId,
                    raw,
                    new
                    {
                        source =
                            "driveItem.permissions",

                        siteId =
                            context.Connection
                                .Profile.SiteId,

                        driveId =
                            context.Connection
                                .Profile.DriveId,

                        rootItemId =
                            context.Connection
                                .Profile.RootItemId
                    },
                    "sharepoint-permission"),
            cancellationToken);

        var principals =
            ComplianceSharePointCollectorSupport
                .EntraPrincipals(
                    permission);

        foreach (var principal in principals)
        {
            var relationshipId =
                ComplianceSharePointCollectorSupport
                    .StableRelationshipId(
                        context.Connection,
                        permissionId,
                        principal.Kind,
                        principal.PrincipalId);

            var permissionSummary =
                JsonSerializer.Serialize(
                    new
                    {
                        permissionId,
                        roles,
                        inherited =
                            raw.IsInherited,
                        expirationUtc =
                            expiration,
                        identityOrigin =
                            principal.Origin
                    });

            var payload =
                new ComplianceSharePointAccessObservationPayload
                {
                    PrincipalKind =
                        principal.Kind,

                    PrincipalSourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    PrincipalSourceObjectId =
                        principal.PrincipalId
                            .ToString("D"),

                    SourceRelationshipId =
                        relationshipId,

                    ResourceKind =
                        ComplianceOperationsSharePointResourceKinds
                            .Library,

                    SourceResourceId =
                        context.Connection
                            .Profile.DriveId,

                    ResourceDisplayName =
                        null,

                    PermissionSummaryJson =
                        permissionSummary
                };

            await context.Sink.AcceptAsync(
                ComplianceSharePointCollectorSupport
                    .Observation(
                        ComplianceOperationsSourceObjectKinds
                            .SharePointAccess,
                        relationshipId,
                        payload,
                        new
                        {
                            permissionId,

                            siteId =
                                context.Connection
                                    .Profile.SiteId,

                            driveId =
                                context.Connection
                                    .Profile.DriveId,

                            rootItemId =
                                context.Connection
                                    .Profile.RootItemId
                        },
                        "sharepoint-access"),
                cancellationToken);
        }
    }

    private static string StableHash(
        params string[] values)
    {
        var identity =
            string.Join(
                "\n",
                values);

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
            .ToLowerInvariant();
    }
}

public sealed record
    ComplianceSharePointInventorySyncCommand(
        Guid TargetOrganizationId,
        string Mode,
        string IdempotencyKey,
        Guid? RequestedByUserId = null,
        Guid? ActorOrganizationId = null,
        string? AccessPath = null,
        string? Designation = null,
        Guid? AccessGrantId = null);

public sealed record
    ComplianceSharePointInventorySyncResult(
        ComplianceSharePointSyncResult Access,
        string RequestedMode,
        string EffectiveMode);

public sealed class
    ComplianceSharePointInventorySyncCoordinatorTenantService
{
    private readonly
        ComplianceSharePointInventoryOrchestratorTenantService
        _orchestrator;

    private readonly ComplianceSharePointAccessCollector
        _collector;

    public ComplianceSharePointInventorySyncCoordinatorTenantService(
        ComplianceSharePointInventoryOrchestratorTenantService orchestrator,
        ComplianceSharePointAccessCollector collector)
    {
        _orchestrator =
            orchestrator ??
            throw new ArgumentNullException(
                nameof(orchestrator));

        _collector =
            collector ??
            throw new ArgumentNullException(
                nameof(collector));
    }

    public async Task<ComplianceSharePointInventorySyncResult>
        ExecuteAsync(
            TenantDbContext db,
            ComplianceSharePointInventorySyncCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        if (
            command.TargetOrganizationId ==
                Guid.Empty)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.sync.target_required",
                "Target Organization is required.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.IdempotencyKey) ||
            command.IdempotencyKey.Trim().Length >
                180)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.sharepoint.sync.idempotency_invalid",
                "SharePoint synchronization idempotency key is invalid.");
        }

        var effectiveMode =
            EffectiveSnapshotMode(
                command.Mode);

        var result =
            await _orchestrator.ExecuteAsync(
                db,
                new ComplianceSharePointSyncCommand(
                    command.TargetOrganizationId,
                    ComplianceOperationsSourceKeys
                        .SharePoint,
                    effectiveMode,
                    $"{command.IdempotencyKey.Trim()}:access",
                    command.RequestedByUserId,
                    command.ActorOrganizationId,
                    command.AccessPath,
                    command.Designation,
                    command.AccessGrantId),
                _collector,
                cancellationToken);

        return new(
            result,
            command.Mode,
            effectiveMode);
    }

    private static string EffectiveSnapshotMode(
        string mode) =>
        mode switch
        {
            ComplianceOperationsSyncModes.Full =>
                ComplianceOperationsSyncModes.Full,

            ComplianceOperationsSyncModes.Manual =>
                ComplianceOperationsSyncModes.Manual,

            /*
             * DriveItem permission enumeration is a snapshot API,
             * not a durable delta contract.
             */
            ComplianceOperationsSyncModes.Delta =>
                ComplianceOperationsSyncModes.Full,

            _ =>
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.sharepoint.sync.mode_invalid",
                    "SharePoint synchronization supports Full, Manual, or Delta intent.")
        };
}