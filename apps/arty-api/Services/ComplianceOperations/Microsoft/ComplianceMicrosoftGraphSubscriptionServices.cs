using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Arty.Api.Services.ComplianceOperations.Microsoft;

public static class
    ComplianceMicrosoftGraphSubscriptionStates
{
    public const string Active =
        "Active";

    public const string ReauthorizationRequired =
        "ReauthorizationRequired";

    public const string Removed =
        "Removed";

    public const string Failed =
        "Failed";
}

public static class
    ComplianceMicrosoftGraphSubscriptionRules
{
    public const string CursorKind =
        "MicrosoftGraphSubscriptionV1";

    public const string ChangeType =
        "updated,deleted";

    public const string ReauthorizationRequiredLifecycle =
        "reauthorizationRequired";

    public const string SubscriptionRemovedLifecycle =
        "subscriptionRemoved";

    public const string MissedLifecycle =
        "missed";

    /*
     * Microsoft Graph currently permits user/group directory
     * subscriptions for up to 41,760 minutes (<29 days).
     * Keep a two-day safety margin.
     */
    public static readonly TimeSpan DesiredLifetime =
        TimeSpan.FromDays(
            27);

    public static readonly TimeSpan RenewalLeadTime =
        TimeSpan.FromDays(
            2);

    /*
     * Longer than the bounded Graph HTTP operation so another API
     * instance cannot duplicate a subscription while one worker is
     * still provisioning or renewing it.
     */
    public static readonly TimeSpan LeaseDuration =
        TimeSpan.FromMinutes(
            10);

    public static string CursorScope(
        string scopeKey)
    {
        if (
            scopeKey is not
                ComplianceOperationsSyncScopes.Users and not
                ComplianceOperationsSyncScopes.Groups)
        {
            throw new InvalidOperationException(
                "Microsoft Graph event subscription scope is invalid.");
        }

        return
            $"Events.Subscription.{scopeKey}";
    }

    public static string ResourceForScope(
        string scopeKey) =>
        scopeKey switch
        {
            ComplianceOperationsSyncScopes.Users =>
                "users",

            ComplianceOperationsSyncScopes.Groups =>
                "groups",

            _ =>
                throw new InvalidOperationException(
                    "Microsoft Graph event subscription scope is invalid.")
        };

    public static bool IsKnownLifecycleEvent(
        string? lifecycleEvent) =>
        lifecycleEvent is not null &&
        (
            string.Equals(
                lifecycleEvent,
                ReauthorizationRequiredLifecycle,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                lifecycleEvent,
                SubscriptionRemovedLifecycle,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                lifecycleEvent,
                MissedLifecycle,
                StringComparison.OrdinalIgnoreCase)
        );

    public static TimeSpan FailureRetryDelay(
        int consecutiveFailures) =>
        consecutiveFailures switch
        {
            <= 1 =>
                TimeSpan.FromMinutes(
                    5),

            2 =>
                TimeSpan.FromMinutes(
                    15),

            3 =>
                TimeSpan.FromHours(
                    1),

            _ =>
                TimeSpan.FromHours(
                    4)
        };

    public static string Fingerprint(
        string value)
    {
        ArgumentNullException.ThrowIfNull(
            value);

        return
            Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            value)))
                .ToLowerInvariant();
    }

    public static string LifecycleRecoveryIdempotencyKey(
        string scopeKey,
        string providerSubscriptionId,
        string lifecycleEvent,
        string? notificationId,
        DateTimeOffset? providerExpiration)
    {
        var identity =
            string.Join(
                "\n",
                scopeKey,
                providerSubscriptionId,
                lifecycleEvent,
                notificationId ??
                    string.Empty,
                providerExpiration?
                    .UtcDateTime
                    .Ticks
                    .ToString() ??
                    string.Empty);

        return
            $"event-recovery:{scopeKey.ToLowerInvariant()}:" +
            Fingerprint(
                identity);
    }
}

public sealed record
    ComplianceMicrosoftGraphSubscriptionState(
        string ScopeKey,
        string Resource,
        Guid ConnectionId,
        Guid ConnectionVersionId,
        string SourceAuthorityKey,
        string State,
        string? ProviderSubscriptionId,
        DateTime? ExpirationAtUtc,
        string CallbackAuthorityFingerprint,
        string ClientStateFingerprint,
        string? LastLifecycleEvent = null,
        DateTime? LastLifecycleEventAtUtc = null,
        int ConsecutiveFailures = 0,
        DateTime? NextAttemptAtUtc = null,
        string? LastFailureCode = null,
        Guid? LeaseToken = null,
        DateTime? LeaseExpiresAtUtc = null);

public sealed record
    ComplianceMicrosoftGraphSubscriptionLease(
        Guid LeaseToken,
        ComplianceMicrosoftGraphSubscriptionState State);

public sealed record
    ComplianceMicrosoftGraphLifecycleResult(
        bool Handled,
        bool RecoveryQueued);

