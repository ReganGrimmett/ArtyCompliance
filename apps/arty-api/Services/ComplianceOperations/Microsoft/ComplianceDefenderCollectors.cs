using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

internal static class ComplianceDefenderCollectorSupport
{
    private const int MaximumPages =
        ComplianceDefenderRuntimeRules.MaximumRequestsPerHour;

    private static readonly JsonSerializerOptions
        PayloadJsonOptions =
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
            "compliance.defender.snapshot_mode_required",
            "Microsoft Defender machine inventory requires a Full or Manual snapshot synchronization.");
    }

    public static Uri ApiUri(
        ComplianceDefenderResolvedConnection connection,
        string relativeUri)
    {
        ArgumentNullException.ThrowIfNull(
            connection);

        if (
            string.IsNullOrWhiteSpace(
                relativeUri) ||
            !relativeUri.StartsWith(
                "/api/",
                StringComparison.Ordinal))
        {
            throw Failure(
                StatusCodes.Status500InternalServerError,
                "compliance.defender.api.relative_uri_invalid",
                "Microsoft Defender relative API URI is invalid.");
        }

        var uri =
            new Uri(
                connection.ApiRoot.AbsoluteUri
                    .TrimEnd('/') +
                relativeUri,
                UriKind.Absolute);

        ComplianceDefenderRuntimeRules
            .ValidateApiUri(
                uri,
                connection);

        return uri;
    }

    public static async Task<int> WalkCollectionAsync(
        ComplianceDefenderApiClient api,
        ComplianceDefenderResolvedConnection connection,
        IReadOnlyCollection<string> permissions,
        ComplianceMicrosoftExecutionContext execution,
        Uri startUri,
        Func<JsonElement, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            api);

        ArgumentNullException.ThrowIfNull(
            connection);

        ArgumentNullException.ThrowIfNull(
            permissions);

        ArgumentNullException.ThrowIfNull(
            execution);

        ArgumentNullException.ThrowIfNull(
            startUri);

        ArgumentNullException.ThrowIfNull(
            handler);

        var current =
            startUri;

        var visited =
            new HashSet<string>(
                StringComparer.Ordinal);

        var processed =
            0;

        for (
            var pageNumber = 1;
            pageNumber <= MaximumPages;
            pageNumber++)
        {
            if (
                !visited.Add(
                    current.AbsoluteUri))
            {
                throw Failure(
                    StatusCodes.Status502BadGateway,
                    "compliance.defender.pagination.cycle",
                    "Microsoft Defender returned a repeated continuation URI.");
            }

            var page =
                await api.GetPageAsync(
                    connection,
                    permissions,
                    execution,
                    current,
                    cancellationToken);

            foreach (var item in page.Items)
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
            StatusCodes.Status503ServiceUnavailable,
            "compliance.defender.pagination.limit_exceeded",
            "Microsoft Defender exceeded the permitted collection-page limit.");
    }

    public static ComplianceMicrosoftObservationEnvelope
        DeviceObservation(
            string sourceObjectId,
            ComplianceDeviceObservationPayload payload,
            JsonElement machine)
    {
        if (
            string.IsNullOrWhiteSpace(
                sourceObjectId))
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.defender.machine.id_required",
                "Microsoft Defender machine omitted its source identifier.");
        }

        ArgumentNullException.ThrowIfNull(
            payload);

        var sourceModifiedAtUtc =
            OptionalUtc(
                machine,
                "lastSeen");

        var normalizedPayload =
            JsonSerializer.Serialize(
                payload,
                PayloadJsonOptions);

        var metadata =
            JsonSerializer.Serialize(
                new
                {
                    defenderResource =
                        "machines",

                    firstSeen =
                        OptionalUtc(
                            machine,
                            "firstSeen"),

                    lastSeen =
                        sourceModifiedAtUtc,

                    healthStatus =
                        OptionalString(
                            machine,
                            "healthStatus"),

                    riskScore =
                        OptionalString(
                            machine,
                            "riskScore"),

                    exposureLevel =
                        OptionalString(
                            machine,
                            "exposureLevel"),

                    onboardingStatus =
                        OptionalString(
                            machine,
                            "onboardingStatus"),

                    deviceValue =
                        OptionalString(
                            machine,
                            "deviceValue"),

                    osBuild =
                        OptionalNumberString(
                            machine,
                            "osBuild"),

                    osArchitecture =
                        OptionalString(
                            machine,
                            "osArchitecture"),

                    rbacGroupName =
                        OptionalString(
                            machine,
                            "rbacGroupName")
                },
                PayloadJsonOptions);

        var sourceVersion =
            sourceModifiedAtUtc?
                .ToString(
                    "O",
                    CultureInfo.InvariantCulture);

        /*
         * Source-specific technical metadata participates in the
         * observation identity. Risk, exposure, or health changes must
         * therefore produce a retained source observation even where the
         * canonical device payload itself did not change.
         */
        var identity =
            string.Join(
                "\n",
                ComplianceOperationsSourceObjectKinds
                    .Device,
                sourceObjectId.Trim(),
                normalizedPayload,
                metadata,
                sourceVersion ??
                    string.Empty);

        var hash =
            Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        identity)))
                .ToLowerInvariant();

        return new(
            ComplianceOperationsSourceObjectKinds
                .Device,
            sourceObjectId.Trim(),
            $"defender:{hash}",
            normalizedPayload,
            metadata,
            SourceEventId:
                null,
            SourceVersion:
                sourceVersion,
            SourceModifiedAtUtc:
                sourceModifiedAtUtc,
            ObservedAtUtc:
                DateTime.UtcNow,
            IsDeleted:
                false);
    }

    public static string RequiredString(
        JsonElement element,
        string propertyName,
        string code,
        string message)
    {
        var value =
            OptionalString(
                element,
                propertyName);

        if (value is not null)
        {
            return value;
        }

        throw Failure(
            StatusCodes.Status502BadGateway,
            code,
            message);
    }

    public static string? OptionalString(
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
                JsonValueKind.String)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.defender.api.response_invalid",
                $"Microsoft Defender property '{propertyName}' has an invalid type.");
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

        if (value.Length > 4000)
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.defender.api.response_invalid",
                $"Microsoft Defender property '{propertyName}' exceeds the permitted metadata length.");
        }

        return value;
    }

    public static DateTime? OptionalUtc(
        JsonElement element,
        string propertyName)
    {
        var value =
            OptionalString(
                element,
                propertyName);

        if (value is null)
        {
            return null;
        }

        if (
            !DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal |
                DateTimeStyles.AdjustToUniversal,
                out var parsed))
        {
            throw Failure(
                StatusCodes.Status502BadGateway,
                "compliance.defender.api.response_invalid",
                $"Microsoft Defender property '{propertyName}' is not a valid UTC timestamp.");
        }

        return parsed.UtcDateTime;
    }

    public static string? OptionalNumberString(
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
            property.ValueKind ==
                JsonValueKind.Number &&
            property.TryGetInt64(
                out var integer))
        {
            return integer.ToString(
                CultureInfo.InvariantCulture);
        }

        if (
            property.ValueKind ==
                JsonValueKind.String)
        {
            var value =
                property.GetString()?
                    .Trim();

            return
                string.IsNullOrWhiteSpace(
                    value)
                    ? null
                    : value;
        }

        throw Failure(
            StatusCodes.Status502BadGateway,
            "compliance.defender.api.response_invalid",
            $"Microsoft Defender property '{propertyName}' has an invalid numeric representation.");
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
}

