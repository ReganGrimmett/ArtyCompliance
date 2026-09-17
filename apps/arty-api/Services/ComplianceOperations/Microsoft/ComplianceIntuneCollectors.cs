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

internal static class ComplianceMicrosoftSoftwareIdentity
{
    private static readonly Regex Whitespace =
        new(
            @"\s+",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static string ProductKey(
        string displayName,
        string? publisher)
    {
        var name =
            NormalizeComponent(
                displayName);

        if (string.IsNullOrWhiteSpace(
                name))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.software.name_required",
                "Microsoft software inventory omitted the product display name.");
        }

        var normalizedPublisher =
            NormalizeComponent(
                publisher);

        var raw =
            normalizedPublisher +
            "|" +
            name;

        if (raw.Length <= 450)
        {
            return raw;
        }

        return
            raw[..380] +
            "|sha256:" +
            StableToken(
                raw);
    }

    public static string Version(
        string value)
    {
        var normalized =
            NormalizeComponent(
                value);

        if (string.IsNullOrWhiteSpace(
                normalized))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.microsoft.software.version_invalid",
                "Microsoft software inventory version is invalid.");
        }

        return normalized;
    }

    public static string StableToken(
        string value)
    {
        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        value)))
            .ToLowerInvariant();
    }

    private static string NormalizeComponent(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return string.Empty;
        }

        return Whitespace
            .Replace(
                value
                    .Normalize(
                        NormalizationForm.FormKC)
                    .Trim()
                    .ToLowerInvariant(),
                " ");
    }
}

internal static class ComplianceIntuneCollectorSupport
{
    private const int MaximumGraphPages =
        10000;

    public const int MaximumDetectedApps =
        50000;

    public const int MaximumInstallationRelationships =
        500000;

    private static readonly JsonSerializerOptions
        PayloadJsonOptions =
            new(JsonSerializerDefaults.Web)
            {
                DefaultIgnoreCondition =
                    JsonIgnoreCondition.WhenWritingNull
            };

    private static readonly HashSet<string>
        PlaceholderSerialNumbers =
            new(
                new[]
                {
                    "0",
                    "N/A",
                    "NA",
                    "NONE",
                    "UNKNOWN",
                    "NOT AVAILABLE",
                    "DEFAULT STRING",
                    "SYSTEM SERIAL NUMBER",
                    "TO BE FILLED BY O.E.M.",
                    "TO BE FILLED BY OEM"
                },
                StringComparer.OrdinalIgnoreCase);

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