public sealed class
    ComplianceMicrosoftGraphSubscriptionStateTenantService
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new(JsonSerializerDefaults.Web)
            {
                PropertyNameCaseInsensitive =
                    true
            };

    public async Task<
        ComplianceMicrosoftGraphSubscriptionState?>
        LoadAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceAuthorityKey,
            string scopeKey,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        var row =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ScopeKey ==
                            ComplianceMicrosoftGraphSubscriptionRules
                                .CursorScope(
                                    scopeKey),
                    cancellationToken);

        if (row is null)
        {
            return null;
        }

        RequireCursorKind(
            row);

        return Deserialize(
            row.CursorValue);
    }

    public async Task<
        ComplianceMicrosoftGraphSubscriptionLease?>
        TryAcquireLeaseAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceAuthorityKey,
            string scopeKey,
            ComplianceMicrosoftGraphSubscriptionState baseline,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            baseline);

        var cursorScope =
            ComplianceMicrosoftGraphSubscriptionRules
                .CursorScope(
                    scopeKey);

        var row =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ScopeKey ==
                            cursorScope,
                    cancellationToken);

        ComplianceMicrosoftGraphSubscriptionState
            current;

        if (row is null)
        {
            current =
                baseline;

            row =
                new ComplianceSourceSyncCursor
                {
                    TargetOrganizationId =
                        targetOrganizationId,

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        sourceAuthorityKey,

                    ScopeKey =
                        cursorScope,

                    CursorKind =
                        ComplianceMicrosoftGraphSubscriptionRules
                            .CursorKind,

                    CursorValue =
                        "{}",

                    CursorFingerprint =
                        ComplianceMicrosoftGraphSubscriptionRules
                            .Fingerprint(
                                "{}"),

                    ConnectionId =
                        baseline.ConnectionId,

                    ConnectionVersionId =
                        baseline.ConnectionVersionId,

                    UpdatedAtUtc =
                        nowUtc,

                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            db.Set<ComplianceSourceSyncCursor>()
                .Add(
                    row);
        }
        else
        {
            RequireCursorKind(
                row);

            current =
                Deserialize(
                    row.CursorValue);
        }

        if (
            current.LeaseExpiresAtUtc.HasValue &&
            current.LeaseExpiresAtUtc.Value >
                nowUtc)
        {
            return null;
        }

        var leaseToken =
            Guid.NewGuid();

        var leased =
            current with
            {
                LeaseToken =
                    leaseToken,

                LeaseExpiresAtUtc =
                    nowUtc.Add(
                        ComplianceMicrosoftGraphSubscriptionRules
                            .LeaseDuration)
            };

        Apply(
            row,
            leased,
            nowUtc);

        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return null;
        }
        catch (DbUpdateException exception)
            when (
                IsUniqueConstraintViolation(
                    exception))
        {
            db.ChangeTracker.Clear();
            return null;
        }

        return new(
            leaseToken,
            leased);
    }

    public async Task<bool>
        CompleteLeaseAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceAuthorityKey,
            string scopeKey,
            Guid leaseToken,
            ComplianceMicrosoftGraphSubscriptionState completedState,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            db.ChangeTracker.Clear();

            var row =
                await RequireRowAsync(
                    db,
                    targetOrganizationId,
                    sourceAuthorityKey,
                    scopeKey,
                    cancellationToken);

            var current =
                Deserialize(
                    row.CursorValue);

            if (
                current.LeaseToken !=
                    leaseToken)
            {
                return false;
            }

            var completed =
                completedState with
                {
                    ConsecutiveFailures =
                        0,

                    NextAttemptAtUtc =
                        null,

                    LastFailureCode =
                        null,

                    LeaseToken =
                        null,

                    LeaseExpiresAtUtc =
                        null
                };

            Apply(
                row,
                completed,
                nowUtc);

            try
            {
                await db.SaveChangesAsync(
                    cancellationToken);

                return true;
            }
            catch (DbUpdateConcurrencyException)
                when (
                    attempt == 0)
            {
            }
        }

        return false;
    }

    public async Task
        FailLeaseAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceAuthorityKey,
            string scopeKey,
            Guid leaseToken,
            string failureCode,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            db.ChangeTracker.Clear();

            var row =
                await RequireRowAsync(
                    db,
                    targetOrganizationId,
                    sourceAuthorityKey,
                    scopeKey,
                    cancellationToken);

            var current =
                Deserialize(
                    row.CursorValue);

            if (
                current.LeaseToken !=
                    leaseToken)
            {
                return;
            }

            var failures =
                Math.Max(
                    0,
                    current.ConsecutiveFailures) +
                1;

            var failed =
                current with
                {
                    State =
                        ComplianceMicrosoftGraphSubscriptionStates
                            .Failed,

                    ConsecutiveFailures =
                        failures,

                    NextAttemptAtUtc =
                        nowUtc.Add(
                            ComplianceMicrosoftGraphSubscriptionRules
                                .FailureRetryDelay(
                                    failures)),

                    LastFailureCode =
                        string.IsNullOrWhiteSpace(
                            failureCode)
                            ? "compliance.entra.subscription.failed"
                            : failureCode.Trim(),

                    LeaseToken =
                        null,

                    LeaseExpiresAtUtc =
                        null
                };

            Apply(
                row,
                failed,
                nowUtc);

            try
            {
                await db.SaveChangesAsync(
                    cancellationToken);

                return;
            }
            catch (DbUpdateConcurrencyException)
                when (
                    attempt == 0)
            {
            }
        }
    }

    public async Task<
        ComplianceMicrosoftGraphLifecycleResult>
        ApplyLifecycleAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceAuthorityKey,
            ComplianceMicrosoftGraphChangeNotification
                notification,
            DateTime receivedAtUtc,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            notification);

        if (
            !ComplianceMicrosoftGraphSubscriptionRules
                .IsKnownLifecycleEvent(
                    notification.LifecycleEvent) ||
            string.IsNullOrWhiteSpace(
                notification.SubscriptionId))
        {
            return new(
                false,
                false);
        }

        for (
            var attempt = 0;
            attempt < 2;
            attempt++)
        {
            db.ChangeTracker.Clear();

            var rows =
                await db
                    .Set<ComplianceSourceSyncCursor>()
                    .Where(
                        value =>
                            value.TargetOrganizationId ==
                                targetOrganizationId &&
                            value.SourceKey ==
                                ComplianceOperationsSourceKeys
                                    .Entra &&
                            value.SourceAuthorityKey ==
                                sourceAuthorityKey &&
                            value.CursorKind ==
                                ComplianceMicrosoftGraphSubscriptionRules
                                    .CursorKind)
                    .ToArrayAsync(
                        cancellationToken);

            ComplianceSourceSyncCursor?
                matchedRow =
                    null;

            ComplianceMicrosoftGraphSubscriptionState?
                matchedState =
                    null;

            foreach (var row in rows)
            {
                var state =
                    Deserialize(
                        row.CursorValue);

                if (
                    string.Equals(
                        state.ProviderSubscriptionId,
                        notification.SubscriptionId.Trim(),
                        StringComparison.Ordinal))
                {
                    matchedRow =
                        row;

                    matchedState =
                        state;

                    break;
                }
            }

            if (
                matchedRow is null ||
                matchedState is null)
            {
                return new(
                    false,
                    false);
            }

            var lifecycle =
                notification.LifecycleEvent!
                    .Trim();

            var providerExpiration =
                notification
                    .SubscriptionExpirationDateTime?
                    .UtcDateTime;

            var next =
                matchedState with
                {
                    ExpirationAtUtc =
                        providerExpiration ??
                        matchedState.ExpirationAtUtc,

                    LastLifecycleEvent =
                        lifecycle,

                    LastLifecycleEventAtUtc =
                        receivedAtUtc
                };

            var queueRecovery =
                false;

            if (
                string.Equals(
                    lifecycle,
                    ComplianceMicrosoftGraphSubscriptionRules
                        .ReauthorizationRequiredLifecycle,
                    StringComparison.OrdinalIgnoreCase))
            {
                next =
                    next with
                    {
                        State =
                            ComplianceMicrosoftGraphSubscriptionStates
                                .ReauthorizationRequired,

                        NextAttemptAtUtc =
                            receivedAtUtc
                    };
            }
            else if (
                string.Equals(
                    lifecycle,
                    ComplianceMicrosoftGraphSubscriptionRules
                        .SubscriptionRemovedLifecycle,
                    StringComparison.OrdinalIgnoreCase))
            {
                next =
                    next with
                    {
                        State =
                            ComplianceMicrosoftGraphSubscriptionStates
                                .Removed,

                        ExpirationAtUtc =
                            receivedAtUtc,

                        NextAttemptAtUtc =
                            receivedAtUtc
                    };

                queueRecovery =
                    true;
            }
            else if (
                string.Equals(
                    lifecycle,
                    ComplianceMicrosoftGraphSubscriptionRules
                        .MissedLifecycle,
                    StringComparison.OrdinalIgnoreCase))
            {
                /*
                 * Keep the subscription itself Active and immediately
                 * run an authoritative delta recovery from Arty's last
                 * durable delta cursor.
                 */
                queueRecovery =
                    true;
            }

            Apply(
                matchedRow,
                next,
                receivedAtUtc);

            try
            {
                await db.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
                when (
                    attempt == 0)
            {
                continue;
            }

            var recoveryQueued =
                queueRecovery &&
                await QueueRecoveryAsync(
                    db,
                    next,
                    lifecycle,
                    notification.Id,
                    notification.SubscriptionExpirationDateTime,
                    receivedAtUtc,
                    cancellationToken);

            return new(
                true,
                recoveryQueued);
        }

        return new(
            false,
            false);
    }

    public async Task<bool>
        QueueRecoveryAsync(
            TenantDbContext db,
            ComplianceMicrosoftGraphSubscriptionState state,
            string reason,
            string? notificationId,
            DateTimeOffset? providerExpiration,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        var idempotencyKey =
            ComplianceMicrosoftGraphSubscriptionRules
                .LifecycleRecoveryIdempotencyKey(
                    state.ScopeKey,
                    state.ProviderSubscriptionId ??
                        "unknown",
                    reason,
                    notificationId,
                    providerExpiration);


        var alreadyQueued =
            await db
                .Set<ComplianceSourceSyncRun>()
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            state.SourceAuthorityKey &&
                        value.IdempotencyKey ==
                            idempotencyKey,
                    cancellationToken);

        if (alreadyQueued)
        {
            return false;
        }

        db.Set<ComplianceSourceSyncRun>()
            .Add(
                new ComplianceSourceSyncRun
                {
                    TargetOrganizationId =
                        await ResolveTargetOrganizationIdAsync(
                            db,
                            state,
                            cancellationToken),

                    SourceKey =
                        ComplianceOperationsSourceKeys
                            .Entra,

                    SourceAuthorityKey =
                        state.SourceAuthorityKey,

                    ScopeKey =
                        state.ScopeKey,

                    Mode =
                        ComplianceOperationsSyncModes
                            .Event,

                    Status =
                        ComplianceOperationsSyncRunStatuses
                            .Pending,

                    IdempotencyKey =
                        idempotencyKey,

                    ConnectionId =
                        state.ConnectionId,

                    ConnectionVersionId =
                        state.ConnectionVersionId,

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
                        nowUtc
                });

        try
        {
            await db.SaveChangesAsync(
                cancellationToken);

            return true;
        }
        catch (DbUpdateException exception)
            when (
                IsUniqueConstraintViolation(
                    exception))
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static async Task<Guid>
        ResolveTargetOrganizationIdAsync(
            TenantDbContext db,
            ComplianceMicrosoftGraphSubscriptionState state,
            CancellationToken cancellationToken)
    {
        var target =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            state.SourceAuthorityKey &&
                        value.ScopeKey ==
                            ComplianceMicrosoftGraphSubscriptionRules
                                .CursorScope(
                                    state.ScopeKey))
                .Select(
                    value =>
                        value.TargetOrganizationId)
                .SingleAsync(
                    cancellationToken);

        return target;
    }

    private static async Task<
        ComplianceSourceSyncCursor>
        RequireRowAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            string sourceAuthorityKey,
            string scopeKey,
            CancellationToken cancellationToken)
    {
        var row =
            await db
                .Set<ComplianceSourceSyncCursor>()
                .SingleOrDefaultAsync(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.SourceKey ==
                            ComplianceOperationsSourceKeys
                                .Entra &&
                        value.SourceAuthorityKey ==
                            sourceAuthorityKey &&
                        value.ScopeKey ==
                            ComplianceMicrosoftGraphSubscriptionRules
                                .CursorScope(
                                    scopeKey),
                    cancellationToken);

        if (row is null)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status409Conflict,
                "compliance.entra.subscription.state_missing",
                "Microsoft Graph subscription state was not found.");
        }

        RequireCursorKind(
            row);

        return row;
    }

    private static void Apply(
        ComplianceSourceSyncCursor row,
        ComplianceMicrosoftGraphSubscriptionState state,
        DateTime nowUtc)
    {
        var json =
            JsonSerializer.Serialize(
                state,
                JsonOptions);

        row.ConnectionId =
            state.ConnectionId;

        row.ConnectionVersionId =
            state.ConnectionVersionId;

        row.CursorKind =
            ComplianceMicrosoftGraphSubscriptionRules
                .CursorKind;

        row.CursorValue =
            json;

        row.CursorFingerprint =
            ComplianceMicrosoftGraphSubscriptionRules
                .Fingerprint(
                    json);

        row.UpdatedAtUtc =
            nowUtc;

        row.ConcurrencyToken =
            Guid.NewGuid();
    }

    private static
        ComplianceMicrosoftGraphSubscriptionState
        Deserialize(
            string value)
    {
        try
        {
            var state =
                JsonSerializer.Deserialize<
                    ComplianceMicrosoftGraphSubscriptionState>(
                        value,
                        JsonOptions);

            if (state is null)
            {
                throw new JsonException();
            }

            return state;
        }
        catch (JsonException)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.entra.subscription.state_invalid",
                "Persisted Microsoft Graph subscription state is invalid.");
        }
    }

    private static void RequireCursorKind(
        ComplianceSourceSyncCursor row)
    {
        if (
            !string.Equals(
                row.CursorKind,
                ComplianceMicrosoftGraphSubscriptionRules
                    .CursorKind,
                StringComparison.Ordinal))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status409Conflict,
                "compliance.entra.subscription.cursor_collision",
                "Reserved Microsoft Graph subscription cursor scope contains another cursor kind.");
        }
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
    ComplianceMicrosoftGraphCallbackUriAuthority
{
    public const string PublicBaseUrlConfigurationKey =
        "ComplianceOperations:MicrosoftGraphChangeNotifications:PublicBaseUrl";

    private readonly IConfiguration
        _configuration;

    private readonly
        ComplianceMicrosoftGraphChangeNotificationSecurity
        _security;

    public ComplianceMicrosoftGraphCallbackUriAuthority(
        IConfiguration configuration,
        ComplianceMicrosoftGraphChangeNotificationSecurity security)
    {
        _configuration =
            configuration ??
            throw new ArgumentNullException(
                nameof(configuration));

        _security =
            security ??
            throw new ArgumentNullException(
                nameof(security));
    }

    public async Task<Uri> BuildAsync(
        Guid targetOrganizationId,
        Guid connectionId,
        Guid connectionVersionId,
        CancellationToken cancellationToken = default)
    {
        var configured =
            _configuration[
                PublicBaseUrlConfigurationKey];

        if (
            string.IsNullOrWhiteSpace(
                configured) ||
            !Uri.TryCreate(
                configured.Trim(),
                UriKind.Absolute,
                out var publicBase) ||
            !string.Equals(
                publicBase.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(
                publicBase.Host) ||
            !string.IsNullOrEmpty(
                publicBase.UserInfo) ||
            !string.IsNullOrEmpty(
                publicBase.Query) ||
            !string.IsNullOrEmpty(
                publicBase.Fragment))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.entra.subscription.public_base_url_invalid",
                "Microsoft Graph notification public base URL must be an absolute HTTPS URL without credentials, query, or fragment.");
        }

        var signature =
            await _security.CreateRouteSignatureAsync(
                targetOrganizationId,
                connectionId,
                connectionVersionId,
                cancellationToken);

        var builder =
            new UriBuilder(
                publicBase);

        var basePath =
            builder.Path
                .TrimEnd('/');

        builder.Path =
            $"{basePath}/api/compliance-operations/events/microsoft-graph/{targetOrganizationId:D}/{connectionId:D}/{connectionVersionId:D}";

        builder.Query =
            "routeSignature=" +
            Uri.EscapeDataString(
                signature);

        return builder.Uri;
    }
}

