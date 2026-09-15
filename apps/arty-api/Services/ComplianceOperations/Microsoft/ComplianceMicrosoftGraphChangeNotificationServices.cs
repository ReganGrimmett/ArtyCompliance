using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services.Secrets;
using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public static class
    ComplianceMicrosoftGraphChangeNotificationRules
{
    public const int MaximumValidationTokenLength =
        4096;

    public const int MaximumNotificationTextLength =
        2000;

    public static bool TryResolveScope(
        string? resource,
        out string scopeKey)
    {
        scopeKey =
            string.Empty;

        if (string.IsNullOrWhiteSpace(
                resource))
        {
            return false;
        }

        var normalized =
            resource
                .Trim()
                .TrimStart('/');

        if (
            string.Equals(
                normalized,
                "users",
                StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith(
                "users/",
                StringComparison.OrdinalIgnoreCase))
        {
            scopeKey =
                ComplianceOperationsSyncScopes.Users;

            return true;
        }

        if (
            string.Equals(
                normalized,
                "groups",
                StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith(
                "groups/",
                StringComparison.OrdinalIgnoreCase))
        {
            scopeKey =
                ComplianceOperationsSyncScopes.Groups;

            return true;
        }

        return false;
    }

    public static bool IsSupportedChangeType(
        string? changeType)
    {
        if (string.IsNullOrWhiteSpace(
                changeType))
        {
            return false;
        }

        var normalized =
            changeType.Trim();

        return
            string.Equals(
                normalized,
                "updated",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                normalized,
                "deleted",
                StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsLifecycleNotification(
        string? lifecycleEvent) =>
        !string.IsNullOrWhiteSpace(
            lifecycleEvent);

    public static string NormalizeValidationToken(
        string? validationToken)
    {
        if (
            string.IsNullOrEmpty(
                validationToken) ||
            validationToken.Length >
                MaximumValidationTokenLength ||
            validationToken.Contains(
                '\r',
                StringComparison.Ordinal) ||
            validationToken.Contains(
                '\n',
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Microsoft Graph validation token is invalid.");
        }

        /*
         * Microsoft Graph requires the URL-decoded opaque token to be
         * returned exactly. Do not trim, normalize, JSON encode, or HTML
         * encode it.
         */
        return validationToken;
    }

    public static string BuildEventIdempotencyKey(
        string scopeKey,
        string subscriptionId,
        string? notificationId,
        string resource,
        string changeType,
        string? tenantId)
    {
        if (
            string.IsNullOrWhiteSpace(
                scopeKey) ||
            string.IsNullOrWhiteSpace(
                subscriptionId) ||
            string.IsNullOrWhiteSpace(
                resource) ||
            string.IsNullOrWhiteSpace(
                changeType))
        {
            throw new InvalidOperationException(
                "Microsoft Graph event identity is incomplete.");
        }

        var identity =
            string.Join(
                "\n",
                scopeKey.Trim(),
                subscriptionId.Trim(),
                notificationId?.Trim() ??
                    string.Empty,
                resource.Trim(),
                changeType.Trim(),
                tenantId?.Trim() ??
                    string.Empty);

        var hash =
            Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            identity)))
                .ToLowerInvariant();

        return
            $"event:{scopeKey.Trim().ToLowerInvariant()}:{hash}";
    }
}

public sealed class
    ComplianceMicrosoftGraphChangeNotificationCollection
{
    [JsonPropertyName("value")]
    public List<
        ComplianceMicrosoftGraphChangeNotification>
        Value { get; set; } = [];
}

public sealed class
    ComplianceMicrosoftGraphChangeNotification
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("subscriptionId")]
    public string? SubscriptionId { get; set; }

    [JsonPropertyName("clientState")]
    public string? ClientState { get; set; }

    [JsonPropertyName("changeType")]
    public string? ChangeType { get; set; }

    [JsonPropertyName("resource")]
    public string? Resource { get; set; }

    [JsonPropertyName("tenantId")]
    public string? TenantId { get; set; }

    [JsonPropertyName("lifecycleEvent")]
    public string? LifecycleEvent { get; set; }

    [JsonPropertyName("subscriptionExpirationDateTime")]
    public DateTimeOffset?
        SubscriptionExpirationDateTime { get; set; }
}