public sealed class ComplianceDefenderMachinesCollector
    : IComplianceDefenderInventoryCollector,
      IComplianceDefenderSnapshotReconciliationCollector
{
    private const string InitialUri =
        "/api/machines?$top=10000";

    private static readonly IReadOnlyCollection<string>
        Permissions =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceDefenderRuntimeRules
                        .ApplicationPermissionMachineRead
                });

    private static readonly IReadOnlyCollection<string>
        SnapshotKinds =
            Array.AsReadOnly(
                new[]
                {
                    ComplianceOperationsSourceObjectKinds
                        .Device
                });

    private readonly ComplianceDefenderApiClient
        _api;

    public ComplianceDefenderMachinesCollector(
        ComplianceDefenderApiClient api)
    {
        _api =
            api ??
            throw new ArgumentNullException(
                nameof(api));
    }

    public string SourceKey =>
        ComplianceOperationsSourceKeys
            .Defender;

    public string ScopeKey =>
        ComplianceOperationsSyncScopes
            .Devices;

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

    public async Task<ComplianceDefenderCollectorResult>
        CollectAsync(
            ComplianceDefenderCollectorContext context,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            context);

        ComplianceDefenderCollectorSupport
            .RequireSnapshotMode(
                context.Mode);

        _ =
            await ComplianceDefenderCollectorSupport
                .WalkCollectionAsync(
                    _api,
                    context.Connection,
                    RequiredPermissions,
                    context.Execution,
                    ComplianceDefenderCollectorSupport
                        .ApiUri(
                            context.Connection,
                            InitialUri),
                    async (
                        machine,
                        token) =>
                    {
                        var machineId =
                            ComplianceDefenderCollectorSupport
                                .RequiredString(
                                    machine,
                                    "id",
                                    "compliance.defender.machine.id_required",
                                    "Microsoft Defender machine omitted its source identifier.");

                        var computerDnsName =
                            ComplianceDefenderCollectorSupport
                                .OptionalString(
                                    machine,
                                    "computerDnsName");

                        var aadDeviceIdText =
                            ComplianceDefenderCollectorSupport
                                .OptionalString(
                                    machine,
                                    "aadDeviceId");

                        Guid? aadDeviceId =
                            null;

                        if (aadDeviceIdText is not null)
                        {
                            if (
                                !Guid.TryParse(
                                    aadDeviceIdText,
                                    out var parsedAadDeviceId) ||
                                parsedAadDeviceId ==
                                    Guid.Empty)
                            {
                                throw ComplianceDefenderCollectorSupport
                                    .Failure(
                                        StatusCodes.Status502BadGateway,
                                        "compliance.defender.machine.aad_device_id_invalid",
                                        "Microsoft Defender machine returned an invalid Microsoft Entra device identifier.");
                            }

                            aadDeviceId =
                                parsedAadDeviceId;
                        }

                        var identifiers =
                            new List<
                                ComplianceDeviceIdentifierObservationPayload>
                            {
                                new()
                                {
                                    Kind =
                                        ComplianceOperationsDeviceIdentifierKinds
                                            .DefenderMachineId,

                                    Value =
                                        machineId
                                }
                            };

                        if (aadDeviceId.HasValue)
                        {
                            identifiers.Add(
                                new()
                                {
                                    Kind =
                                        ComplianceOperationsDeviceIdentifierKinds
                                            .EntraDeviceId,

                                    Value =
                                        aadDeviceId.Value
                                            .ToString("D")
                                });
                        }

                        var operatingSystemVersion =
                            ComplianceDefenderCollectorSupport
                                .OptionalString(
                                    machine,
                                    "version") ??
                            ComplianceDefenderCollectorSupport
                                .OptionalNumberString(
                                    machine,
                                    "osBuild");

                        var payload =
                            new ComplianceDeviceObservationPayload
                            {
                                DisplayName =
                                    computerDnsName ??
                                    machineId,

                                HostName =
                                    computerDnsName,

                                OperatingSystem =
                                    ComplianceDefenderCollectorSupport
                                        .OptionalString(
                                            machine,
                                            "osPlatform"),

                                OperatingSystemVersion =
                                    operatingSystemVersion,

                                Manufacturer =
                                    null,

                                Model =
                                    null,

                                SerialNumber =
                                    null,

                                HardwareUuid =
                                    null,

                                FirmwareVersion =
                                    null,

                                /*
                                 * Defender healthStatus is not equivalent
                                 * to canonical device compliance state.
                                 * Preserve it only as source metadata.
                                 */
                                ComplianceState =
                                    null,

                                EncryptionState =
                                    null,

                                Identifiers =
                                    identifiers
                            };

                        await context.Sink.AcceptAsync(
                            ComplianceDefenderCollectorSupport
                                .DeviceObservation(
                                    machineId,
                                    payload,
                                    machine),
                            token);
                    },
                    cancellationToken);

        return new();
    }
}