        throw new ComplianceMicrosoftRuntimeException(
            StatusCodes.Status422UnprocessableEntity,
            "compliance.intune.snapshot_mode_required",
            "Intune inventory collection requires a Full or Manual snapshot synchronization.");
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
                "compliance.intune.graph.relative_uri_invalid",
                "Intune Graph relative URI is invalid.");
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

    public static async Task<int>
        WalkCollectionAsync(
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

        var processed =
            0;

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
                processed++;

                await handler(
                    item,
                    cancellationToken);
            }

            if (page.NextLink is null)
            {
                return processed;
            }

            current =
                page.NextLink;
        }

        throw Failure(
            "compliance.intune.pagination.limit_exceeded",
            "Microsoft Graph exceeded the permitted Intune pagination limit.");
    }

    public static ComplianceMicrosoftObservationEnvelope
        Observation(
            string objectKind,
            string sourceObjectId,
            object payload,
            string graphResource,
            string? sourceVersion = null)
    {
        if (string.IsNullOrWhiteSpace(
                sourceObjectId))
        {
            throw Failure(
                "compliance.intune.object.id_required",
                "Microsoft Intune object identifier is required.");
        }

        var normalizedPayload =
            JsonSerializer.Serialize(
                payload ??
                throw Failure(
                    "compliance.intune.payload.required",
                    "Microsoft Intune canonical payload is required."),
                payload.GetType(),
                PayloadJsonOptions);

        var metadata =
            JsonSerializer.Serialize(
                new
                {
                    graphResource,
                    collectionMode =
                        "SuccessfulSnapshot"
                },
                PayloadJsonOptions);

        var identity =
            string.Join(
                "\n",
                objectKind,
                sourceObjectId,
                normalizedPayload,
                sourceVersion ??
                    string.Empty);

        var hash =
            ComplianceMicrosoftSoftwareIdentity
                .StableToken(
                    identity);

        return new(
            objectKind,
            sourceObjectId,
            $"intune:{hash}",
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
                false);
    }

    public static string RequiredId(
        JsonElement item)
    {
        return OptionalString(
                   item,
                   "id") ??
               throw Failure(
                   "compliance.intune.object.id_required",
                   "Microsoft Intune response omitted an object identifier.");
    }

    public static string RequiredString(
        JsonElement item,
        string propertyName,
        string errorCode,
        string errorMessage)
    {
        return OptionalString(
                   item,
                   propertyName) ??
               throw Failure(
                   errorCode,
                   errorMessage);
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
                JsonValueKind.Null ||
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

    public static DateTime? OptionalUtc(
        JsonElement item,
        string propertyName)
    {
        var value =
            OptionalString(
                item,
                propertyName);

        if (value is null)
        {
            return null;
        }

        if (
            DateTimeOffset.TryParse(
                value,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal |
                System.Globalization.DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            return parsed.UtcDateTime;
        }

        throw Failure(
            "compliance.intune.timestamp_invalid",
            $"Microsoft Intune property '{propertyName}' contained an invalid UTC timestamp.");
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

    public static string? ETag(
        JsonElement item) =>
        OptionalString(
            item,
            "@odata.etag");

    public static List<
        ComplianceDeviceIdentifierObservationPayload>
        DeviceIdentifiers(
            JsonElement device)
    {
        var identifiers =
            new List<
                ComplianceDeviceIdentifierObservationPayload>();

        var intuneManagedDeviceId =
            RequiredId(
                device);

        identifiers.Add(
            new()
            {
                Kind =
                    ComplianceOperationsDeviceIdentifierKinds
                        .IntuneManagedDeviceId,

                Value =
                    intuneManagedDeviceId
            });

        var entraDeviceId =
            OptionalString(
                device,
                "azureADDeviceId");

        if (
            entraDeviceId is not null &&
            Guid.TryParse(
                entraDeviceId,
                out var parsedEntraId) &&
            parsedEntraId !=
                Guid.Empty)
        {
            identifiers.Add(
                new()
                {
                    Kind =
                        ComplianceOperationsDeviceIdentifierKinds
                            .EntraDeviceId,

                    Value =
                        parsedEntraId
                            .ToString("D")
                });
        }

        var serialNumber =
            OptionalString(
                device,
                "serialNumber");

        if (IsMeaningfulSerialNumber(
                serialNumber))
        {
            identifiers.Add(
                new()
                {
                    Kind =
                        ComplianceOperationsDeviceIdentifierKinds
                            .SerialNumber,

                    Value =
                        serialNumber!
                });
        }

        return identifiers;
    }

    public static string InstallationSourceId(
        string detectedAppId,
        string managedDeviceId) =>
        "installation:" +
        detectedAppId +
        ":" +
        managedDeviceId;

    public static string SoftwareProductSourceId(
        string detectedAppId) =>
        "product:" +
        detectedAppId;

    public static string SoftwareVersionSourceId(
        string detectedAppId,
        string normalizedVersion) =>
        "version:" +
        detectedAppId +
        ":" +
        ComplianceMicrosoftSoftwareIdentity
            .StableToken(
                normalizedVersion);

    private static bool IsMeaningfulSerialNumber(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return false;
        }

        return !PlaceholderSerialNumbers.Contains(
            value.Trim());
    }

    public static ComplianceMicrosoftRuntimeException
        Failure(
            string code,
            string message) =>
            new(
                StatusCodes.Status502BadGateway,
                code,
                message);
}

public sealed class ComplianceIntuneDevicesCollector
    : IComplianceMicrosoftInventoryCollector,
      IComplianceMicrosoftSnapshotReconciliationCollector
{
    private const string InitialUri =
        "/v1.0/deviceManagement/managedDevices?$select=id,deviceName,managedDeviceName,operatingSystem,osVersion,manufacturer,model,serialNumber,azureADDeviceId,isEncrypted,complianceState,lastSyncDateTime";

    private static readonly IReadOnlyCollection<string>
        Permissions =
            Array.AsReadOnly(
                new[]
                {
                    "DeviceManagementManagedDevices.Read.All"
                });

    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .Device
                });

    private readonly ComplianceMicrosoftGraphClient
        _graph;

    public ComplianceIntuneDevicesCollector(
        ComplianceMicrosoftGraphClient graph)
    {
        _graph =
            graph ??
            throw new ArgumentNullException(
                nameof(graph));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Intune;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes.Devices;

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
        ComplianceIntuneCollectorSupport
            .RequireSnapshotMode(
                context.Mode);

        _ =
            await ComplianceIntuneCollectorSupport
                .WalkCollectionAsync(
                    _graph,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    ComplianceIntuneCollectorSupport
                        .GraphUri(
                            context.Connection,
                            InitialUri),
                    async (
                        device,
                        token) =>
                    {
                        var id =
                            ComplianceIntuneCollectorSupport
                                .RequiredId(
                                    device);

                        var deviceName =
                            ComplianceIntuneCollectorSupport
                                .OptionalString(
                                    device,
                                    "deviceName");

                        var managedDeviceName =
                            ComplianceIntuneCollectorSupport
                                .OptionalString(
                                    device,
                                    "managedDeviceName");

                        var encrypted =
                            ComplianceIntuneCollectorSupport
                                .OptionalBoolean(
                                    device,
                                    "isEncrypted");

                        var lastCheckInAtUtc =
                            ComplianceIntuneCollectorSupport
                                .OptionalUtc(
                                    device,
                                    "lastSyncDateTime");

                        var payload =
                            new ComplianceDeviceObservationPayload
                            {
                                DisplayName =
                                    deviceName ??
                                    managedDeviceName ??
                                    id,

                                HostName =
                                    deviceName,

                                OperatingSystem =
                                    ComplianceIntuneCollectorSupport
                                        .OptionalString(
                                            device,
                                            "operatingSystem"),

                                OperatingSystemVersion =
                                    ComplianceIntuneCollectorSupport
                                        .OptionalString(
                                            device,
                                            "osVersion"),

                                Manufacturer =
                                    ComplianceIntuneCollectorSupport
                                        .OptionalString(
                                            device,
                                            "manufacturer"),

                                Model =
                                    ComplianceIntuneCollectorSupport
                                        .OptionalString(
                                            device,
                                            "model"),

                                SerialNumber =
                                    ComplianceIntuneCollectorSupport
                                        .OptionalString(
                                            device,
                                            "serialNumber"),

                                HardwareUuid =
                                    null,

                                FirmwareVersion =
                                    null,

                                ComplianceState =
                                    ComplianceIntuneCollectorSupport
                                        .OptionalString(
                                            device,
                                            "complianceState"),

                                EncryptionState =
                                    encrypted.HasValue
                                        ? encrypted.Value
                                            ? "Encrypted"
                                            : "NotEncrypted"
                                        : null,

                                LastCheckInAtUtc =
                                    lastCheckInAtUtc,

                                Identifiers =
                                    ComplianceIntuneCollectorSupport
                                        .DeviceIdentifiers(
                                            device)
                            };


                        await context.Sink.AcceptAsync(
                            ComplianceIntuneCollectorSupport
                                .Observation(
                                    ComplianceOperationsSourceObjectKinds
                                        .Device,
                                    id,
                                    payload,
                                    graphResource:
                                        "deviceManagement.managedDevices",
                                    sourceVersion:
                                        ComplianceIntuneCollectorSupport
                                            .ETag(
                                                device)),
                            token);
                    },
                    cancellationToken);

        return new();
    }
}