public sealed class
    ComplianceMicrosoftGraphChangeNotificationSecurity
{
    public const string
        SecretReferenceConfigurationKey =
            "ComplianceOperations:MicrosoftGraphChangeNotifications:ClientStateSecretReference";

    private const int MinimumSecretBytes =
        32;

    private readonly IConfiguration
        _configuration;

    private readonly ISecretReferenceResolver
        _secretResolver;

    public ComplianceMicrosoftGraphChangeNotificationSecurity(
        IConfiguration configuration,
        ISecretReferenceResolver secretResolver)
    {
        _configuration =
            configuration ??
            throw new ArgumentNullException(
                nameof(configuration));

        _secretResolver =
            secretResolver ??
            throw new ArgumentNullException(
                nameof(secretResolver));
    }

    public async Task<string>
        CreateRouteSignatureAsync(
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(
            targetOrganizationId,
            connectionId,
            connectionVersionId);

        var secret =
            await ResolveSecretAsync(
                cancellationToken);

        return ComputeMac(
            secret,
            $"route|{targetOrganizationId:D}|{connectionId:D}|{connectionVersionId:D}");
    }

    public async Task<bool>
        ValidateRouteSignatureAsync(
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string? suppliedSignature,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(
                suppliedSignature))
        {
            return false;
        }

        var expected =
            await CreateRouteSignatureAsync(
                targetOrganizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        return FixedTimeOpaqueEquals(
            expected,
            suppliedSignature.Trim());
    }

    public async Task<string>
        CreateClientStateAsync(
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken = default)
    {
        ValidateIdentifiers(
            targetOrganizationId,
            connectionId,
            connectionVersionId);

        var secret =
            await ResolveSecretAsync(
                cancellationToken);

        return ComputeMac(
            secret,
            $"client-state|{targetOrganizationId:D}|{connectionId:D}|{connectionVersionId:D}");
    }

    public static bool FixedTimeOpaqueEquals(
        string expected,
        string? supplied)
    {
        if (
            string.IsNullOrWhiteSpace(
                expected) ||
            string.IsNullOrWhiteSpace(
                supplied))
        {
            return false;
        }

        byte[] expectedBytes;
        byte[] suppliedBytes;

        try
        {
            expectedBytes =
                DecodeBase64Url(
                    expected);

            suppliedBytes =
                DecodeBase64Url(
                    supplied.Trim());
        }
        catch (FormatException)
        {
            return false;
        }

        return
            expectedBytes.Length ==
                suppliedBytes.Length &&
            CryptographicOperations.FixedTimeEquals(
                expectedBytes,
                suppliedBytes);
    }

    private async Task<byte[]>
        ResolveSecretAsync(
            CancellationToken cancellationToken)
    {
        var reference =
            _configuration[
                SecretReferenceConfigurationKey];

        if (
            string.IsNullOrWhiteSpace(
                reference) ||
            !reference.Trim().StartsWith(
                "secretref:",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Microsoft Graph change-notification client-state secret reference is not configured.");
        }

        var secret =
            await _secretResolver.ResolveAsync(
                reference.Trim(),
                cancellationToken);

        var bytes =
            Encoding.UTF8.GetBytes(
                secret);

        if (bytes.Length < MinimumSecretBytes)
        {
            throw new InvalidOperationException(
                "Microsoft Graph change-notification client-state secret is too short.");
        }

        return bytes;
    }

    private static string ComputeMac(
        byte[] secret,
        string value)
    {
        using var hmac =
            new HMACSHA256(
                secret);

        return EncodeBase64Url(
            hmac.ComputeHash(
                Encoding.UTF8.GetBytes(
                    value)));
    }

    private static string EncodeBase64Url(
        byte[] value) =>
        Convert.ToBase64String(
                value)
            .TrimEnd('=')
            .Replace(
                '+',
                '-')
            .Replace(
                '/',
                '_');

    private static byte[] DecodeBase64Url(
        string value)
    {
        var normalized =
            value
                .Replace(
                    '-',
                    '+')
                .Replace(
                    '_',
                    '/');

        normalized +=
            (normalized.Length % 4) switch
            {
                0 =>
                    string.Empty,

                2 =>
                    "==",

                3 =>
                    "=",

                _ =>
                    throw new FormatException(
                        "Invalid base64url value.")
            };

        return Convert.FromBase64String(
            normalized);
    }

    private static void ValidateIdentifiers(
        Guid targetOrganizationId,
        Guid connectionId,
        Guid connectionVersionId)
    {
        if (
            targetOrganizationId ==
                Guid.Empty ||
            connectionId ==
                Guid.Empty ||
            connectionVersionId ==
                Guid.Empty)
        {
            throw new InvalidOperationException(
                "Microsoft Graph notification route identity is invalid.");
        }
    }
}

public sealed record
    ComplianceEntraChangeNotificationQueueResult(
        int Received,
        int Queued,
        int Duplicates,
        int Ignored,
        int Lifecycle = 0);

public sealed class
    ComplianceEntraChangeNotificationQueueTenantService
{
    private static readonly
        JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web)
            {
                PropertyNameCaseInsensitive =
                    true
            };

    private readonly
        ComplianceMicrosoftConnectionTenantService
        _connections;

    private readonly
        ComplianceMicrosoftGraphSubscriptionStateTenantService
        _subscriptionStates;

    public ComplianceEntraChangeNotificationQueueTenantService(
        ComplianceMicrosoftConnectionTenantService connections,
        ComplianceMicrosoftGraphSubscriptionStateTenantService
            subscriptionStates)
    {
        _connections =
            connections ??
            throw new ArgumentNullException(
                nameof(connections));

        _subscriptionStates =
            subscriptionStates ??
            throw new ArgumentNullException(
                nameof(subscriptionStates));
    }

    public async Task<
        ComplianceEntraChangeNotificationQueueResult>
        QueueAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            IReadOnlyList<
                ComplianceMicrosoftGraphChangeNotification>
                notifications,
            DateTime receivedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            notifications);

        var configured =
            await LoadConfiguredEntraSourceAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        if (
            configured.ConnectionId !=
                connectionId ||
            configured.ConnectionVersionId !=
                connectionVersionId)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status409Conflict,
                "compliance.entra.event.connection_not_current",
                "Microsoft Graph notification route does not match the configured Entra Connection Version.");
        }

        var connection =
            await _connections.ResolveAsync(
                db,
                targetOrganizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        var received =
            0;

        var queued =
            0;

        var duplicates =
            0;

        var ignored =
            0;

        var lifecycle =
            0;

        foreach (
            var notification
            in notifications)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            received++;

            if (
                ComplianceMicrosoftGraphChangeNotificationRules
                    .IsLifecycleNotification(
                        notification.LifecycleEvent))
            {
                if (
                    !string.IsNullOrWhiteSpace(
                        notification.TenantId) &&
                    !string.Equals(
                        notification.TenantId.Trim(),
                        connection.DirectoryTenantId
                            .ToString(
                                "D"),
                        StringComparison.OrdinalIgnoreCase))
                {
                    ignored++;
                    continue;
                }

                var lifecycleResult =
                    await _subscriptionStates
                        .ApplyLifecycleAsync(
                            db,
                            targetOrganizationId,
                            connection.SourceAuthorityKey,
                            notification,
                            receivedAtUtc,
                            cancellationToken);

                if (!lifecycleResult.Handled)
                {
                    ignored++;
                    continue;
                }

                lifecycle++;

                if (lifecycleResult.RecoveryQueued)
                {
                    queued++;
                }

                continue;
            }

            if (
                !ComplianceMicrosoftGraphChangeNotificationRules
                    .IsSupportedChangeType(
                        notification.ChangeType) ||
                !ComplianceMicrosoftGraphChangeNotificationRules
                    .TryResolveScope(
                        notification.Resource,
                        out var scopeKey) ||
                string.IsNullOrWhiteSpace(
                    notification.SubscriptionId))
            {
                ignored++;
                continue;
            }

            if (
                notification.SubscriptionId.Trim().Length >
                    ComplianceMicrosoftGraphChangeNotificationRules
                        .MaximumNotificationTextLength ||
                (
                    notification.Id?.Length ??
                    0
                ) >
                    ComplianceMicrosoftGraphChangeNotificationRules
                        .MaximumNotificationTextLength ||
                (
                    notification.Resource?.Length ??
                    0
                ) >
                    ComplianceMicrosoftGraphChangeNotificationRules
                        .MaximumNotificationTextLength)
            {
                ignored++;
                continue;
            }

            if (
                !string.IsNullOrWhiteSpace(
                    notification.TenantId) &&
                !string.Equals(
                    notification.TenantId.Trim(),
                    connection.DirectoryTenantId
                        .ToString(
                            "D"),
                    StringComparison.OrdinalIgnoreCase))
            {
                ignored++;
                continue;
            }

            var idempotencyKey =
                ComplianceMicrosoftGraphChangeNotificationRules
                    .BuildEventIdempotencyKey(
                        scopeKey,
                        notification.SubscriptionId,
                        notification.Id,
                        notification.Resource!,
                        notification.ChangeType!,
                        notification.TenantId);

            var existing =
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                connection.SourceAuthorityKey &&
                            value.IdempotencyKey ==
                                idempotencyKey,
                        cancellationToken);

            if (existing)
            {
                duplicates++;
                continue;
            }

            var run =
                new ComplianceSourceSyncRun
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        connection.SourceAuthorityKey,

                    ScopeKey =
                        scopeKey,

                    Mode =
                        ComplianceOperationsSyncModes
                            .Event,

                    Status =
                        ComplianceOperationsSyncRunStatuses
                            .Pending,

                    IdempotencyKey =
                        idempotencyKey,

                    ConnectionId =
                        connectionId,

                    ConnectionVersionId =
                        connectionVersionId,

                    /*
                     * Webhook-triggered synchronization is a system
                     * operation. Do not manufacture a user, provider,
                     * access path, designation, or external grant.
                     */
                    RequestedByUserId =
                        null,

                    ActorOrganizationId =
                        null,

                    AccessPath =
                        null,

                    Designation =
                        null,

                    AccessGrantId =
                        null,

                    StartedAtUtc =
                        receivedAtUtc
                };

            db.Set<ComplianceSourceSyncRun>()
                .Add(
                    run);

            try
            {
                await db.SaveChangesAsync(
                    cancellationToken);

                queued++;
            }
            catch (DbUpdateException exception)
                when (
                    IsUniqueConstraintViolation(
                        exception))
            {
                db.ChangeTracker.Clear();

                var wonByAnotherReceiver =
                    await db
                        .Set<ComplianceSourceSyncRun>()
                        .AsNoTracking()
                        .AnyAsync(
                            value =>
                                value.TargetOrganizationId ==
                                    targetOrganizationId &&
                                value.SourceKey ==
                                    ComplianceOperationsSourceKeys
                                        .Entra &&
                                value.SourceAuthorityKey ==
                                    connection.SourceAuthorityKey &&
                                value.IdempotencyKey ==
                                    idempotencyKey,
                            cancellationToken);

                if (!wonByAnotherReceiver)
                {
                    throw;
                }

                duplicates++;
            }
        }

        return new(
            received,
            queued,
            duplicates,
            ignored,
            lifecycle);
    }

    private static async Task<
        ComplianceDataSourceRule>
        LoadConfiguredEntraSourceAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            CancellationToken cancellationToken)
    {
        var persisted =
            await db
                .Set<ComplianceOperationsSettingsSection>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SectionKey ==
                            ComplianceOperationsSettingsSectionKeys
                                .DataSources,
                    cancellationToken);

        var json =
            persisted?.ConfigurationJson ??
            ComplianceOperationsSettingsDefaults
                .GetConfigurationJson(
                    ComplianceOperationsSettingsSectionKeys
                        .DataSources);

        ComplianceDataSourcesConfiguration?
            configuration;

        try
        {
            configuration =
                JsonSerializer.Deserialize<
                    ComplianceDataSourcesConfiguration>(
                        json,
                        JsonOptions);
        }
        catch (JsonException)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.entra.event.data_sources_invalid",
                "Compliance Operations Data Sources configuration is invalid.");
        }

        var source =
            configuration?
                .Sources
                .SingleOrDefault(
                    value =>
                        string.Equals(
                            value.SourceKey,
                            ComplianceOperationsSourceKeys
                                .Entra,
                            StringComparison.Ordinal));

        if (
            source is null ||
            !source.ConnectionId.HasValue ||
            !source.ConnectionVersionId.HasValue)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status409Conflict,
                "compliance.entra.event.source_not_configured",
                "Entra is not configured for Compliance Operations event ingestion.");
        }

        return source;
    }

    private static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        Exception? current =
            exception;

        while (current is not null)
        {
            if (
                current is
                    PostgresException postgres &&
                string.Equals(
                    postgres.SqlState,
                    PostgresErrorCodes.UniqueViolation,
                    StringComparison.Ordinal))
            {
                return true;
            }

            current =
                current.InnerException;
        }

        return false;
    }
}