public sealed record ComplianceDefenderInventorySyncCommand(
    Guid TargetOrganizationId,
    string Mode,
    string IdempotencyKey,
    Guid? RequestedByUserId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null);

public sealed record ComplianceDefenderInventorySyncResult(
    ComplianceDefenderSyncResult Devices,
    string RequestedMode,
    string EffectiveMode);

public sealed class
    ComplianceDefenderInventorySyncCoordinatorTenantService
{
    private readonly
        ComplianceDefenderInventoryOrchestratorTenantService
        _orchestrator;

    private readonly ComplianceDefenderMachinesCollector
        _machines;

    public ComplianceDefenderInventorySyncCoordinatorTenantService(
        ComplianceDefenderInventoryOrchestratorTenantService orchestrator,
        ComplianceDefenderMachinesCollector machines)
    {
        _orchestrator =
            orchestrator ??
            throw new ArgumentNullException(
                nameof(orchestrator));

        _machines =
            machines ??
            throw new ArgumentNullException(
                nameof(machines));
    }

    public async Task<ComplianceDefenderInventorySyncResult>
        ExecuteAsync(
            TenantDbContext db,
            ComplianceDefenderInventorySyncCommand command,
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
                "compliance.defender.sync.target_required",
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
                "compliance.defender.sync.idempotency_invalid",
                "Microsoft Defender synchronization idempotency key is invalid.");
        }

        var effectiveMode =
            EffectiveSnapshotMode(
                command.Mode);

        var prefix =
            command.IdempotencyKey.Trim();

        var devices =
            await _orchestrator.ExecuteAsync(
                db,
                new ComplianceDefenderSyncCommand(
                    command.TargetOrganizationId,
                    ComplianceOperationsSourceKeys
                        .Defender,
                    effectiveMode,
                    $"{prefix}:devices",
                    command.RequestedByUserId,
                    command.ActorOrganizationId,
                    command.AccessPath,
                    command.Designation,
                    command.AccessGrantId),
                _machines,
                cancellationToken);

        return new(
            devices,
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
             * The Defender machines inventory is a snapshot/list API,
             * not a durable delta-feed contract. Scheduled Delta intent
             * therefore executes a governed Full snapshot so missing
             * machines are reconciled truthfully.
             */
            ComplianceOperationsSyncModes.Delta =>
                ComplianceOperationsSyncModes.Full,

            _ =>
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status422UnprocessableEntity,
                    "compliance.defender.sync.mode_invalid",
                    "Microsoft Defender machine synchronization supports Full, Manual, or Delta intent.")
        };
}