public sealed record
    ComplianceMicrosoftGraphProviderSubscription(
        string Id,
        string Resource,
        string ChangeType,
        DateTime ExpirationAtUtc,
        string NotificationUrl);

public sealed class
    ComplianceMicrosoftGraphSubscriptionApiClient
{
    private const string HttpClientName =
        "ComplianceMicrosoftGraphSubscriptions";

    private const int MaximumAttempts =
        3;

    private readonly IHttpClientFactory
        _httpClientFactory;

    private readonly
        IComplianceMicrosoftAccessTokenProvider
        _tokenProvider;

    public ComplianceMicrosoftGraphSubscriptionApiClient(
        IHttpClientFactory httpClientFactory,
        IComplianceMicrosoftAccessTokenProvider tokenProvider)
    {
        _httpClientFactory =
            httpClientFactory ??
            throw new ArgumentNullException(
                nameof(httpClientFactory));

        _tokenProvider =
            tokenProvider ??
            throw new ArgumentNullException(
                nameof(tokenProvider));
    }

    public async Task<
        IReadOnlyList<
            ComplianceMicrosoftGraphProviderSubscription>>
        ListAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            CancellationToken cancellationToken = default)
    {
        var accessToken =
            await GetAccessTokenAsync(
                connection,
                requiredPermissions,
                execution,
                cancellationToken);

        var subscriptions =
            new List<
                ComplianceMicrosoftGraphProviderSubscription>();

        Uri? current =
            GraphUri(
                connection,
                "/v1.0/subscriptions");

        for (
            var page = 0;
            current is not null &&
            page < 10;
            page++)
        {
            var json =
                await SendJsonAsync(
                    connection,
                    current,
                    HttpMethod.Get,
                    accessToken,
                    null,
                    HttpStatusCode.OK,
                    cancellationToken);

            using var document =
                JsonDocument.Parse(
                    json);

            if (
                document.RootElement
                    .TryGetProperty(
                        "value",
                        out var values) &&
                values.ValueKind ==
                    JsonValueKind.Array)
            {
                foreach (var value in values.EnumerateArray())
                {
                    subscriptions.Add(
                        ParseSubscription(
                            value));
                }
            }

            current =
                ReadNextLink(
                    connection,
                    document.RootElement);
        }

        return subscriptions;
    }

    public async Task<
        ComplianceMicrosoftGraphProviderSubscription>
        CreateAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            string resource,
            Uri callbackUri,
            string clientState,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        var accessToken =
            await GetAccessTokenAsync(
                connection,
                requiredPermissions,
                execution,
                cancellationToken);

        var expiration =
            nowUtc.Add(
                ComplianceMicrosoftGraphSubscriptionRules
                    .DesiredLifetime);

        var payload =
            JsonSerializer.Serialize(
                new
                {
                    changeType =
                        ComplianceMicrosoftGraphSubscriptionRules
                            .ChangeType,

                    notificationUrl =
                        callbackUri.AbsoluteUri,

                    lifecycleNotificationUrl =
                        callbackUri.AbsoluteUri,

                    resource,

                    expirationDateTime =
                        expiration,

                    clientState,

                    latestSupportedTlsVersion =
                        "v1_2"
                });

        var json =
            await SendJsonAsync(
                connection,
                GraphUri(
                    connection,
                    "/v1.0/subscriptions"),
                HttpMethod.Post,
                accessToken,
                payload,
                HttpStatusCode.Created,
                cancellationToken);

        using var document =
            JsonDocument.Parse(
                json);

        return ParseSubscription(
            document.RootElement);
    }

    public async Task<
        ComplianceMicrosoftGraphProviderSubscription>
        RenewAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            string providerSubscriptionId,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(
                providerSubscriptionId))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status422UnprocessableEntity,
                "compliance.entra.subscription.identity_required",
                "Microsoft Graph subscription identifier is required.");
        }

        var accessToken =
            await GetAccessTokenAsync(
                connection,
                requiredPermissions,
                execution,
                cancellationToken);

        /*
         * One PATCH both renews and reauthorizes. Do not send a
         * separate /reauthorize request in the same renewal window.
         */
        var payload =
            JsonSerializer.Serialize(
                new
                {
                    expirationDateTime =
                        nowUtc.Add(
                            ComplianceMicrosoftGraphSubscriptionRules
                                .DesiredLifetime)
                });

        var json =
            await SendJsonAsync(
                connection,
                GraphUri(
                    connection,
                    "/v1.0/subscriptions/" +
                    Uri.EscapeDataString(
                        providerSubscriptionId.Trim())),
                HttpMethod.Patch,
                accessToken,
                payload,
                HttpStatusCode.OK,
                cancellationToken);

        using var document =
            JsonDocument.Parse(
                json);

        return ParseSubscription(
            document.RootElement);
    }

    private async Task<string>
        GetAccessTokenAsync(
            ComplianceMicrosoftResolvedConnection connection,
            IReadOnlyCollection<string> requiredPermissions,
            ComplianceMicrosoftExecutionContext execution,
            CancellationToken cancellationToken) =>
        await _tokenProvider.GetAccessTokenAsync(
            new ComplianceMicrosoftTokenRequest(
                connection,
                requiredPermissions,
                execution),
            cancellationToken);

    private async Task<string> SendJsonAsync(
        ComplianceMicrosoftResolvedConnection connection,
        Uri uri,
        HttpMethod method,
        string accessToken,
        string? payload,
        HttpStatusCode expectedStatus,
        CancellationToken cancellationToken)
    {
        RequireGraphUri(
            connection,
            uri);

        var client =
            _httpClientFactory.CreateClient(
                HttpClientName);

        for (
            var attempt = 1;
            attempt <= MaximumAttempts;
            attempt++)
        {
            using var request =
                new HttpRequestMessage(
                    method,
                    uri);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    accessToken);

            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));

            if (payload is not null)
            {
                request.Content =
                    new StringContent(
                        payload,
                        Encoding.UTF8,
                        "application/json");
            }

            HttpResponseMessage response;

            try
            {
                response =
                    await client.SendAsync(
                        request,
                        HttpCompletionOption
                            .ResponseHeadersRead,
                        cancellationToken);
            }
            catch (HttpRequestException exception)
                when (
                    attempt <
                        MaximumAttempts)
            {
                _ = exception;

                await Task.Delay(
                    TimeSpan.FromMilliseconds(
                        250 *
                        Math.Pow(
                            2,
                            attempt - 1)),
                    cancellationToken);

                continue;
            }

            using (response)
            {
                if (
                    response.StatusCode ==
                        expectedStatus)
                {
                    return
                        await response.Content
                            .ReadAsStringAsync(
                                cancellationToken);
                }

                if (
                    IsTransient(
                        response.StatusCode) &&
                    attempt <
                        MaximumAttempts)
                {
                    await Task.Delay(
                        RetryDelay(
                            response,
                            attempt),
                        cancellationToken);

                    continue;
                }

                throw new ComplianceMicrosoftRuntimeException(
                    (int)response.StatusCode,
                    $"compliance.entra.subscription.graph_{(int)response.StatusCode}",
                    "Microsoft Graph subscription operation failed.");
            }
        }

        throw new ComplianceMicrosoftRuntimeException(
            StatusCodes.Status502BadGateway,
            "compliance.entra.subscription.graph_retry_exhausted",
            "Microsoft Graph subscription operation exhausted its retry budget.");
    }

    private static Uri GraphUri(
        ComplianceMicrosoftResolvedConnection connection,
        string relativePath)
    {
        if (
            string.IsNullOrWhiteSpace(
                relativePath) ||
            !relativePath.StartsWith(
                "/v1.0/",
                StringComparison.Ordinal))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.entra.subscription.graph_path_invalid",
                "Microsoft Graph subscription API path is invalid.");
        }

        var uri =
            new Uri(
                connection.GraphRoot
                    .AbsoluteUri
                    .TrimEnd('/') +
                relativePath,
                UriKind.Absolute);

        RequireGraphUri(
            connection,
            uri);

        return uri;
    }

    private static void RequireGraphUri(
        ComplianceMicrosoftResolvedConnection connection,
        Uri uri)
    {
        if (
            !string.Equals(
                uri.Scheme,
                Uri.UriSchemeHttps,
                StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(
                uri.Host,
                connection.GraphRoot.Host,
                StringComparison.OrdinalIgnoreCase) ||
            !connection.ApprovedHosts.Contains(
                uri.Host,
                StringComparer.OrdinalIgnoreCase))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.entra.subscription.graph_host_invalid",
                "Microsoft Graph subscription URI is outside the approved Artimation Connection host boundary.");
        }
    }

    private static
        ComplianceMicrosoftGraphProviderSubscription
        ParseSubscription(
            JsonElement value)
    {
        var id =
            RequiredString(
                value,
                "id");

        var resource =
            RequiredString(
                value,
                "resource");

        var changeType =
            RequiredString(
                value,
                "changeType");

        var notificationUrl =
            RequiredString(
                value,
                "notificationUrl");

        var expirationText =
            RequiredString(
                value,
                "expirationDateTime");

        if (
            !DateTimeOffset.TryParse(
                expirationText,
                out var expiration))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.entra.subscription.expiration_invalid",
                "Microsoft Graph returned an invalid subscription expiration.");
        }

        return new(
            id,
            resource,
            changeType,
            expiration.UtcDateTime,
            notificationUrl);
    }

    private static string RequiredString(
        JsonElement element,
        string propertyName)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind !=
                JsonValueKind.String ||
            string.IsNullOrWhiteSpace(
                property.GetString()))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.entra.subscription.response_invalid",
                "Microsoft Graph returned an incomplete subscription response.");
        }

        return property.GetString()!;
    }

    private static Uri? ReadNextLink(
        ComplianceMicrosoftResolvedConnection connection,
        JsonElement root)
    {
        if (
            !root.TryGetProperty(
                "@odata.nextLink",
                out var value) ||
            value.ValueKind !=
                JsonValueKind.String ||
            string.IsNullOrWhiteSpace(
                value.GetString()))
        {
            return null;
        }

        if (
            !Uri.TryCreate(
                value.GetString(),
                UriKind.Absolute,
                out var next))
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status502BadGateway,
                "compliance.entra.subscription.next_link_invalid",
                "Microsoft Graph returned an invalid subscription continuation link.");
        }

        RequireGraphUri(
            connection,
            next);

        return next;
    }

    private static bool IsTransient(
        HttpStatusCode statusCode) =>
        statusCode ==
            HttpStatusCode.TooManyRequests ||
        statusCode ==
            HttpStatusCode.RequestTimeout ||
        statusCode ==
            HttpStatusCode.InternalServerError ||
        statusCode ==
            HttpStatusCode.BadGateway ||
        statusCode ==
            HttpStatusCode.ServiceUnavailable ||
        statusCode ==
            HttpStatusCode.GatewayTimeout;

    private static TimeSpan RetryDelay(
        HttpResponseMessage response,
        int attempt)
    {
        TimeSpan delay;

        if (
            response.Headers.RetryAfter?.Delta
                is TimeSpan delta)
        {
            delay =
                delta;
        }
        else if (
            response.Headers.RetryAfter?.Date
                is DateTimeOffset date)
        {
            delay =
                date -
                DateTimeOffset.UtcNow;
        }
        else
        {
            delay =
                TimeSpan.FromMilliseconds(
                    250 *
                    Math.Pow(
                        2,
                        attempt - 1));
        }

        if (delay < TimeSpan.Zero)
        {
            delay =
                TimeSpan.Zero;
        }

        if (
            delay >
                TimeSpan.FromSeconds(
                    5))
        {
            delay =
                TimeSpan.FromSeconds(
                    5);
        }

        return delay;
    }
}