public sealed class
    ComplianceEntraEventSyncTenantService
{
    private const int MaximumRunsPerTenantSweep =
        20;

    private readonly
        ComplianceMicrosoftConnectionTenantService
        _connections;

    private readonly
        ComplianceEntraUsersCollector
        _users;

    private readonly
        ComplianceEntraGroupsCollector
        _groups;

    private readonly ILogger<
        ComplianceEntraEventSyncTenantService>
        _logger;

    public ComplianceEntraEventSyncTenantService(
        ComplianceMicrosoftConnectionTenantService connections,
        ComplianceEntraUsersCollector users,
        ComplianceEntraGroupsCollector groups,
        ILogger<
            ComplianceEntraEventSyncTenantService>
            logger)
    {
        _connections =
            connections ??
            throw new ArgumentNullException(
                nameof(connections));

        _users =
            users ??
            throw new ArgumentNullException(
                nameof(users));

        _groups =
            groups ??
            throw new ArgumentNullException(
                nameof(groups));

        _logger =
            logger ??
            throw new ArgumentNullException(
                nameof(logger));
    }

    public async Task<int> ProcessTenantAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        var runIds =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.Mode ==
                            ComplianceOperationsSyncModes
                                .Event &&
                        value.Status ==
                            ComplianceOperationsSyncRunStatuses
                                .Pending)
                .OrderBy(
                    value =>
                        value.StartedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .Select(
                    value =>
                        value.Id)
                .Take(
                    MaximumRunsPerTenantSweep)
                .ToArrayAsync(
                    cancellationToken);

        var processed =
            0;

        foreach (var runId in runIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            db.ChangeTracker.Clear();

            var run =
                await db
                    .Set<ComplianceSourceSyncRun>()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                runId &&
                            value.TargetOrganizationId ==
                                targetOrganizationId,
                        cancellationToken);

            if (
                run is null ||
                run.Status !=
                    ComplianceOperationsSyncRunStatuses
                        .Pending ||
                run.Mode !=
                    ComplianceOperationsSyncModes
                        .Event)
            {
                continue;
            }

            run.Status =
                ComplianceOperationsSyncRunStatuses
                    .Running;

            run.StartedAtUtc =
                DateTime.UtcNow;

            run.CompletedAtUtc =
                null;

            run.FailureCode =
                null;

            run.FailureSummary =
                null;

            run.ConcurrencyToken =
                Guid.NewGuid();

            try
            {
                await db.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                continue;
            }

            processed++;

            await ExecuteClaimedRunAsync(
                db,
                run,
                cancellationToken);
        }

        return processed;
    }

    private async Task ExecuteClaimedRunAsync(
        TenantDbContext db,
        ComplianceSourceSyncRun run,
        CancellationToken cancellationToken)
    {
        var ingestion =
            new ComplianceOperationsInventoryIngestionTenantService(
                db);

        try
        {
            if (
                !run.ConnectionId.HasValue ||
                !run.ConnectionVersionId.HasValue)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status409Conflict,
                    "compliance.entra.event.connection_missing",
                    "Queued Entra event does not retain its Connection Version.");
            }

            var connection =
                await _connections.ResolveAsync(
                    db,
                    run.TargetOrganizationId,
                    run.ConnectionId.Value,
                    run.ConnectionVersionId.Value,
                    cancellationToken);

            if (
                !string.Equals(
                    run.SourceAuthorityKey,
                    connection.SourceAuthorityKey,
                    StringComparison.Ordinal))
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status409Conflict,
                    "compliance.entra.event.authority_changed",
                    "Queued Entra event no longer matches the configured source authority.");
            }

            IComplianceMicrosoftInventoryCollector
                collector =
                    run.ScopeKey switch
                    {
                        ComplianceOperationsSyncScopes
                            .Users =>
                                _users,

                        ComplianceOperationsSyncScopes
                            .Groups =>
                                _groups,

                        _ =>
                            throw new ComplianceMicrosoftRuntimeException(
                                StatusCodes.Status422UnprocessableEntity,
                                "compliance.entra.event.scope_invalid",
                                "Queued Entra event scope is invalid.")
                    };

            var cursor =
                await db
                    .Set<ComplianceSourceSyncCursor>()
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.TargetOrganizationId ==
                                run.TargetOrganizationId &&
                            value.SourceKey ==
                                run.SourceKey &&
                            value.SourceAuthorityKey ==
                                run.SourceAuthorityKey &&
                            value.ScopeKey ==
                                run.ScopeKey,
                        cancellationToken);

            if (
                cursor is not null &&
                (
                    cursor.ConnectionId !=
                        connection.ConnectionId ||
                    cursor.ConnectionVersionId !=
                        connection.ConnectionVersionId
                ))
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status409Conflict,
                    "compliance.entra.event.cursor_connection_changed",
                    "Queued Entra event cursor belongs to another Connection Version. Scheduled Full reconciliation will repair the source.");
            }

            /*
             * STEP240DI2A_EVENT_SYSTEM_EXECUTION
             *
             * A Microsoft Graph notification is not a user action.
             * The existing collector execution context remains empty of
             * user/delegated actor metadata.
             */
            var execution =
                new ComplianceMicrosoftExecutionContext(
                    run.TargetOrganizationId,
                    RequestedByUserId:
                        null,
                    ActorOrganizationId:
                        null,
                    AccessPath:
                        null,
                    Designation:
                        null,
                    AccessGrantId:
                        null);

            var sink =
                new EventObservationSink(
                    ingestion,
                    run,
                    connection);

            var result =
                await collector.CollectAsync(
                    new ComplianceMicrosoftCollectorContext(
                        connection,
                        execution,
                        ComplianceOperationsSyncModes
                            .Event,
                        cursor?.CursorKind,
                        cursor?.CursorValue,
                        run.Id,
                        sink),
                    cancellationToken);

            var hasCursorKind =
                !string.IsNullOrWhiteSpace(
                    result.CursorKind);

            var hasCursorValue =
                !string.IsNullOrWhiteSpace(
                    result.CursorValue);

            if (hasCursorKind != hasCursorValue)
            {
                throw new ComplianceMicrosoftRuntimeException(
                    StatusCodes.Status502BadGateway,
                    "compliance.entra.event.cursor_invalid",
                    "Entra event collector returned an incomplete delta cursor.");
            }

            await ingestion.CompleteSyncRunAsync(
                new CompleteComplianceSourceSyncRunCommand(
                    run.TargetOrganizationId,
                    run.Id,
                    result.CursorKind,
                    result.CursorValue),
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var code =
                exception is
                    ComplianceMicrosoftRuntimeException
                    runtime
                    ? runtime.Code
                    : "compliance.entra.event.processing_failed";

            try
            {
                await ingestion.FailSyncRunAsync(
                    new FailComplianceSourceSyncRunCommand(
                        run.TargetOrganizationId,
                        run.Id,
                        code,
                        "Microsoft Graph event-triggered Entra delta synchronization failed."),
                    CancellationToken.None);
            }
            catch (Exception failurePersistenceException)
            {
                _logger.LogError(
                    "Failed to persist Entra event synchronization failure. Organization={OrganizationId}, FailureType={FailureType}.",
                    run.TargetOrganizationId,
                    failurePersistenceException
                        .GetType()
                        .Name);
            }

            _logger.LogWarning(
                "Entra event-triggered synchronization failed. Organization={OrganizationId}, Scope={ScopeKey}, FailureCode={FailureCode}.",
                run.TargetOrganizationId,
                run.ScopeKey,
                code);
        }
    }

    private sealed class EventObservationSink
        : IComplianceMicrosoftObservationSink
    {
        private readonly
            ComplianceOperationsInventoryIngestionTenantService
            _ingestion;

        private readonly ComplianceSourceSyncRun
            _run;

        private readonly
            ComplianceMicrosoftResolvedConnection
            _connection;

        public EventObservationSink(
            ComplianceOperationsInventoryIngestionTenantService ingestion,
            ComplianceSourceSyncRun run,
            ComplianceMicrosoftResolvedConnection connection)
        {
            _ingestion =
                ingestion;

            _run =
                run;

            _connection =
                connection;
        }

        public async Task AcceptAsync(
            ComplianceMicrosoftObservationEnvelope observation,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(
                observation);

            await _ingestion.AcceptObservationAsync(
                new AcceptComplianceSourceObservationCommand(
                    _run.TargetOrganizationId,
                    _run.SourceKey,
                    _run.SourceAuthorityKey,
                    observation.ObjectKind,
                    observation.SourceObjectId,
                    observation.IdempotencyKey,
                    observation.NormalizedPayloadJson,
                    observation.TechnicalMetadataJson,
                    SourceEventId:
                        observation.SourceEventId ??
                        _run.IdempotencyKey,
                    SourceVersion:
                        observation.SourceVersion,
                    ConnectionId:
                        _connection.ConnectionId,
                    ConnectionVersionId:
                        _connection.ConnectionVersionId,
                    SyncRunId:
                        _run.Id,
                    SourceModifiedAtUtc:
                        observation.SourceModifiedAtUtc,
                    ObservedAtUtc:
                        observation.ObservedAtUtc,
                    IsDeleted:
                        observation.IsDeleted),
                cancellationToken);
        }
    }
}

