using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

internal static class ComplianceEntraCollectorSupport
{
    public const string DeltaCursorKind =
        "MicrosoftGraphDeltaLink";

    private const int MaximumGraphPages =
        10000;

    private static readonly JsonSerializerOptions
        PayloadJsonOptions =
            new(JsonSerializerDefaults.Web)
            {
                DefaultIgnoreCondition =
                    JsonIgnoreCondition.WhenWritingNull
            };

    private static readonly IReadOnlySet<string>
        ServiceEmployeeTypes =
            new HashSet<string>(
                new[]
                {
                    "service",
                    "serviceaccount",
                    "service-account",
                    "nonhuman",
                    "non-human",
                    "system"
                },
                StringComparer.OrdinalIgnoreCase);
    public static Uri ResolveDeltaStartUri(
        ComplianceMicrosoftCollectorContext context,
        string initialRelativeUri)
    {
        if (
            string.Equals(
                context.Mode,
                ComplianceOperationsSyncModes.Delta,
                StringComparison.Ordinal) ||
            string.Equals(
                context.Mode,
                ComplianceOperationsSyncModes.Event,
                StringComparison.Ordinal))
        {
            if (
                string.IsNullOrWhiteSpace(
                    context.CursorKind) ||
                string.IsNullOrWhiteSpace(
                    context.CursorValue))
            {
                return GraphUri(
                    context.Connection,
                    initialRelativeUri);
            }

            if (
                !string.Equals(
                    context.CursorKind,
                    DeltaCursorKind,
                    StringComparison.Ordinal))
            {
                throw Failure(
                    "compliance.entra.cursor.kind_invalid",
                    "The persisted Entra delta cursor kind is invalid.");
            }

            if (
                !Uri.TryCreate(
                    context.CursorValue,
                    UriKind.Absolute,
                    out var cursorUri))
            {
                throw Failure(
                    "compliance.entra.cursor.value_invalid",
                    "The persisted Entra delta cursor value is invalid.");
            }

            ComplianceMicrosoftRuntimeRules
                .ValidateGraphUri(
                    cursorUri,
                    context.Connection);

            return cursorUri;
        }

        if (
            string.Equals(
                context.Mode,
                ComplianceOperationsSyncModes.Full,
                StringComparison.Ordinal) ||
            string.Equals(
                context.Mode,
                ComplianceOperationsSyncModes.Manual,
                StringComparison.Ordinal))
        {
            return GraphUri(
                context.Connection,
                initialRelativeUri);
        }

        throw Failure(
            "compliance.entra.sync.mode_invalid",
            "Entra inventory collectors support Full, Delta, Event, and Manual synchronization modes.");
    }

    public static Uri GraphUri(
        ComplianceMicrosoftResolvedConnection connection,
        string relativeUri)
    {
        if (
            string.IsNullOrWhiteSpace(
                relativeUri) ||
            !relativeUri.StartsWith(
                "/v1.0/",
                StringComparison.Ordinal))
        {
            throw Failure(
                "compliance.entra.graph.relative_uri_invalid",
                "Entra Graph relative URI is invalid.");
        }

        var uri =
            new Uri(
                connection.GraphRoot.AbsoluteUri
                    .TrimEnd('/') +
                relativeUri,
                UriKind.Absolute);

        ComplianceMicrosoftRuntimeRules
            .ValidateGraphUri(
                uri,
                connection);

        return uri;
    }

    public static async Task<Uri>
        WalkDeltaAsync(
            ComplianceMicrosoftGraphClient graph,
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> permissions,
            ComplianceMicrosoftExecutionContext execution,
            Uri startUri,
            Func<JsonElement, CancellationToken, Task> handler,
            CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            graph);

        ArgumentNullException.ThrowIfNull(
            handler);

        var current =
            startUri;

        Uri? finalDelta =
            null;

        for (
            var pageNumber = 1;
            pageNumber <= MaximumGraphPages;
            pageNumber++)
        {
            var page =
                await graph.GetPageAsync(
                    connection,
                    permissions,
                    execution,
                    current,
                    cancellationToken);

            foreach (
                var item
                in page.Items)
            {
                await handler(
                    item,
                    cancellationToken);
            }

            if (page.NextLink is not null)
            {
                current =
                    page.NextLink;

                continue;
            }

            finalDelta =
                page.DeltaLink;

            break;
        }

        if (finalDelta is null)
        {
            throw Failure(
                "compliance.entra.delta.missing",
                "Microsoft Graph did not return a terminal Entra delta cursor.");
        }