public sealed record
    ComplianceMicrosoftGraphSubscriptionMaintenanceResult(
        bool Configured,
        int ScopeCount,
        int CreatedOrAdopted,
        int Renewed,
        int Unchanged,
        int ConcurrentSkips,
        int Failures);

public sealed class
    ComplianceMicrosoftGraphSubscriptionTenantService
{
    private static readonly JsonSerializerOptions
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
        ComplianceMicrosoftGraphCallbackUriAuthority
        _callbackAuthority;

    private readonly
        ComplianceMicrosoftGraphChangeNotificationSecurity
        _security;

    private readonly
        ComplianceMicrosoftGraphSubscriptionApiClient
        _api;

    private readonly
        ComplianceMicrosoftGraphSubscriptionStateTenantService
        _states;

    private readonly ComplianceEntraUsersCollector
        _users;

    private readonly ComplianceEntraGroupsCollector
        _groups;

    private readonly ILogger<
        ComplianceMicrosoftGraphSubscriptionTenantService>
        _logger;

    public ComplianceMicrosoftGraphSubscriptionTenantService(
        ComplianceMicrosoftConnectionTenantService connections,
        ComplianceMicrosoftGraphCallbackUriAuthority callbackAuthority,
        ComplianceMicrosoftGraphChangeNotificationSecurity security,
        ComplianceMicrosoftGraphSubscriptionApiClient api,
        ComplianceMicrosoftGraphSubscriptionStateTenantService states,
        ComplianceEntraUsersCollector users,
        ComplianceEntraGroupsCollector groups,
        ILogger<
            ComplianceMicrosoftGraphSubscriptionTenantService>
            logger)
    {
        _connections =
            connections;

        _callbackAuthority =
            callbackAuthority;

        _security =
            security;

        _api =
            api;

        _states =
            states;

        _users =
            users;

        _groups =
            groups;

        _logger =
            logger;
    }

    public async Task<
        ComplianceMicrosoftGraphSubscriptionMaintenanceResult>
        MaintainAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        var source =
            await LoadConfiguredEntraSourceAsync(
                db,
                targetOrganizationId,
                cancellationToken);

        if (source is null)
        {
            return new(
                false,
                0,
                0,
                0,
                0,
                0,
                0);
        }

        var connection =
            await _connections.ResolveAsync(
                db,
                targetOrganizationId,
                source.ConnectionId!.Value,
                source.ConnectionVersionId!.Value,
                cancellationToken);

        var callback =
            await _callbackAuthority.BuildAsync(
                targetOrganizationId,
                connection.ConnectionId,
                connection.ConnectionVersionId,
                cancellationToken);

        var clientState =
            await _security.CreateClientStateAsync(
                targetOrganizationId,
                connection.ConnectionId,
                connection.ConnectionVersionId,
                cancellationToken);

        if (clientState.Length > 128)
        {
            throw new ComplianceMicrosoftRuntimeException(
                StatusCodes.Status500InternalServerError,
                "compliance.entra.subscription.client_state_invalid",
                "Generated Microsoft Graph clientState exceeds the supported length.");
        }

        var callbackFingerprint =
            ComplianceMicrosoftGraphSubscriptionRules
                .Fingerprint(
                    callback.AbsoluteUri);

        var clientStateFingerprint =
            ComplianceMicrosoftGraphSubscriptionRules
                .Fingerprint(
                    clientState);

        var execution =
            new ComplianceMicrosoftExecutionContext(
                targetOrganizationId,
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

        var descriptors =
            new[]
            {
                new SubscriptionDescriptor(
                    ComplianceOperationsSyncScopes
                        .Users,
                    ComplianceMicrosoftGraphSubscriptionRules
                        .ResourceForScope(
                            ComplianceOperationsSyncScopes
                                .Users),
                    _users.RequiredPermissions),

                new SubscriptionDescriptor(
                    ComplianceOperationsSyncScopes
                        .Groups,
                    ComplianceMicrosoftGraphSubscriptionRules
                        .ResourceForScope(
                            ComplianceOperationsSyncScopes
                                .Groups),
                    _groups.RequiredPermissions)
            };

        var createdOrAdopted =
            0;

        var renewed =
            0;

        var unchanged =
            0;

        var concurrentSkips =
            0;

        var failures =
            0;

        foreach (var descriptor in descriptors)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            var state =
                await _states.LoadAsync(
                    db,
                    targetOrganizationId,
                    connection.SourceAuthorityKey,
                    descriptor.ScopeKey,
                    cancellationToken);

            if (
                !RequiresAction(
                    state,
                    connection,
                    callbackFingerprint,
                    clientStateFingerprint,
                    nowUtc))
            {
                unchanged++;
                continue;
            }

            var baseline =
                state ??
                new ComplianceMicrosoftGraphSubscriptionState(
                    descriptor.ScopeKey,
                    descriptor.Resource,
                    connection.ConnectionId,
                    connection.ConnectionVersionId,
                    connection.SourceAuthorityKey,
                    ComplianceMicrosoftGraphSubscriptionStates
                        .Failed,
                    null,
                    null,
                    callbackFingerprint,
                    clientStateFingerprint);

            var lease =
                await _states.TryAcquireLeaseAsync(
                    db,
                    targetOrganizationId,
                    connection.SourceAuthorityKey,
                    descriptor.ScopeKey,
                    baseline,
                    nowUtc,
                    cancellationToken);

            if (lease is null)
            {
                concurrentSkips++;
                continue;
            }

            try
            {
                var current =
                    lease.State;

                var createRequired =
                    RequiresCreate(
                        current,
                        connection,
                        callbackFingerprint,
                        clientStateFingerprint,
                        nowUtc);

                ComplianceMicrosoftGraphProviderSubscription
                    provider;

                var created =
                    false;

                if (createRequired)
                {
                    provider =
                        await FindExistingOrCreateAsync(
                            connection,
                            descriptor,
                            execution,
                            callback,
                            clientState,
                            nowUtc,
                            cancellationToken);

                    created =
                        true;
                }
                else
                {
                    try
                    {
                        provider =
                            await _api.RenewAsync(
                                connection,
                                descriptor.RequiredPermissions,
                                execution,
                                current.ProviderSubscriptionId!,
                                nowUtc,
                                cancellationToken);
                    }
                    catch (
                        ComplianceMicrosoftRuntimeException exception)
                        when (
                            exception.StatusCode ==
                                StatusCodes.Status404NotFound)
                    {
                        provider =
                            await FindExistingOrCreateAsync(
                                connection,
                                descriptor,
                                execution,
                                callback,
                                clientState,
                                nowUtc,
                                cancellationToken);

                        created =
                            true;
                    }
                }

                var completed =
                    current with
                    {
                        ScopeKey =
                            descriptor.ScopeKey,

                        Resource =
                            descriptor.Resource,

                        ConnectionId =
                            connection.ConnectionId,

                        ConnectionVersionId =
                            connection.ConnectionVersionId,

                        SourceAuthorityKey =
                            connection.SourceAuthorityKey,

                        State =
                            ComplianceMicrosoftGraphSubscriptionStates
                                .Active,

                        ProviderSubscriptionId =
                            provider.Id,

                        ExpirationAtUtc =
                            provider.ExpirationAtUtc,

                        CallbackAuthorityFingerprint =
                            callbackFingerprint,

                        ClientStateFingerprint =
                            clientStateFingerprint
                    };

                var committed =
                    await _states.CompleteLeaseAsync(
                        db,
                        targetOrganizationId,
                        connection.SourceAuthorityKey,
                        descriptor.ScopeKey,
                        lease.LeaseToken,
                        completed,
                        nowUtc,
                        cancellationToken);

                if (!committed)
                {
                    concurrentSkips++;
                    continue;
                }

                if (created)
                {
                    createdOrAdopted++;
                }
                else
                {
                    renewed++;
                }

                if (
                    state is not null &&
                    state.ExpirationAtUtc.HasValue &&
                    state.ExpirationAtUtc.Value <=
                        nowUtc &&
                    state.State !=
                        ComplianceMicrosoftGraphSubscriptionStates
                            .Removed)
                {
                    _ =
                        await _states.QueueRecoveryAsync(
                            db,
                            completed,
                            "expired-recreated",
                            notificationId:
                                state.ProviderSubscriptionId,
                            providerExpiration:
                                state.ExpirationAtUtc.Value,
                            nowUtc,
                            cancellationToken);
                }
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
                failures++;

                var failureCode =
                    exception is
                        ComplianceMicrosoftRuntimeException
                        runtime
                        ? runtime.Code
                        : "compliance.entra.subscription.maintenance_failed";

                try
                {
                    await _states.FailLeaseAsync(
                        db,
                        targetOrganizationId,
                        connection.SourceAuthorityKey,
                        descriptor.ScopeKey,
                        lease.LeaseToken,
                        failureCode,
                        nowUtc,
                        CancellationToken.None);
                }
                catch (Exception persistenceException)
                {
                    _logger.LogError(
                        "Failed to persist Microsoft Graph subscription maintenance failure. Organization={OrganizationId}, Scope={ScopeKey}, FailureType={FailureType}.",
                        targetOrganizationId,
                        descriptor.ScopeKey,
                        persistenceException
                            .GetType()
                            .Name);
                }

                _logger.LogWarning(
                    "Microsoft Graph subscription maintenance failed. Organization={OrganizationId}, Scope={ScopeKey}, FailureCode={FailureCode}.",
                    targetOrganizationId,
                    descriptor.ScopeKey,
                    failureCode);
            }
        }

        return new(
            true,
            descriptors.Length,
            createdOrAdopted,
            renewed,
            unchanged,
            concurrentSkips,
            failures);
    }

    private async Task<
        ComplianceMicrosoftGraphProviderSubscription>
        FindExistingOrCreateAsync(
            ComplianceMicrosoftResolvedConnection connection,
            SubscriptionDescriptor descriptor,
            ComplianceMicrosoftExecutionContext execution,
            Uri callback,
            string clientState,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        /*
         * Crash recovery: if Graph accepted a subscription but Arty
         * crashed before persisting the provider ID, adopt the matching
         * provider subscription instead of creating a duplicate.
         */
        var existing =
            (
                await _api.ListAsync(
                    connection,
                    descriptor.RequiredPermissions,
                    execution,
                    cancellationToken)
            )
            .Where(
                value =>
                    string.Equals(
                        value.Resource,
                        descriptor.Resource,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        value.NotificationUrl,
                        callback.AbsoluteUri,
                        StringComparison.Ordinal) &&
                    value.ExpirationAtUtc >
                        nowUtc.AddMinutes(
                            45))
            .OrderByDescending(
                value =>
                    value.ExpirationAtUtc)
            .FirstOrDefault();

        if (existing is not null)
        {
            return existing;
        }

        return
            await _api.CreateAsync(
                connection,
                descriptor.RequiredPermissions,
                execution,
                descriptor.Resource,
                callback,
                clientState,
                nowUtc,
                cancellationToken);
    }

    private static bool RequiresAction(
        ComplianceMicrosoftGraphSubscriptionState? state,
        ComplianceMicrosoftResolvedConnection connection,
        string callbackFingerprint,
        string clientStateFingerprint,
        DateTime nowUtc)
    {
        if (state is null)
        {
            return true;
        }

        if (
            state.NextAttemptAtUtc.HasValue &&
            state.NextAttemptAtUtc.Value >
                nowUtc)
        {
            return false;
        }

        if (
            state.ConnectionId !=
                connection.ConnectionId ||
            state.ConnectionVersionId !=
                connection.ConnectionVersionId ||
            !string.Equals(
                state.SourceAuthorityKey,
                connection.SourceAuthorityKey,
                StringComparison.Ordinal) ||
            !string.Equals(
                state.CallbackAuthorityFingerprint,
                callbackFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                state.ClientStateFingerprint,
                clientStateFingerprint,
                StringComparison.Ordinal))
        {
            return true;
        }

        if (
            state.State is
                ComplianceMicrosoftGraphSubscriptionStates
                    .ReauthorizationRequired or
                ComplianceMicrosoftGraphSubscriptionStates
                    .Removed or
                ComplianceMicrosoftGraphSubscriptionStates
                    .Failed)
        {
            return true;
        }

        return
            !state.ExpirationAtUtc.HasValue ||
            state.ExpirationAtUtc.Value <=
                nowUtc.Add(
                    ComplianceMicrosoftGraphSubscriptionRules
                        .RenewalLeadTime);
    }

    private static bool RequiresCreate(
        ComplianceMicrosoftGraphSubscriptionState state,
        ComplianceMicrosoftResolvedConnection connection,
        string callbackFingerprint,
        string clientStateFingerprint,
        DateTime nowUtc) =>
        string.IsNullOrWhiteSpace(
            state.ProviderSubscriptionId) ||
        state.State ==
            ComplianceMicrosoftGraphSubscriptionStates
                .Removed ||
        state.ConnectionId !=
            connection.ConnectionId ||
        state.ConnectionVersionId !=
            connection.ConnectionVersionId ||
        !string.Equals(
            state.SourceAuthorityKey,
            connection.SourceAuthorityKey,
            StringComparison.Ordinal) ||
        !string.Equals(
            state.CallbackAuthorityFingerprint,
            callbackFingerprint,
            StringComparison.Ordinal) ||
        !string.Equals(
            state.ClientStateFingerprint,
            clientStateFingerprint,
            StringComparison.Ordinal) ||
        !state.ExpirationAtUtc.HasValue ||
        state.ExpirationAtUtc.Value <=
            nowUtc;

    private static async Task<
        ComplianceDataSourceRule?>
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
                "compliance.entra.subscription.data_sources_invalid",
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
            return null;
        }

        return source;
    }

    private sealed record SubscriptionDescriptor(
        string ScopeKey,
        string Resource,
        IReadOnlyCollection<string> RequiredPermissions);
}