public sealed class
    ComplianceEntraEventSyncHostedService
    : BackgroundService
{
    public static readonly TimeSpan InitialDelay =
        TimeSpan.FromSeconds(
            30);

    public static readonly TimeSpan PollInterval =
        TimeSpan.FromSeconds(
            15);

    private readonly IServiceScopeFactory
        _scopeFactory;

    private readonly ILogger<
        ComplianceEntraEventSyncHostedService>
        _logger;

    public ComplianceEntraEventSyncHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<
            ComplianceEntraEventSyncHostedService>
            logger)
    {
        _scopeFactory =
            scopeFactory ??
            throw new ArgumentNullException(
                nameof(scopeFactory));

        _logger =
            logger ??
            throw new ArgumentNullException(
                nameof(logger));
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(
                InitialDelay,
                stoppingToken);
        }
        catch (OperationCanceledException)
            when (
                stoppingToken
                    .IsCancellationRequested)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope =
                    _scopeFactory.CreateScope();

                var controlPlane =
                    scope.ServiceProvider
                        .GetRequiredService<
                            ArtyDbContext>();

                var resolver =
                    scope.ServiceProvider
                        .GetRequiredService<
                            TenantDbContextResolver>();

                var processor =
                    scope.ServiceProvider
                        .GetRequiredService<
                            ComplianceEntraEventSyncTenantService>();

                var organizationIds =
                    await controlPlane
                        .OrganizationAuthorityStates
                        .AsNoTracking()
                        .Join(
                            controlPlane
                                .Organizations
                                .AsNoTracking(),
                            authority =>
                                authority.OrganizationId,
                            organization =>
                                organization.Id,
                            (
                                authority,
                                organization
                            ) =>
                                new
                                {
                                    authority.OrganizationId,
                                    organization.IsActive
                                })
                        .Where(
                            value =>
                                value.IsActive)
                        .OrderBy(
                            value =>
                                value.OrganizationId)
                        .Select(
                            value =>
                                value.OrganizationId)
                        .ToArrayAsync(
                            stoppingToken);

                foreach (
                    var organizationId
                    in organizationIds)
                {
                    stoppingToken
                        .ThrowIfCancellationRequested();

                    try
                    {
                        await using var tenantDb =
                            await resolver
                                .CreateForTrustedMaintenanceAsync(
                                    organizationId,
                                    stoppingToken);

                        _ =
                            await processor
                                .ProcessTenantAsync(
                                    tenantDb,
                                    organizationId,
                                    stoppingToken);
                    }
                    catch (OperationCanceledException)
                        when (
                            stoppingToken
                                .IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception exception)
                    {
                        _logger.LogWarning(
                            "Entra event worker skipped Organization {OrganizationId}. FailureType={FailureType}.",
                            organizationId,
                            exception.GetType().Name);
                    }
                }
            }
            catch (OperationCanceledException)
                when (
                    stoppingToken
                        .IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    "Entra event worker sweep failed. FailureType={FailureType}.",
                    exception.GetType().Name);
            }

            try
            {
                await Task.Delay(
                    PollInterval,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (
                    stoppingToken
                        .IsCancellationRequested)
            {
                break;
            }
        }
    }
}