public sealed class ComplianceIntuneSoftwareCollector
    : IComplianceMicrosoftInventoryCollector,
      IComplianceMicrosoftSnapshotReconciliationCollector
{
    private const string InitialUri =
        "/v1.0/deviceManagement/detectedApps?$select=id,displayName,version,publisher,platform,deviceCount";

    private static readonly IReadOnlyCollection<string>
        Permissions =
            Array.AsReadOnly(
                new[]
                {
                    "DeviceManagementManagedDevices.Read.All"
                });


    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .SoftwareProduct,

                    ComplianceOperationsSourceObjectKinds
                        .SoftwareVersion,

                    ComplianceOperationsSourceObjectKinds
                        .SoftwareInstallation
                });

    private readonly ComplianceMicrosoftGraphClient
        _graph;

    public ComplianceIntuneSoftwareCollector(
        ComplianceMicrosoftGraphClient graph)
    {
        _graph =
            graph ??
            throw new ArgumentNullException(
                nameof(graph));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys.Intune;


    public string ScopeKey =>
        ComplianceOperationsSyncScopes.Software;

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
        ComplianceIntuneCollectorSupport
            .RequireSnapshotMode(
                context.Mode);

        var installationRelationships =
            0;

        var detectedApps =
            await ComplianceIntuneCollectorSupport
                .WalkCollectionAsync(
                    _graph,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    ComplianceIntuneCollectorSupport
                        .GraphUri(
                            context.Connection,
                            InitialUri),
                    async (
                        app,
                        token) =>
                    {
                        var detectedAppId =
                            ComplianceIntuneCollectorSupport
                                .RequiredId(
                                    app);

                        var displayName =
                            ComplianceIntuneCollectorSupport
                                .RequiredString(
                                    app,
                                    "displayName",
                                    "compliance.intune.software.name_required",
                                    "Intune detected application omitted displayName.");

                        var publisher =
                            ComplianceIntuneCollectorSupport
                                .OptionalString(
                                    app,
                                    "publisher");

                        var productKey =
                            ComplianceMicrosoftSoftwareIdentity
                                .ProductKey(
                                    displayName,
                                    publisher);


                        var product =
                            new ComplianceSoftwareProductObservationPayload
                            {
                                NormalizedKey =
                                    productKey,

                                DisplayName =
                                    displayName,

                                Publisher =
                                    publisher
                            };

                        await context.Sink.AcceptAsync(
                            ComplianceIntuneCollectorSupport
                                .Observation(
                                    ComplianceOperationsSourceObjectKinds
                                        .SoftwareProduct,
                                    ComplianceIntuneCollectorSupport
                                        .SoftwareProductSourceId(
                                            detectedAppId),
                                    product,
                                    graphResource:
                                        "deviceManagement.detectedApps",
                                    sourceVersion:
                                        ComplianceIntuneCollectorSupport
                                            .ETag(
                                                app)),
                            token);

                        var sourceVersion =
                            ComplianceIntuneCollectorSupport
                                .OptionalString(
                                    app,
                                    "version");

                        string? normalizedVersion =
                            null;

                        if (
                            !string.IsNullOrWhiteSpace(
                                sourceVersion))
                        {
                            normalizedVersion =
                                ComplianceMicrosoftSoftwareIdentity
                                    .Version(
                                        sourceVersion);

                            var version =
                                new ComplianceSoftwareVersionObservationPayload
                                {
                                    ProductNormalizedKey =
                                        productKey,

                                    ProductDisplayName =
                                        displayName,

                                    Publisher =
                                        publisher,


                                    NormalizedVersion =
                                        normalizedVersion,

                                    DisplayVersion =
                                        sourceVersion
                                };

                            await context.Sink.AcceptAsync(
                                ComplianceIntuneCollectorSupport
                                    .Observation(
                                        ComplianceOperationsSourceObjectKinds
                                            .SoftwareVersion,
                                        ComplianceIntuneCollectorSupport
                                            .SoftwareVersionSourceId(
                                                detectedAppId,
                                                normalizedVersion),
                                        version,
                                        graphResource:
                                            "deviceManagement.detectedApps",
                                        sourceVersion:
                                            ComplianceIntuneCollectorSupport
                                                .ETag(
                                                    app)),
                                token);
                        }

                        var managedDevicesUri =
                            "/v1.0/deviceManagement/detectedApps/" +
                            Uri.EscapeDataString(
                                detectedAppId) +
                            "/managedDevices?$select=id,azureADDeviceId,serialNumber";

                        _ =
                            await ComplianceIntuneCollectorSupport
                                .WalkCollectionAsync(
                                    _graph,
                                    context.Connection,
                                    RequiredPermissions,
                                    context.Execution,
                                    ComplianceIntuneCollectorSupport
                                        .GraphUri(
                                            context.Connection,
                                            managedDevicesUri),
                                    async (
                                        managedDevice,
                                        relationshipToken) =>
                                    {
                                        installationRelationships++;

                                        if (
                                            installationRelationships >
                                            ComplianceIntuneCollectorSupport
                                                .MaximumInstallationRelationships)
                                        {
                                            throw ComplianceIntuneCollectorSupport
                                                .Failure(
                                                    "compliance.intune.software.relationship_limit_exceeded",
                                                    "Intune detected-application installation relationships exceeded the permitted collection bound.");
                                        }

                                        var managedDeviceId =
                                            ComplianceIntuneCollectorSupport
                                                .RequiredId(
                                                    managedDevice);


                                        var installationKey =
                                            ComplianceIntuneCollectorSupport
                                                .InstallationSourceId(
                                                    detectedAppId,
                                                    managedDeviceId);

                                        var installation =
                                            new ComplianceSoftwareInstallationObservationPayload
                                            {
                                                SourceInstallationKey =
                                                    installationKey,

                                                DeviceIdentifiers =
                                                    ComplianceIntuneCollectorSupport
                                                        .DeviceIdentifiers(
                                                            managedDevice),

                                                ProductNormalizedKey =
                                                    productKey,

                                                ProductDisplayName =
                                                    displayName,

                                                Publisher =
                                                    publisher,

                                                NormalizedVersion =
                                                    normalizedVersion,

                                                DisplayVersion =
                                                    sourceVersion
                                            };

                                        await context.Sink.AcceptAsync(
                                            ComplianceIntuneCollectorSupport
                                                .Observation(
                                                    ComplianceOperationsSourceObjectKinds
                                                        .SoftwareInstallation,
                                                    installationKey,
                                                    installation,
                                                    graphResource:
                                                        "deviceManagement.detectedApps.managedDevices"),
                                            relationshipToken);
                                    },
                                    token);
                    },
                    cancellationToken);

        if (
            detectedApps >
            ComplianceIntuneCollectorSupport
                .MaximumDetectedApps)
        {
            throw ComplianceIntuneCollectorSupport
                .Failure(
                    "compliance.intune.software.detected_app_limit_exceeded",
                    "Intune detected-application inventory exceeded the permitted collection bound.");
        }

        return new();
    }
}