        return finalDelta;
    }

    public static async Task
        WalkCollectionAsync(
            ComplianceMicrosoftGraphClient graph,
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> permissions,
            ComplianceMicrosoftExecutionContext execution,
            Uri startUri,
            Func<JsonElement, CancellationToken, Task> handler,
            CancellationToken cancellationToken)
    {
        var current =
            startUri;

        for (
            var pageNumber = 1;
            pageNumber <= MaximumGraphPages;
            pageNumber++)
        {
            var page =
                await graph.GetPageAsync(
                    connection,
                    permissions,
                    execution,
                    current,
                    cancellationToken);

            foreach (
                var item
                in page.Items)
            {
                await handler(
                    item,
                    cancellationToken);
            }

            if (page.NextLink is null)
            {
                return;
            }

            current =
                page.NextLink;
        }

        throw Failure(
            "compliance.entra.pagination.limit_exceeded",
            "Microsoft Graph exceeded the permitted Entra pagination limit.");
    }

    public static ComplianceMicrosoftObservationEnvelope
        Observation(
            string objectKind,
            string sourceObjectId,
            object? payload,
            string graphResource,
            bool isDeleted,
            string? sourceVersion = null)
    {
        if (string.IsNullOrWhiteSpace(
                sourceObjectId))
        {
            throw Failure(
                "compliance.entra.object.id_required",
                "Microsoft Graph object identifier is required.");
        }

        var normalizedPayload =
            isDeleted
                ? "{}"
                : JsonSerializer.Serialize(
                    payload ??
                    throw Failure(
                        "compliance.entra.payload.required",
                        "Microsoft Graph canonical payload is required."),
                    payload.GetType(),
                    PayloadJsonOptions);

        var metadata =
            JsonSerializer.Serialize(
                new
                {
                    graphResource,
                    graphChange =
                        isDeleted
                            ? "Removed"
                            : "Observed"
                },
                PayloadJsonOptions);

        var identity =
            string.Join(
                "\n",
                objectKind,
                sourceObjectId,
                normalizedPayload,
                isDeleted
                    ? "deleted"
                    : "current",
                sourceVersion ??
                    string.Empty);

        var hash =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
                .ToLowerInvariant();

        return new(
            objectKind,
            sourceObjectId,
            $"entra:{hash}",
            normalizedPayload,
            metadata,
            SourceEventId:
                null,
            SourceVersion:
                sourceVersion,
            SourceModifiedAtUtc:
                null,
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                isDeleted);
    }

    public static string RequiredId(
        JsonElement item)
    {
        var value =
            OptionalString(
                item,
                "id");

        return
            value ??
            throw Failure(
                "compliance.entra.object.id_required",
                "Microsoft Graph response omitted an object identifier.");
    }

    public static string? OptionalString(
        JsonElement item,
        string propertyName)
    {
        if (
            !item.TryGetProperty(
                propertyName,
                out var value) ||
            value.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            value.ValueKind !=
                JsonValueKind.String)
        {
            return null;
        }

        var text =
            value.GetString()?
                .Trim();

        return string.IsNullOrWhiteSpace(
                text)
            ? null
            : text;
    }

    public static bool? OptionalBoolean(
        JsonElement item,
        string propertyName)
    {
        if (
            !item.TryGetProperty(
                propertyName,
                out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True =>
                true,

            JsonValueKind.False =>
                false,

            _ =>
                null
        };
    }

    public static DateTime? OptionalUtc(
        JsonElement item,
        string propertyName)
    {
        var text =
            OptionalString(
                item,
                propertyName);

        if (
            text is null ||
            !DateTimeOffset.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            return null;
        }

        return parsed.UtcDateTime;
    }

    public static IReadOnlyList<string>
        StringArray(
            JsonElement item,
            string propertyName)
    {
        if (
            !item.TryGetProperty(
                propertyName,
                out var value) ||
            value.ValueKind !=
                JsonValueKind.Array)
        {
            return Array.Empty<string>();
        }

        return value
            .EnumerateArray()
            .Where(
                element =>
                    element.ValueKind ==
                        JsonValueKind.String)
            .Select(
                element =>
                    element.GetString()?
                        .Trim() ??
                    string.Empty)
            .Where(
                value =>
                    !string.IsNullOrWhiteSpace(
                        value))
            .Distinct(
                StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static bool IsRemoved(
        JsonElement item) =>
        item.TryGetProperty(
            "@removed",
            out var removed) &&
        removed.ValueKind !=
            JsonValueKind.Null;

    public static string? ODataType(
        JsonElement item) =>
        OptionalString(
            item,
            "@odata.type");

    public static string? ETag(
        JsonElement item) =>
        OptionalString(
            item,
            "@odata.etag");

    public static IReadOnlyList<string>
        UserServiceAccountSignals(
            JsonElement user,
            string displayName,
            string? userPrincipalName,
            DateTime? lastSignInAtUtc,
            DateTime? lastNonInteractiveSignInAtUtc)
    {
        /*
         * displayName / UPN are retained in this collector contract
         * because canonical Service Account detection evaluates them
         * later against the target Organization's configured patterns.
         */
        _ = displayName;
        _ = userPrincipalName;

        var signals =
            new HashSet<string>(
                StringComparer.Ordinal);

        if (
            lastNonInteractiveSignInAtUtc.HasValue &&
            !lastSignInAtUtc.HasValue)
        {
            signals.Add(
                "sign-in-pattern");
        }

        var employeeType =
            OptionalString(
                user,
                "employeeType");

        if (
            employeeType is not null &&
            ServiceEmployeeTypes.Contains(
                employeeType.Replace(
                    " ",
                    string.Empty,
                    StringComparison.Ordinal)))
        {
            signals.Add(
                "source-type");
        }

        return signals
            .OrderBy(
                value =>
                    value,
                StringComparer.Ordinal)
            .ToArray();
    }
    public static string RelationshipId(
        params string[] segments) =>
        string.Join(
            ":",
            segments.Select(
                value =>
                    value.Trim()
                        .ToLowerInvariant()));

    public static ComplianceMicrosoftRuntimeException
        Failure(
            string code,
            string message) =>
            new(
                StatusCodes.Status502BadGateway,
                code,
                message);
}

public sealed class ComplianceEntraUsersCollector
    : IComplianceMicrosoftInventoryCollector
{
    private const string InitialUri =
        "/v1.0/users/delta?$select=id,displayName,userPrincipalName,mail,userType,accountEnabled,department,employeeType,createdDateTime,assignedLicenses";

    private const string SignInActivityUri =
        "/v1.0/users?$select=id,signInActivity&$top=500";

    private const string SubscribedSkusUri =
        "/v1.0/subscribedSkus?$select=id,skuId,skuPartNumber";

    private const string LicenseMetadataPermission =
        "LicenseAssignment.Read.All";

    private const string LicenseMetadataLimitationCode =
        "compliance.entra.licenses.metadata_permission_not_configured";

    private static readonly IReadOnlyCollection<string>
        LicenseMetadataPermissions =
            Array.AsReadOnly(
                new[]
                {
                    LicenseMetadataPermission
                });

    /*
     * The cursor kind is versioned because Microsoft Graph delta tokens
     * retain the original query shape. Pre-Step240M user cursors were
     * created from a query that selected signInActivity, which Graph
     * rejects for users/delta. Reset those legacy cursors rather than
     * attempting to rewrite an opaque provider token.
     */
    private const string UsersDeltaCursorKind =
        "MicrosoftGraphUsersDeltaLinkV2";

    private static readonly IReadOnlyCollection<string>
        Permissions =
            Array.AsReadOnly(
                new[]
                {
                    "User.Read.All",
                    "AuditLog.Read.All"
                });

    private readonly ComplianceMicrosoftGraphClient
        _graph;

    public ComplianceEntraUsersCollector(
        ComplianceMicrosoftGraphClient graph)
    {
        _graph =
            graph ??
            throw new ArgumentNullException(
                nameof(graph));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Entra;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes.Users;

    public IReadOnlyCollection<string>
        RequiredPermissions =>
        Permissions;

    public async Task<ComplianceMicrosoftCollectorResult>
        CollectAsync(
            ComplianceMicrosoftCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        IReadOnlyDictionary<string, SignInActivitySnapshot>?
            signInActivity =
                null;

        IReadOnlyDictionary<string, LicenseMetadataSnapshot>?
            licenseMetadata =
                null;

        var licenseMetadataApproved =
            CanCollectLicenseMetadata(
                context.Connection);

        var capabilityLimitationCode =
            licenseMetadataApproved
                ? null
                : LicenseMetadataLimitationCode;

        /*
         * Full/Manual reconciliation enriches every user with the
         * supported /users signInActivity projection. Delta/Event stays
         * lean and relies on canonical preservation until the next
         * reconciliation, avoiding a full-directory scan for every
         * near-real-time delta pass.
         */
        if (
            context.Mode is
                ComplianceOperationsSyncModes.Full or
                ComplianceOperationsSyncModes.Manual)
        {
            signInActivity =
                await LoadSignInActivityAsync(
                    context,
                    cancellationToken);

            if (licenseMetadataApproved)
            {
                licenseMetadata =
                    await LoadLicenseMetadataAsync(
                        context,
                        cancellationToken);
            }
        }

        var start =
            ResolveUsersDeltaStartUri(
                context);

        var delta =
            await ComplianceEntraCollectorSupport
                .WalkDeltaAsync(
                    _graph,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    start,
                    async (
                        user,
                        token) =>
                    {
                        var id =
                            ComplianceEntraCollectorSupport
                                .RequiredId(
                                    user);

                        if (
                            ComplianceEntraCollectorSupport
                                .IsRemoved(
                                    user))
                        {
                            await context.Sink.AcceptAsync(
                                ComplianceEntraCollectorSupport
                                    .Observation(
                                        ComplianceOperationsSourceObjectKinds
                                            .User,
                                        id,
                                        payload:
                                            null,
                                        graphResource:
                                            "users",
                                        isDeleted:
                                            true,
                                        sourceVersion:
                                            ComplianceEntraCollectorSupport
                                                .ETag(
                                                    user)),
                                token);

                            return;
                        }

                        var upn =
                            ComplianceEntraCollectorSupport
                                .OptionalString(
                                    user,
                                    "userPrincipalName");

                        var displayName =
                            ComplianceEntraCollectorSupport
                                .OptionalString(
                                    user,
                                    "displayName") ??
                            upn ??
                            id;

                        var activityObserved =
                            false;

                        DateTime? lastSignIn =
                            null;

                        DateTime? lastNonInteractive =
                            null;

                        if (
                            user.TryGetProperty(
                                "signInActivity",
                                out var embeddedActivity) &&
                            embeddedActivity.ValueKind ==
                                JsonValueKind.Object)
                        {
                            activityObserved =
                                true;

                            lastSignIn =
                                ComplianceEntraCollectorSupport
                                    .OptionalUtc(
                                        embeddedActivity,
                                        "lastSignInDateTime");

                            lastNonInteractive =
                                ComplianceEntraCollectorSupport
                                    .OptionalUtc(
                                        embeddedActivity,
                                        "lastNonInteractiveSignInDateTime");
                        }
                        else if (
                            signInActivity is not null &&
                            signInActivity.TryGetValue(
                                id,
                                out var activity))
                        {
                            activityObserved =
                                true;

                            lastSignIn =
                                activity.LastSignInAtUtc;

                            lastNonInteractive =
                                activity.LastNonInteractiveSignInAtUtc;
                        }

                        var licenses =
                            new List<
                                ComplianceUserLicenseObservationPayload>();

                        if (
                            user.TryGetProperty(
                                "assignedLicenses",
                                out var assignedLicenses) &&
                            assignedLicenses.ValueKind ==
                                JsonValueKind.Array)
                        {
                            foreach (
                                var license
                                in assignedLicenses
                                    .EnumerateArray())
                            {
                                var skuId =
                                    ComplianceEntraCollectorSupport
                                        .OptionalString(
                                            license,
                                            "skuId");

                                if (skuId is null)
                                {
                                    continue;
                                }

                                LicenseMetadataSnapshot?
                                    metadata =
                                        null;

                                if (licenseMetadata is not null)
                                {
                                    _ =
                                        licenseMetadata.TryGetValue(
                                            skuId,
                                            out metadata);
                                }

                                licenses.Add(
                                    new()
                                    {
                                        SourceLicenseId =
                                            skuId,

                                        SkuId =
                                            skuId,

                                        SkuPartNumber =
                                            metadata?.SkuPartNumber,

                                        DisplayName =
                                            metadata?.SkuPartNumber,

                                        State =
                                            "Assigned"
                                    });
                            }
                        }

                        var accountEnabled =
                            ComplianceEntraCollectorSupport
                                .OptionalBoolean(
                                    user,
                                    "accountEnabled");

                        var payload =
                            new ComplianceUserObservationPayload
                            {
                                DisplayName =
                                    displayName,

                                UserPrincipalName =
                                    upn,

                                Email =
                                    ComplianceEntraCollectorSupport
                                        .OptionalString(
                                            user,
                                            "mail"),

                                UserType =
                                    ComplianceEntraCollectorSupport
                                        .OptionalString(
                                            user,
                                            "userType") ??
                                    "Unknown",

                                Status =
                                    accountEnabled.HasValue
                                        ? accountEnabled.Value
                                            ? "Enabled"
                                            : "Disabled"
                                        : "Unknown",

                                Department =
                                    ComplianceEntraCollectorSupport
                                        .OptionalString(
                                            user,
                                            "department"),

                                LastSignInAtUtc =
                                    lastSignIn,

                                LastNonInteractiveSignInAtUtc =
                                    lastNonInteractive,

                                SignInActivityObserved =
                                    activityObserved,

                                SourceCreatedAtUtc =
                                    ComplianceEntraCollectorSupport
                                        .OptionalUtc(
                                            user,
                                            "createdDateTime"),

                                ServiceAccountSignalsObserved =
                                    activityObserved,

                                ServiceAccountSignals =
                                    activityObserved
                                        ? ComplianceEntraCollectorSupport
                                            .UserServiceAccountSignals(
                                                user,
                                                displayName,
                                                upn,
                                                lastSignIn,
                                                lastNonInteractive)
                                            .ToList()
                                        : [],

                                Licenses =
                                    licenses
                            };

                        await context.Sink.AcceptAsync(
                            ComplianceEntraCollectorSupport
                                .Observation(
                                    ComplianceOperationsSourceObjectKinds
                                        .User,
                                    id,
                                    payload,
                                    graphResource:
                                        "users",
                                    isDeleted:
                                        false,
                                    sourceVersion:
                                        ComplianceEntraCollectorSupport
                                            .ETag(
                                                user)),
                            token);
                    },
                    cancellationToken);

        return new(
            UsersDeltaCursorKind,
            delta.AbsoluteUri,
            CapabilityLimitationCode:
                capabilityLimitationCode);
    }

    private async Task<IReadOnlyDictionary<
        string,
        LicenseMetadataSnapshot>>
        LoadLicenseMetadataAsync(
            ComplianceMicrosoftCollectorContext context,
            CancellationToken cancellationToken)
    {
        var result =
            new Dictionary<string, LicenseMetadataSnapshot>(
                StringComparer.OrdinalIgnoreCase);

        await ComplianceEntraCollectorSupport
            .WalkCollectionAsync(
                _graph,
                context.Connection,
                LicenseMetadataPermissions,
                context.Execution,
                ComplianceEntraCollectorSupport
                    .GraphUri(
                        context.Connection,
                        SubscribedSkusUri),
                (
                    item,
                    _) =>
                {
                    var skuId =
                        ComplianceEntraCollectorSupport
                            .OptionalString(
                                item,
                                "skuId");

                    var skuPartNumber =
                        ComplianceEntraCollectorSupport
                            .OptionalString(
                                item,
                                "skuPartNumber");

                    if (
                        skuId is not null &&
                        skuPartNumber is not null)
                    {
                        result[skuId] =
                            new(
                                skuPartNumber);
                    }

                    return Task.CompletedTask;
                },
                cancellationToken);

        return result;
    }

    private static bool CanCollectLicenseMetadata(
        ComplianceMicrosoftResolvedConnection connection) =>
        connection.ApprovedScopes.Contains(
            LicenseMetadataPermission,
            StringComparer.OrdinalIgnoreCase);

    private async Task<IReadOnlyDictionary<
        string,
        SignInActivitySnapshot>>
        LoadSignInActivityAsync(
            ComplianceMicrosoftCollectorContext context,
            CancellationToken cancellationToken)
    {
        var activity =
            new Dictionary<string, SignInActivitySnapshot>(
                StringComparer.OrdinalIgnoreCase);

        await ComplianceEntraCollectorSupport
            .WalkCollectionAsync(
                _graph,
                context.Connection,
                RequiredPermissions,
                context.Execution,
                ComplianceEntraCollectorSupport
                    .GraphUri(
                        context.Connection,
                        SignInActivityUri),
                (
                    user,
                    _) =>
                {
                    var id =
                        ComplianceEntraCollectorSupport
                            .RequiredId(
                                user);

                    DateTime? lastSignIn =
                        null;

                    DateTime? lastNonInteractive =
                        null;

                    if (
                        user.TryGetProperty(
                            "signInActivity",
                            out var value) &&
                        value.ValueKind ==
                            JsonValueKind.Object)
                    {
                        lastSignIn =
                            ComplianceEntraCollectorSupport
                                .OptionalUtc(
                                    value,
                                    "lastSignInDateTime");

                        lastNonInteractive =
                            ComplianceEntraCollectorSupport
                                .OptionalUtc(
                                    value,
                                    "lastNonInteractiveSignInDateTime");
                    }

                    activity[id] =
                        new(
                            lastSignIn,
                            lastNonInteractive);

                    return Task.CompletedTask;
                },
                cancellationToken);

        return activity;
    }

    private static Uri ResolveUsersDeltaStartUri(
        ComplianceMicrosoftCollectorContext context)
    {
        if (
            context.Mode is
                ComplianceOperationsSyncModes.Full or
                ComplianceOperationsSyncModes.Manual)
        {
            return ComplianceEntraCollectorSupport
                .GraphUri(
                    context.Connection,
                    InitialUri);
        }

        if (
            context.Mode is not
                ComplianceOperationsSyncModes.Delta and not
                ComplianceOperationsSyncModes.Event)
        {
            throw ComplianceEntraCollectorSupport
                .Failure(
                    "compliance.entra.sync.mode_invalid",
                    "Entra user inventory supports Full, Delta, Event, and Manual synchronization modes.");
        }

        if (
            string.IsNullOrWhiteSpace(
                context.CursorKind) ||
            string.IsNullOrWhiteSpace(
                context.CursorValue))
        {
            return ComplianceEntraCollectorSupport
                .GraphUri(
                    context.Connection,
                    InitialUri);
        }

        /*
         * The old generic cursor identifies the unsupported pre-repair
         * query shape. Start a fresh delta round; never mutate or append
         * query parameters to an opaque Microsoft delta token.
         */
        if (
            string.Equals(
                context.CursorKind,
                ComplianceEntraCollectorSupport
                    .DeltaCursorKind,
                StringComparison.Ordinal))
        {
            return ComplianceEntraCollectorSupport
                .GraphUri(
                    context.Connection,
                    InitialUri);
        }

        if (
            !string.Equals(
                context.CursorKind,
                UsersDeltaCursorKind,
                StringComparison.Ordinal))
        {
            throw ComplianceEntraCollectorSupport
                .Failure(
                    "compliance.entra.cursor.kind_invalid",
                    "The persisted Entra users delta cursor kind is invalid.");
        }

        if (
            !Uri.TryCreate(
                context.CursorValue,
                UriKind.Absolute,
                out var cursorUri))
        {
            throw ComplianceEntraCollectorSupport
                .Failure(
                    "compliance.entra.cursor.value_invalid",
                    "The persisted Entra users delta cursor value is invalid.");
        }

        ComplianceMicrosoftRuntimeRules
            .ValidateGraphUri(
                cursorUri,
                context.Connection);

        return cursorUri;
    }

    private sealed record LicenseMetadataSnapshot(
        string SkuPartNumber);

    private sealed record SignInActivitySnapshot(
        DateTime? LastSignInAtUtc,
        DateTime? LastNonInteractiveSignInAtUtc);
}

public sealed class ComplianceEntraGroupsCollector
    : IComplianceMicrosoftInventoryCollector
{
    private const string InitialUri =
        "/v1.0/groups/delta?$select=id,displayName,groupTypes,mail,mailEnabled,securityEnabled,isAssignableToRole,membershipRule,membershipRuleProcessingState,members,owners";

    private static readonly IReadOnlyCollection<string>
        Permissions =
            Array.AsReadOnly(
                new[]
                {
                    "Group.Read.All",
                    "GroupMember.Read.All"
                });

    private readonly ComplianceMicrosoftGraphClient
        _graph;

    public ComplianceEntraGroupsCollector(
        ComplianceMicrosoftGraphClient graph)
    {
        _graph =
            graph ??
            throw new ArgumentNullException(
                nameof(graph));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Entra;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes.Groups;

    public IReadOnlyCollection<string>
        RequiredPermissions =>
        Permissions;

    public async Task<ComplianceMicrosoftCollectorResult>
        CollectAsync(
            ComplianceMicrosoftCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        var deferredRelationships =
            new List<
                ComplianceMicrosoftObservationEnvelope>();

        var start =
            ComplianceEntraCollectorSupport
                .ResolveDeltaStartUri(
                    context,
                    InitialUri);

        var delta =
            await ComplianceEntraCollectorSupport
                .WalkDeltaAsync(
                    _graph,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    start,
                    async (
                        group,
                        token) =>
                    {
                        var groupId =
                            ComplianceEntraCollectorSupport
                                .RequiredId(
                                    group);

                        if (
                            ComplianceEntraCollectorSupport
                                .IsRemoved(
                                    group))
                        {
                            await context.Sink.AcceptAsync(
                                ComplianceEntraCollectorSupport
                                    .Observation(
                                        ComplianceOperationsSourceObjectKinds
                                            .Group,
                                        groupId,
                                        payload:
                                            null,
                                        graphResource:
                                            "groups",
                                        isDeleted:
                                            true,
                                        sourceVersion:
                                            ComplianceEntraCollectorSupport
                                                .ETag(
                                                    group)),
                                token);

                            return;
                        }

                        var groupTypes =
                            ComplianceEntraCollectorSupport
                                .StringArray(
                                    group,
                                    "groupTypes");

                        var securityEnabled =
                            ComplianceEntraCollectorSupport
                                .OptionalBoolean(
                                    group,
                                    "securityEnabled") ??
                            false;

                        var mailEnabled =
                            ComplianceEntraCollectorSupport
                                .OptionalBoolean(
                                    group,
                                    "mailEnabled") ??
                            false;

                        var groupType =
                            groupTypes.Contains(
                                "Unified",
                                StringComparer.OrdinalIgnoreCase)
                                ? "Microsoft365"
                                : securityEnabled &&
                                  mailEnabled
                                    ? "MailSecurity"
                                    : securityEnabled
                                        ? "Security"
                                        : mailEnabled
                                            ? "Distribution"
                                            : "Other";

                        var membershipType =
                            groupTypes.Contains(
                                "DynamicMembership",
                                StringComparer.OrdinalIgnoreCase)
                                ? "Dynamic"
                                : "Assigned";

                        var payload =
                            new ComplianceGroupObservationPayload
                            {
                                DisplayName =
                                    ComplianceEntraCollectorSupport
                                        .OptionalString(
                                            group,
                                            "displayName") ??
                                    groupId,

                                GroupType =
                                    groupType,

                                MembershipType =
                                    membershipType,

                                Email =
                                    ComplianceEntraCollectorSupport
                                        .OptionalString(
                                            group,
                                            "mail"),

                                IsRoleAssignable =
                                    ComplianceEntraCollectorSupport
                                        .OptionalBoolean(
                                            group,
                                            "isAssignableToRole") ??
                                    false,

                                IsSecurityEnabled =
                                    securityEnabled
                            };

                        await context.Sink.AcceptAsync(
                            ComplianceEntraCollectorSupport
                                .Observation(
                                    ComplianceOperationsSourceObjectKinds
                                        .Group,
                                    groupId,
                                    payload,
                                    graphResource:
                                        "groups",
                                    isDeleted:
                                        false,
                                    sourceVersion:
                                        ComplianceEntraCollectorSupport
                                            .ETag(
                                                group)),
                            token);

                        CaptureMembershipChanges(
                            group,
                            groupId,
                            deferredRelationships);

                        CaptureOwnerChanges(
                            group,
                            groupId,
                            deferredRelationships);
                    },
                    cancellationToken);

        /*
         * Relationships are intentionally projected after every group
         * object in the delta round. Nested groups can therefore resolve
         * regardless of object ordering within Microsoft Graph pages.
         */
        foreach (
            var relationship
            in deferredRelationships)
        {
            await context.Sink.AcceptAsync(
                relationship,
                cancellationToken);
        }

        return new(
            ComplianceEntraCollectorSupport
                .DeltaCursorKind,
            delta.AbsoluteUri);
    }

    private static void CaptureMembershipChanges(
        JsonElement group,
        string groupId,
        ICollection<ComplianceMicrosoftObservationEnvelope>
            destination)
    {
        if (
            !group.TryGetProperty(
                "members@delta",
                out var members) ||
            members.ValueKind !=
                JsonValueKind.Array)
        {
            return;
        }

        foreach (
            var member
            in members.EnumerateArray())
        {
            var memberId =
                ComplianceEntraCollectorSupport
                    .RequiredId(
                        member);

            var type =
                ComplianceEntraCollectorSupport
                    .ODataType(
                        member);

            var memberKind =
                string.Equals(
                    type,
                    "#microsoft.graph.user",
                    StringComparison.OrdinalIgnoreCase)
                    ? ComplianceOperationsPrincipalKinds
                        .User
                    : string.Equals(
                        type,
                        "#microsoft.graph.group",
                        StringComparison.OrdinalIgnoreCase)
                        ? ComplianceOperationsPrincipalKinds
                            .Group
                        : null;

            if (memberKind is null)
            {
                continue;
            }

            var relationshipId =
                ComplianceEntraCollectorSupport
                    .RelationshipId(
                        "group",
                        groupId,
                        "member",
                        memberKind,
                        memberId);

            var removed =
                ComplianceEntraCollectorSupport
                    .IsRemoved(
                        member);

            object? payload =
                removed
                    ? null
                    : new ComplianceGroupMembershipObservationPayload
                    {
                        GroupSourceKey =
                            ComplianceOperationsSourceKeys
                                .Entra,

                        GroupSourceObjectId =
                            groupId,

                        MemberKind =
                            memberKind,

                        MemberSourceKey =
                            ComplianceOperationsSourceKeys
                                .Entra,

                        MemberSourceObjectId =
                            memberId,

                        MembershipType =
                            "Direct",

                        SourceRelationshipId =
                            relationshipId
                    };

            destination.Add(
                ComplianceEntraCollectorSupport
                    .Observation(
                        ComplianceOperationsSourceObjectKinds
                            .GroupMembership,
                        relationshipId,
                        payload,
                        graphResource:
                            "groups.members",
                        isDeleted:
                            removed));
        }
    }

    private static void CaptureOwnerChanges(
        JsonElement group,
        string groupId,
        ICollection<ComplianceMicrosoftObservationEnvelope>
            destination)
    {
        if (
            !group.TryGetProperty(
                "owners@delta",
                out var owners) ||
            owners.ValueKind !=
                JsonValueKind.Array)
        {
            return;
        }

        foreach (
            var owner
            in owners.EnumerateArray())
        {
            var type =
                ComplianceEntraCollectorSupport
                    .ODataType(
                        owner);

            /*
             * The current canonical GroupOwner model is user-based.
             * Service-principal ownership remains source-only until a
             * canonical application/service-principal inventory exists.
             */
            if (
                !string.Equals(
                    type,
                    "#microsoft.graph.user",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var ownerId =
                ComplianceEntraCollectorSupport
                    .RequiredId(
                        owner);

            var relationshipId =
                ComplianceEntraCollectorSupport
                    .RelationshipId(
                        "group",
                        groupId,
                        "owner",
                        "user",
                        ownerId);

            var removed =
                ComplianceEntraCollectorSupport
                    .IsRemoved(
                        owner);

            object? payload =
                removed
                    ? null
                    : new ComplianceGroupOwnerObservationPayload
                    {
                        GroupSourceKey =
                            ComplianceOperationsSourceKeys
                                .Entra,

                        GroupSourceObjectId =
                            groupId,

                        UserSourceKey =
                            ComplianceOperationsSourceKeys
                                .Entra,

                        UserSourceObjectId =
                            ownerId,

                        SourceRelationshipId =
                            relationshipId
                    };

            destination.Add(
                ComplianceEntraCollectorSupport
                    .Observation(
                        ComplianceOperationsSourceObjectKinds
                            .GroupOwner,
                        relationshipId,
                        payload,
                        graphResource:
                            "groups.owners",
                        isDeleted:
                            removed));
        }
    }
}

public sealed class ComplianceEntraPrivilegedAccessCollector
    : IComplianceMicrosoftInventoryCollector,
      IComplianceMicrosoftSnapshotReconciliationCollector
{
    private const string ActiveUri =
        "/v1.0/roleManagement/directory/roleAssignmentScheduleInstances?$select=id,principalId,roleDefinitionId,directoryScopeId,appScopeId,startDateTime,endDateTime,assignmentType,memberType,roleAssignmentOriginId,roleAssignmentScheduleId&$expand=principal($select=id),roleDefinition($select=id,displayName,templateId)";

    private const string EligibleUri =
        "/v1.0/roleManagement/directory/roleEligibilityScheduleInstances?$select=id,principalId,roleDefinitionId,directoryScopeId,appScopeId,startDateTime,endDateTime,memberType,roleEligibilityScheduleId&$expand=principal($select=id),roleDefinition($select=id,displayName,templateId)";

    private const string BaseAssignmentsUri =
        "/v1.0/roleManagement/directory/roleAssignments?$expand=principal";

    private const string BaseRoleDefinitionsUri =
        "/v1.0/roleManagement/directory/roleDefinitions?$select=id,displayName,templateId";

    private const string PimLicenseRequiredRemoteCode =
        "AadPremiumLicenseRequired";

    private const string PimLicenseLimitationCode =
        "compliance.entra.pim.license_required";

    private const string PimPermissionLimitationCode =
        "compliance.entra.pim.permissions_not_configured";

    private const string GlobalAdministratorTemplateId =
        "62e90394-69f5-4237-9190-012177145e10";

    private const string PrivilegedRoleAdministratorTemplateId =
        "e8611ab8-c189-46e8-94e1-60213ab1f814";

    /*
     * Base directory-role assignments are available independently of
     * PIM licensing. These permissions are the minimum authoritative
     * contract for privileged-access inventory.
     */
    private static readonly IReadOnlyCollection<string>
        Permissions =
            Array.AsReadOnly(
                new[]
                {
                    "RoleManagement.Read.Directory",
                    "GroupMember.Read.All"
                });

    /*
     * PIM schedule data is optional enrichment. It is requested only
     * when the configured Connection explicitly approves both schedule
     * read permissions.
     */
    private static readonly IReadOnlyCollection<string>
        PimPermissions =
            Array.AsReadOnly(
                new[]
                {
                    "RoleAssignmentSchedule.Read.Directory",
                    "RoleEligibilitySchedule.Read.Directory",
                    "RoleManagement.Read.Directory",
                    "GroupMember.Read.All"
                });

    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment
                });

    private readonly ComplianceMicrosoftGraphClient
        _graph;

    public ComplianceEntraPrivilegedAccessCollector(
        ComplianceMicrosoftGraphClient graph)
    {
        _graph =
            graph ??
            throw new ArgumentNullException(
                nameof(graph));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Entra;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes
            .PrivilegedAccess;

    public IReadOnlyCollection<string>
        RequiredPermissions =>
        Permissions;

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

    public async Task<ComplianceMicrosoftCollectorResult>
        CollectAsync(
            ComplianceMicrosoftCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        if (!ShouldReconcileSnapshot(
                context.Mode))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.entra.privileged.snapshot_mode_required",
                "Entra privileged-access inventory requires Full or Manual snapshot synchronization.");
        }

        /*
         * STEP240OBR33CR3GR1_ACTIVE_SOURCE_UNION
         *
         * unifiedRoleAssignment is the canonical Microsoft Graph source
         * for currently active Entra directory-role assignments.
         *
         * Always collect that active assignment set, regardless of whether
         * the target Connection can also access PIM schedule APIs.
         *
         * PIM active schedule instances then enrich the same stable
         * assignment identity while eligibility schedule instances add
         * eligible assignments that have no active roleAssignment row.
         *
         * Keeping base observations buffered separately ensures a PIM
         * licensing failure cannot discard valid active assignment truth
         * and cannot leak a partial PIM snapshot.
         */
        var baseSink =
            new BufferedObservationSink();

        var baseContext =
            context with
            {
                Sink =
                    baseSink
            };

        _ =
            await CollectBaseAssignmentsAsync(
                baseContext,
                PimPermissionLimitationCode,
                cancellationToken);

        if (!CanCollectPim(
                context.Connection))
        {
            await baseSink.FlushAsync(
                context.Sink,
                cancellationToken);

            return new(
                SnapshotAuthoritative:
                    false,
                CapabilityLimitationCode:
                    PimPermissionLimitationCode);
        }

        var pimSink =
            new BufferedObservationSink();

        var pimContext =
            context with
            {
                Sink =
                    pimSink
            };

        try
        {
            /*
             * Active schedule instances use roleAssignmentOriginId when
             * available and the same "base:" namespace as roleAssignments.
             * This makes PIM metadata enrich the canonical active assignment
             * rather than creating a second inventory row.
             */
            await CollectAssignmentsAsync(
                pimContext,
                ActiveUri,
                ComplianceOperationsPrivilegedAssignmentStates
                    .Active,
                PimPermissions,
                graphResource:
                    "roleAssignmentScheduleInstances",
                sourceAssignmentIdPrefix:
                    "base:",
                cancellationToken,
                roleDefinitionLoader:
                    null,
                preferRoleAssignmentOriginId:
                    true);

            await CollectAssignmentsAsync(
                pimContext,
                EligibleUri,
                ComplianceOperationsPrivilegedAssignmentStates
                    .Eligible,
                PimPermissions,
                graphResource:
                    "roleEligibilityScheduleInstances",
                sourceAssignmentIdPrefix:
                    string.Empty,
                cancellationToken);

            /*
             * Base active assignments are accepted first. PIM active
             * observations sharing the same source identity are accepted
             * afterward and therefore enrich the same canonical projection.
             */
            await baseSink.FlushAsync(
                context.Sink,
                cancellationToken);

            await pimSink.FlushAsync(
                context.Sink,
                cancellationToken);

            return new();
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
            when (
                string.Equals(
                    exception.RemoteCode,
                    PimLicenseRequiredRemoteCode,
                    StringComparison.OrdinalIgnoreCase))
        {
            /*
             * PIM is optional enrichment. Active unifiedRoleAssignments
             * remain valid source truth even when the tenant cannot expose
             * PIM schedule data.
             */
            await baseSink.FlushAsync(
                context.Sink,
                cancellationToken);

            return new(
                SnapshotAuthoritative:
                    false,
                CapabilityLimitationCode:
                    PimLicenseLimitationCode);
        }
    }
    private async Task<ComplianceMicrosoftCollectorResult>
        CollectBaseAssignmentsAsync(
            ComplianceMicrosoftCollectorContext context,
            string limitationCode,
            CancellationToken cancellationToken)
    {
        await CollectAssignmentsAsync(
            context,
            BaseAssignmentsUri,
            ComplianceOperationsPrivilegedAssignmentStates
                .Active,
            RequiredPermissions,
            graphResource:
                "roleAssignments",
            sourceAssignmentIdPrefix:
                "base:",
            cancellationToken,
            token =>
                LoadBaseRoleDefinitionsAsync(
                    context,
                    token));

        /*
         * Base assignments are valid inventory but are not an
         * authoritative replacement for PIM schedule/eligibility data.
         * Snapshot reconciliation must therefore not tombstone
         * previously observed PIM assignments.
         */
        return new(
            SnapshotAuthoritative:
                false,
            CapabilityLimitationCode:
                limitationCode);
    }

    private async Task<
        IReadOnlyDictionary<
            string,
            BaseRoleDefinitionSnapshot>>
        LoadBaseRoleDefinitionsAsync(
            ComplianceMicrosoftCollectorContext context,
            CancellationToken cancellationToken)
    {
        var definitions =
            new Dictionary<
                string,
                BaseRoleDefinitionSnapshot>(
                    StringComparer.OrdinalIgnoreCase);

        await ComplianceEntraCollectorSupport
            .WalkCollectionAsync(
                _graph,
                context.Connection,
                RequiredPermissions,
                context.Execution,
                ComplianceEntraCollectorSupport
                    .GraphUri(
                        context.Connection,
                        BaseRoleDefinitionsUri),
                (
                    item,
                    _) =>
                {
                    var id =
                        ComplianceEntraCollectorSupport
                            .RequiredId(
                                item);

                    definitions[id] =
                        new BaseRoleDefinitionSnapshot(
                            id,
                            ComplianceEntraCollectorSupport
                                .OptionalString(
                                    item,
                                    "displayName"),
                            ComplianceEntraCollectorSupport
                                .OptionalString(
                                    item,
                                    "templateId"));

                    return Task.CompletedTask;
                },
                cancellationToken);

        return definitions;
    }

    private async Task CollectAssignmentsAsync(
        ComplianceMicrosoftCollectorContext context,
        string relativeUri,
        string assignmentState,
        IReadOnlyCollection<string> permissions,
        string graphResource,
        string sourceAssignmentIdPrefix,
        CancellationToken cancellationToken,
        Func<
            CancellationToken,
            Task<
                IReadOnlyDictionary<
                    string,
                    BaseRoleDefinitionSnapshot>>>?
            roleDefinitionLoader = null,
        bool preferRoleAssignmentOriginId = false)
    {
        IReadOnlyDictionary<
            string,
            BaseRoleDefinitionSnapshot>?
            loadedRoleDefinitions =
                null;

        await ComplianceEntraCollectorSupport
            .WalkCollectionAsync(
                _graph,
                context.Connection,
                permissions,
                context.Execution,
                ComplianceEntraCollectorSupport
                    .GraphUri(
                        context.Connection,
                        relativeUri),
                async (
                    item,
                    token) =>
                {
                    var sourceAssignmentId =
                        ComplianceEntraCollectorSupport
                            .RequiredId(
                                item);

                    if (preferRoleAssignmentOriginId)
                    {
                        sourceAssignmentId =
                            ComplianceEntraCollectorSupport
                                .OptionalString(
                                    item,
                                    "roleAssignmentOriginId") ??
                            sourceAssignmentId;
                    }

                    var assignmentId =
                        sourceAssignmentIdPrefix +
                        sourceAssignmentId;

                    var principalId =
                        ComplianceEntraCollectorSupport
                            .OptionalString(
                                item,
                                "principalId") ??
                        throw ComplianceEntraCollectorSupport
                            .Failure(
                                "compliance.entra.privileged.principal_required",
                                "Entra privileged assignment omitted principalId.");

                    if (
                        !item.TryGetProperty(
                            "principal",
                            out var principal) ||
                        principal.ValueKind !=
                            JsonValueKind.Object)
                    {
                        throw ComplianceEntraCollectorSupport
                            .Failure(
                                "compliance.entra.privileged.principal_required",
                                "Entra privileged assignment omitted expanded principal information.");
                    }

                    var principalType =
                        ComplianceEntraCollectorSupport
                            .ODataType(
                                principal);

                    var roleDefinitionId =
                        ComplianceEntraCollectorSupport
                            .OptionalString(
                                item,
                                "roleDefinitionId");

                    string roleStableKey;
                    string roleDisplayName;

                    if (
                        item.TryGetProperty(
                            "roleDefinition",
                            out var roleDefinition) &&
                        roleDefinition.ValueKind ==
                            JsonValueKind.Object)
                    {
                        roleDefinitionId ??=
                            ComplianceEntraCollectorSupport
                                .RequiredId(
                                    roleDefinition);

                        roleStableKey =
                            StableRoleKey(
                                roleDefinition,
                                roleDefinitionId);

                        roleDisplayName =
                            ComplianceEntraCollectorSupport
                                .OptionalString(
                                    roleDefinition,
                                    "displayName") ??
                            roleStableKey;
                    }
                    else
                    {
                        if (
                            string.IsNullOrWhiteSpace(
                                roleDefinitionId) ||
                            roleDefinitionLoader is null)
                        {
                            throw ComplianceEntraCollectorSupport
                                .Failure(
                                    "compliance.entra.privileged.role_definition_required",
                                    "Entra privileged assignment omitted resolvable role definition information.");
                        }

                        loadedRoleDefinitions ??=
                            await roleDefinitionLoader(
                                token);

                        if (
                            !loadedRoleDefinitions.TryGetValue(
                                roleDefinitionId,
                                out var roleDefinitionSnapshot))
                        {
                            throw ComplianceEntraCollectorSupport
                                .Failure(
                                    "compliance.entra.privileged.role_definition_not_found",
                                    "Entra privileged assignment references an unavailable role definition.");
                        }

                        roleStableKey =
                            StableRoleKey(
                                roleDefinitionSnapshot.TemplateId,
                                roleDefinitionSnapshot.Id);

                        roleDisplayName =
                            roleDefinitionSnapshot.DisplayName ??
                            roleStableKey;
                    }

                    if (
                        string.Equals(
                            principalType,
                            "#microsoft.graph.user",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        await EmitAssignmentAsync(
                            context,
                            item,
                            assignmentId,
                            principalId,
                            groupId:
                                null,
                            roleStableKey,
                            roleDisplayName,
                            assignmentState,
                            ComplianceOperationsPrivilegedAssignmentPaths
                                .Direct,
                            graphResource,
                            token);

                        return;
                    }

                    if (
                        string.Equals(
                            principalType,
                            "#microsoft.graph.group",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        await EmitGroupAssignmentsAsync(
                            context,
                            item,
                            assignmentId,
                            principalId,
                            roleStableKey,
                            roleDisplayName,
                            assignmentState,
                            permissions,
                            graphResource,
                            token);
                    }
                },
                cancellationToken);
    }

    private async Task EmitGroupAssignmentsAsync(
        ComplianceMicrosoftCollectorContext context,
        JsonElement assignment,
        string assignmentId,
        string groupId,
        string roleStableKey,
        string roleDisplayName,
        string assignmentState,
        IReadOnlyCollection<string> permissions,
        string graphResource,
        CancellationToken cancellationToken)
    {
        var relative =
            "/v1.0/groups/" +
            Uri.EscapeDataString(
                groupId) +
            "/transitiveMembers/microsoft.graph.user?$select=id";

        await ComplianceEntraCollectorSupport
            .WalkCollectionAsync(
                _graph,
                context.Connection,
                permissions,
                context.Execution,
                ComplianceEntraCollectorSupport
                    .GraphUri(
                        context.Connection,
                        relative),
                async (
                    user,
                    token) =>
                {
                    var userId =
                        ComplianceEntraCollectorSupport
                            .RequiredId(
                                user);

                    await EmitAssignmentAsync(
                        context,
                        assignment,
                        assignmentId,
                        userId,
                        groupId,
                        roleStableKey,
                        roleDisplayName,
                        assignmentState,
                        ComplianceOperationsPrivilegedAssignmentPaths
                            .GroupBased,
                        graphResource,
                        token);
                },
                cancellationToken);
    }

    private static async Task EmitAssignmentAsync(
        ComplianceMicrosoftCollectorContext context,
        JsonElement source,
        string sourceAssignmentId,
        string userId,
        string? groupId,
        string roleStableKey,
        string roleDisplayName,
        string assignmentState,
        string assignmentPath,
        string graphResource,
        CancellationToken cancellationToken)
    {
        var sourceObjectId =
            ComplianceEntraCollectorSupport
                .RelationshipId(
                    "privilege",
                    assignmentState,
                    sourceAssignmentId,
                    groupId ??
                        "direct",
                    userId);

        var directoryScopeId =
            ComplianceEntraCollectorSupport
                .OptionalString(
                    source,
                    "directoryScopeId");

        var appScopeId =
            ComplianceEntraCollectorSupport
                .OptionalString(
                    source,
                    "appScopeId");

        string? scopeType =
            null;

        string? scopeObjectId =
            null;

        if (
            !string.IsNullOrWhiteSpace(
                appScopeId))
        {
            scopeType =
                "AppScope";

            scopeObjectId =
                appScopeId;
        }
        else if (
            string.Equals(
                directoryScopeId,
                "/",
                StringComparison.Ordinal))
        {
            scopeType =
                "Tenant";

            scopeObjectId =
                "/";
        }
        else if (
            !string.IsNullOrWhiteSpace(
                directoryScopeId))
        {
            scopeType =
                "DirectoryScope";

            scopeObjectId =
                directoryScopeId;
        }

        var assignmentType =
            ComplianceEntraCollectorSupport
                .OptionalString(
                    source,
                    "assignmentType");

        var originId =
            ComplianceEntraCollectorSupport
                .OptionalString(
                    source,
                    "roleAssignmentOriginId");

        var scheduleId =
            ComplianceEntraCollectorSupport
                .OptionalString(
                    source,
                    "roleAssignmentScheduleId");

        var isPim =
            string.Equals(
                assignmentState,
                ComplianceOperationsPrivilegedAssignmentStates
                    .Eligible,
                StringComparison.Ordinal) ||
            string.Equals(
                assignmentType,
                "Activated",
                StringComparison.OrdinalIgnoreCase) ||
            (
                scheduleId is not null &&
                originId is not null &&
                !string.Equals(
                    scheduleId,
                    originId,
                    StringComparison.Ordinal)
            );

        var payload =
            new CompliancePrivilegedAssignmentObservationPayload
            {
                UserSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                UserSourceObjectId =
                    userId,

                GroupSourceKey =
                    ComplianceOperationsSourceKeys
                        .Entra,

                GroupSourceObjectId =
                    groupId,

                SourceAssignmentId =
                    sourceObjectId,

                RoleStableKey =
                    roleStableKey,

                RoleDisplayName =
                    roleDisplayName,

                AssignmentState =
                    assignmentState,

                AssignmentPath =
                    assignmentPath,

                ScopeType =
                    scopeType,

                ScopeObjectId =
                    scopeObjectId,

                ScopeDisplayName =
                    scopeType == "Tenant"
                        ? "Tenant"
                        : null,

                IsPimAssignment =
                    isPim,

                AssignmentDateUtc =
                    ComplianceEntraCollectorSupport
                        .OptionalUtc(
                            source,
                            "startDateTime"),

                ExpirationUtc =
                    ComplianceEntraCollectorSupport
                        .OptionalUtc(
                            source,
                            "endDateTime")
            };

        await context.Sink.AcceptAsync(
            ComplianceEntraCollectorSupport
                .Observation(
                    ComplianceOperationsSourceObjectKinds
                        .PrivilegedAssignment,
                    sourceObjectId,
                    payload,
                    graphResource:
                        graphResource,
                    isDeleted:
                        false),
            cancellationToken);
    }

    private static bool CanCollectPim(
        ComplianceMicrosoftResolvedConnection connection)
    {
        var approved =
            connection.ApprovedScopes
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        return
            approved.Contains(
                "RoleAssignmentSchedule.Read.Directory") &&
            approved.Contains(
                "RoleEligibilitySchedule.Read.Directory");
    }

    private sealed record BaseRoleDefinitionSnapshot(
        string Id,
        string? DisplayName,
        string? TemplateId);

    private static string StableRoleKey(
        string? templateId,
        string roleDefinitionId)
    {
        if (
            string.Equals(
                templateId,
                GlobalAdministratorTemplateId,
                StringComparison.OrdinalIgnoreCase))
        {
            return "entra.global-administrator";
        }

        if (
            string.Equals(
                templateId,
                PrivilegedRoleAdministratorTemplateId,
                StringComparison.OrdinalIgnoreCase))
        {
            return "entra.privileged-role-administrator";
        }

        var identity =
            templateId ??
            roleDefinitionId;

        var normalized =
            Regex.Replace(
                identity
                    .Trim()
                    .ToLowerInvariant(),
                @"[^a-z0-9-]+",
                "-",
                RegexOptions.CultureInvariant)
                .Trim('-');

        if (string.IsNullOrWhiteSpace(
                normalized))
        {
            throw ComplianceEntraCollectorSupport
                .Failure(
                    "compliance.entra.privileged.role_identity_invalid",
                    "Entra privileged role identity is invalid.");
        }

        return
            $"entra.role.{normalized}";
    }

    private static string StableRoleKey(
        JsonElement roleDefinition,
        string roleDefinitionId)
    {
        var templateId =
            ComplianceEntraCollectorSupport
                .OptionalString(
                    roleDefinition,
                    "templateId");

        if (
            string.Equals(
                templateId,
                GlobalAdministratorTemplateId,
                StringComparison.OrdinalIgnoreCase))
        {
            return "entra.global-administrator";
        }

        if (
            string.Equals(
                templateId,
                PrivilegedRoleAdministratorTemplateId,
                StringComparison.OrdinalIgnoreCase))
        {
            return "entra.privileged-role-administrator";
        }

        var identity =
            templateId ??
            roleDefinitionId;

        var normalized =
            Regex.Replace(
                identity
                    .Trim()
                    .ToLowerInvariant(),
                @"[^a-z0-9-]+",
                "-",
                RegexOptions.CultureInvariant)
                .Trim('-');

        if (string.IsNullOrWhiteSpace(
                normalized))
        {
            throw ComplianceEntraCollectorSupport
                .Failure(
                    "compliance.entra.privileged.role_identity_invalid",
                    "Entra privileged role identity is invalid.");
        }

        return
            $"entra.role.{normalized}";
    }

    private sealed class BufferedObservationSink
        : IComplianceMicrosoftObservationSink
    {
        private readonly List<ComplianceMicrosoftObservationEnvelope>
            _observations =
                [];

        public Task AcceptAsync(
            ComplianceMicrosoftObservationEnvelope observation,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(
                observation);

            cancellationToken.ThrowIfCancellationRequested();

            _observations.Add(
                observation);

            return Task.CompletedTask;
        }

        public async Task FlushAsync(
            IComplianceMicrosoftObservationSink destination,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(
                destination);

            foreach (var observation in _observations)
            {
                await destination.AcceptAsync(
                    observation,
                    cancellationToken);
            }
        }
    }
}

public sealed record ComplianceEntraDirectorySyncCommand(
    Guid TargetOrganizationId,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceEntraDirectorySyncResult(
    ComplianceMicrosoftSyncResult Users,
    ComplianceMicrosoftSyncResult Groups,
    ComplianceMicrosoftSyncResult PrivilegedAccess);

public sealed class
    ComplianceEntraInventorySyncCoordinatorTenantService
{
    private readonly
        ComplianceMicrosoftInventoryOrchestratorTenantService
        _orchestrator;

    private readonly ComplianceEntraUsersCollector
        _users;

    private readonly ComplianceEntraGroupsCollector
        _groups;

    private readonly ComplianceEntraPrivilegedAccessCollector
        _privileged;

    public ComplianceEntraInventorySyncCoordinatorTenantService(
        ComplianceMicrosoftInventoryOrchestratorTenantService orchestrator,
        ComplianceEntraUsersCollector users,
        ComplianceEntraGroupsCollector groups,
        ComplianceEntraPrivilegedAccessCollector privileged)
    {
        _orchestrator =
            orchestrator;

        _users =
            users;

        _groups =
            groups;

        _privileged =
            privileged;
    }

    public async Task<ComplianceEntraDirectorySyncResult>
        ExecuteAsync(
            TenantDbContext db,
            ComplianceEntraDirectorySyncCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        if (
            command.Mode is not
                ComplianceOperationsSyncModes.Full and not
                ComplianceOperationsSyncModes.Delta and not
                ComplianceOperationsSyncModes.Manual)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.entra.sync.mode_invalid",
                "Entra directory synchronization supports Full, Delta, and Manual modes.");
        }

        if (
            string.IsNullOrWhiteSpace(
                command.IdempotencyKey))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.entra.sync.idempotency_required",
                "Entra directory synchronization requires an idempotency key.");
        }

        var prefix =
            command.IdempotencyKey.Trim();

        var users =
            await _orchestrator.ExecuteAsync(
                db,
                MicrosoftCommand(
                    command,
                    command.Mode,
                    $"{prefix}:users"),
                _users,
                cancellationToken);

        /*
         * Groups follow Users because memberships and owners resolve
         * against canonical user bindings.
         */
        var groups =
            await _orchestrator.ExecuteAsync(
                db,
                MicrosoftCommand(
                    command,
                    command.Mode,
                    $"{prefix}:groups"),
                _groups,
                cancellationToken);

        /*
         * Role schedule APIs are snapshot APIs, not delta APIs.
         * Full refresh on each directory delta pass gives deterministic
         * stale-assignment reconciliation.
         */
        var privilegeMode =
            command.Mode ==
                ComplianceOperationsSyncModes.Manual
                ? ComplianceOperationsSyncModes.Manual
                : ComplianceOperationsSyncModes.Full;

        var privileged =
            await _orchestrator.ExecuteAsync(
                db,
                MicrosoftCommand(
                    command,
                    privilegeMode,
                    $"{prefix}:privileged"),
                _privileged,
                cancellationToken);

        return new(
            users,
            groups,
            privileged);
    }

    private static ComplianceMicrosoftSyncCommand
        MicrosoftCommand(
            ComplianceEntraDirectorySyncCommand command,
            string mode,
            string idempotencyKey) =>
            new(
                command.TargetOrganizationId,
                ComplianceOperationsSourceKeys
                    .Entra,
                mode,
                idempotencyKey,
                command.RequestedByUserId,
                command.ActorOrganizationId,
                command.AccessPath,
                command.Designation,
                command.AccessGrantId);
}