public sealed class
    ComplianceMicrosoftGraphSubscriptionHostedService
    : BackgroundService
{
    public static readonly TimeSpan InitialDelay =
        TimeSpan.FromMinutes(
            1);

    public static readonly TimeSpan PollInterval =
        TimeSpan.FromMinutes(
            15);

    private readonly IServiceScopeFactory
        _scopeFactory;

    private readonly ILogger<
        ComplianceMicrosoftGraphSubscriptionHostedService>
        _logger;

    public ComplianceMicrosoftGraphSubscriptionHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<
            ComplianceMicrosoftGraphSubscriptionHostedService>
            logger)
    {
        _scopeFactory =
            scopeFactory;

        _logger =
            logger;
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

                var manager =
                    scope.ServiceProvider
                        .GetRequiredService<
                            ComplianceMicrosoftGraphSubscriptionTenantService>();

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

                        var result =
                            await manager.MaintainAsync(
                                tenantDb,
                                organizationId,
                                DateTime.UtcNow,
                                stoppingToken);

                        if (
                            result.Configured &&
                            (
                                result.CreatedOrAdopted > 0 ||
                                result.Renewed > 0 ||
                                result.Failures > 0
                            ))
                        {
                            _logger.LogInformation(
                                "Microsoft Graph subscription maintenance completed. Organization={OrganizationId}, CreatedOrAdopted={CreatedOrAdopted}, Renewed={Renewed}, Failures={Failures}.",
                                organizationId,
                                result.CreatedOrAdopted,
                                result.Renewed,
                                result.Failures);
                        }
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
                            "Microsoft Graph subscription maintenance skipped Organization {OrganizationId}. FailureType={FailureType}.",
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
                    "Microsoft Graph subscription maintenance sweep failed. FailureType={FailureType}.",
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