public sealed record ComplianceIntuneInventorySyncCommand(
    Guid TargetOrganizationId,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceIntuneInventorySyncResult(
    ComplianceMicrosoftSyncResult Devices,
    ComplianceMicrosoftSyncResult Software,
    string RequestedMode,
    string EffectiveMode);

public sealed class
    ComplianceIntuneInventorySyncCoordinatorTenantService
{
    private readonly
        ComplianceMicrosoftInventoryOrchestratorTenantService
        _orchestrator;

    private readonly ComplianceIntuneDevicesCollector
        _devices;

    private readonly ComplianceIntuneSoftwareCollector
        _software;

    public ComplianceIntuneInventorySyncCoordinatorTenantService(
        ComplianceMicrosoftInventoryOrchestratorTenantService orchestrator,
        ComplianceIntuneDevicesCollector devices,
        ComplianceIntuneSoftwareCollector software)
    {
        _orchestrator =
            orchestrator ??
            throw new ArgumentNullException(
                nameof(orchestrator));

        _devices =
            devices ??
            throw new ArgumentNullException(
                nameof(devices));

        _software =
            software ??
            throw new ArgumentNullException(
                nameof(software));
    }

    public async Task<ComplianceIntuneInventorySyncResult>
        ExecuteAsync(
            TenantDbContext db,
            ComplianceIntuneInventorySyncCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            command);

        if (
            string.IsNullOrWhiteSpace(
                command.IdempotencyKey))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.intune.sync.idempotency_required",
                "Intune inventory synchronization requires an idempotency key.");
        }

        var effectiveMode =
            EffectiveSnapshotMode(
                command.Mode);

        var prefix =
            command.IdempotencyKey.Trim();

        /*
         * Device inventory always precedes software installation
         * inventory. Installation projection is fail-closed and must
         * resolve exactly one already-known canonical device.
         */
        var devices =
            await _orchestrator.ExecuteAsync(
                db,
                MicrosoftCommand(
                    command,
                    effectiveMode,
                    $"{prefix}:devices"),
                _devices,
                cancellationToken);

        var software =
            await _orchestrator.ExecuteAsync(
                db,
                MicrosoftCommand(
                    command,
                    effectiveMode,
                    $"{prefix}:software"),
                _software,
                cancellationToken);

        return new(
            devices,
            software,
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
             * Microsoft Graph exposes these Intune inventories as list
             * resources rather than true Graph delta resources. A
             * scheduled Delta intent therefore executes a governed Full
             * snapshot, preserving truthful cursor semantics.
             */
            ComplianceOperationsSyncModes.Delta =>
                ComplianceOperationsSyncModes.Full,

            _ =>
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.intune.sync.mode_invalid",
                    "Intune inventory synchronization supports Full, Manual, or Delta intent.")
        };


    private static ComplianceMicrosoftSyncCommand
        MicrosoftCommand(
            ComplianceIntuneInventorySyncCommand command,
            string mode,
            string idempotencyKey) =>
            new(
                command.TargetOrganizationId,
                ComplianceOperationsSourceKeys
                    .Intune,
                mode,
                idempotencyKey,
                command.RequestedByUserId,
                command.ActorOrganizationId,
                command.AccessPath,
                command.Designation,
                command.AccessGrantId);
}
