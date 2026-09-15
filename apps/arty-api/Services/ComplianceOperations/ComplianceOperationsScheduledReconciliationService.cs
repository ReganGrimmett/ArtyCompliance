using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Arty.Api.Services.ComplianceOperations;

public static class
    ComplianceOperationsScheduledReconciliationStates
{
    public const string Succeeded =
        "Succeeded";

    public const string Replayed =
        "Replayed";

    public const string SkippedConcurrent =
        "SkippedConcurrent";

    public const string Failed =
        "Failed";
}

public static class
    ComplianceOperationsScheduledReconciliationRules
{
    public static readonly TimeSpan SchedulerBucket =
        TimeSpan.FromMinutes(
            5);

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

    public static bool ShouldAttempt(
        ComplianceOperationsSourceHealthResult health,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(
            health);

        var now =
            NormalizeUtc(
                nowUtc);

        if (
            !health.IsConfigured ||
            string.Equals(
                health.Status,
                ComplianceOperationsSourceHealthStatuses
                    .Syncing,
                StringComparison.Ordinal))
        {
            return false;
        }

        /*
         * Failure recovery intentionally does not wait for the normal
         * reconciliation cadence. A failed authoritative snapshot gets
         * a bounded retry backoff while successful snapshots retain the
         * target-configured cadence.
         */
        if (
            string.Equals(
                health.Status,
                ComplianceOperationsSourceHealthStatuses
                    .Failed,
                StringComparison.Ordinal))
        {
            if (!health.LastFailureAtUtc.HasValue)
            {
                return true;
            }

            return
                health.LastFailureAtUtc.Value
                    .Add(
                        FailureRetryDelay(
                            health.ConsecutiveFailures)) <=
                now;
        }

        return health.IsReconciliationDue;
    }

    public static string ScheduledIdempotencyKey(
        string sourceKey,
        DateTime nowUtc)
    {
        var canonicalSource =
            ComplianceOperationsSourceSyncDispatcherTenantService
                .NormalizeSourceKey(
                    sourceKey);

        var now =
            NormalizeUtc(
                nowUtc);

        var bucketTicks =
            now.Ticks -
            (
                now.Ticks %
                SchedulerBucket.Ticks
            );

        var bucket =
            new DateTime(
                bucketTicks,
                DateTimeKind.Utc);

        /*
         * Same source + same five-minute scheduler bucket produces
         * the same key on every API instance. A failed attempt can
         * retry in the next bucket because failed sync-run keys are
         * intentionally non-replayable.
         */
        return
            $"scheduled:{canonicalSource.ToLowerInvariant()}:{bucket:yyyyMMddHHmm}";
    }

    public static bool IsExpectedConcurrencyConflict(
        ComplianceMicrosoftRuntimeException exception)
    {
        ArgumentNullException.ThrowIfNull(
            exception);

        if (exception.StatusCode != 409)
        {
            return false;
        }

        return
            exception.Code.EndsWith(
                ".sync.concurrent_start",
                StringComparison.Ordinal) ||
            exception.Code.EndsWith(
                ".sync.idempotency_in_progress_or_terminal",
                StringComparison.Ordinal);
    }

    private static DateTime NormalizeUtc(
        DateTime value) =>
        value.Kind == DateTimeKind.Utc
            ? value
            : value.ToUniversalTime();
}

public sealed record
    ComplianceOperationsScheduledReconciliationSourceResult(
        Guid OrganizationId,
        string SourceKey,
        string State,
        string RequestedMode,
        string? EffectiveMode,
        int RunCount,
        int ReplayCount,
        string? FailureCode,
        string? FailureSummary);

public sealed record
    ComplianceOperationsScheduledReconciliationTenantFailure(
        Guid OrganizationId,
        string FailureCode,
        string FailureSummary);

public sealed record
    ComplianceOperationsScheduledReconciliationSweepResult(
        DateTime StartedAtUtc,
        DateTime CompletedAtUtc,
        int OrganizationCount,
        int SourceAttemptCount,
        int SourceSucceededCount,
        int SourceReplayCount,
        int SourceConcurrentSkipCount,
        int SourceFailureCount,
        IReadOnlyList<
            ComplianceOperationsScheduledReconciliationSourceResult>
            Sources,
        IReadOnlyList<
            ComplianceOperationsScheduledReconciliationTenantFailure>
            TenantFailures);

public sealed class
    ComplianceOperationsScheduledReconciliationSweepService
{
    private readonly ArtyDbContext
        _controlPlane;

    private readonly TenantDbContextResolver
        _tenantResolver;

    private readonly
        ComplianceOperationsSourceHealthTenantService
        _health;

    private readonly
        ComplianceOperationsSourceSyncDispatcherTenantService
        _dispatcher;

    private readonly ILogger<
        ComplianceOperationsScheduledReconciliationSweepService>
        _logger;

    public ComplianceOperationsScheduledReconciliationSweepService(
        ArtyDbContext controlPlane,
        TenantDbContextResolver tenantResolver,
        ComplianceOperationsSourceHealthTenantService health,
        ComplianceOperationsSourceSyncDispatcherTenantService dispatcher,
        ILogger<
            ComplianceOperationsScheduledReconciliationSweepService>
            logger)
    {
        _controlPlane =
            controlPlane ??
            throw new ArgumentNullException(
                nameof(controlPlane));

        _tenantResolver =
            tenantResolver ??
            throw new ArgumentNullException(
                nameof(tenantResolver));

        _health =
            health ??
            throw new ArgumentNullException(
                nameof(health));

        _dispatcher =
            dispatcher ??
            throw new ArgumentNullException(
                nameof(dispatcher));

        _logger =
            logger ??
            throw new ArgumentNullException(
                nameof(logger));
    }

    public async Task<
        ComplianceOperationsScheduledReconciliationSweepResult>
        ExecuteAsync(
            DateTime nowUtc,
            CancellationToken cancellationToken = default)
    {
        var startedAtUtc =
            NormalizeUtc(
                nowUtc);

        /*
         * Trusted system execution enumerates only active Organizations
         * that already have canonical authority state. The tenant
         * resolver below uses ResolveExistingAsync and therefore cannot
         * bootstrap legacy authority as a scheduler side effect.
         */
        var organizationIds =
            await _controlPlane
                .OrganizationAuthorityStates
                .AsNoTracking()
                .Join(
                    _controlPlane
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
                    cancellationToken);

        var sourceResults =
            new List<
                ComplianceOperationsScheduledReconciliationSourceResult>();

        var tenantFailures =
            new List<
                ComplianceOperationsScheduledReconciliationTenantFailure>();

        foreach (
            var organizationId
            in organizationIds)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            try
            {
                await using var tenantDb =
                    await _tenantResolver
                        .CreateForTrustedMaintenanceAsync(
                            organizationId,
                            cancellationToken);

                var health =
                    await _health.EvaluateAsync(
                        tenantDb,
                        organizationId,
                        startedAtUtc,
                        cancellationToken);

                foreach (
                    var sourceHealth
                    in health)
                {
                    cancellationToken
                        .ThrowIfCancellationRequested();

                    if (
                        !ComplianceOperationsScheduledReconciliationRules
                            .ShouldAttempt(
                                sourceHealth,
                                startedAtUtc))
                    {
                        continue;
                    }

                    sourceResults.Add(
                        await ExecuteSourceAsync(
                            tenantDb,
                            organizationId,
                            sourceHealth.SourceKey,
                            startedAtUtc,
                            cancellationToken));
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
                /*
                 * Do not log database connection strings, credentials,
                 * Graph payloads, or arbitrary exception messages from
                 * external providers at this orchestration boundary.
                 */
                var failureType =
                    exception.GetType().Name;

                tenantFailures.Add(
                    new(
                        organizationId,
                        failureType,
                        "Scheduled reconciliation could not open or evaluate the authoritative Organization data context."));

                _logger.LogWarning(
                    "Compliance Operations scheduled reconciliation skipped Organization {OrganizationId}. FailureType={FailureType}.",
                    organizationId,
                    failureType);
            }
        }

        var completedAtUtc =
            DateTime.UtcNow;

        return new(
            startedAtUtc,
            completedAtUtc,
            organizationIds.Length,
            sourceResults.Count,
            sourceResults.Count(
                value =>
                    string.Equals(
                        value.State,
                        ComplianceOperationsScheduledReconciliationStates
                            .Succeeded,
                        StringComparison.Ordinal)),
            sourceResults.Count(
                value =>
                    string.Equals(
                        value.State,
                        ComplianceOperationsScheduledReconciliationStates
                            .Replayed,
                        StringComparison.Ordinal)),
            sourceResults.Count(
                value =>
                    string.Equals(
                        value.State,
                        ComplianceOperationsScheduledReconciliationStates
                            .SkippedConcurrent,
                        StringComparison.Ordinal)),
            sourceResults.Count(
                value =>
                    string.Equals(
                        value.State,
                        ComplianceOperationsScheduledReconciliationStates
                            .Failed,
                        StringComparison.Ordinal)) +
            tenantFailures.Count,
            sourceResults,
            tenantFailures);
    }

    private async Task<
        ComplianceOperationsScheduledReconciliationSourceResult>
        ExecuteSourceAsync(
            TenantDbContext tenantDb,
            Guid organizationId,
            string sourceKey,
            DateTime nowUtc,
            CancellationToken cancellationToken)
    {
        var idempotencyKey =
            ComplianceOperationsScheduledReconciliationRules
                .ScheduledIdempotencyKey(
                    sourceKey,
                    nowUtc);

        try
        {
            /*
             * STEP240DH3_SYSTEM_EXECUTION_HAS_NO_USER_ACTOR
             *
             * A scheduler is not a human or delegated actor. Do not
             * manufacture RequestedByUserId, ActorOrganizationId,
             * AccessPath, Designation, or AccessGrantId. The durable
             * sync run and scheduled idempotency prefix identify the
             * system operation.
             */
            var result =
                await _dispatcher.DispatchAsync(
                    tenantDb,
                    new ComplianceOperationsSourceSyncDispatchCommand(
                        organizationId,
                        sourceKey,
                        ComplianceOperationsSyncModes.Full,
                        idempotencyKey),
                    cancellationToken);

            var replayCount =
                result.Runs.Count(
                    value =>
                        value.WasReplay);

            var state =
                replayCount ==
                    result.Runs.Count &&
                result.Runs.Count > 0
                    ? ComplianceOperationsScheduledReconciliationStates
                        .Replayed
                    : ComplianceOperationsScheduledReconciliationStates
                        .Succeeded;

            return new(
                organizationId,
                result.SourceKey,
                state,
                result.RequestedMode,
                result.EffectiveMode,
                result.Runs.Count,
                replayCount,
                null,
                null);
        }
        catch (OperationCanceledException)
            when (
                cancellationToken
                    .IsCancellationRequested)
        {
            throw;
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
            when (
                ComplianceOperationsScheduledReconciliationRules
                    .IsExpectedConcurrencyConflict(
                        exception))
        {
            /*
             * Another API instance won the same deterministic bucket.
             * This is a successful distributed de-duplication outcome,
             * not a connector health failure.
             */
            return new(
                organizationId,
                sourceKey,
                ComplianceOperationsScheduledReconciliationStates
                    .SkippedConcurrent,
                ComplianceOperationsSyncModes.Full,
                null,
                0,
                0,
                exception.Code,
                "Another scheduler instance already owns this reconciliation bucket.");
        }
        catch (
            ComplianceMicrosoftRuntimeException exception)
        {
            _logger.LogWarning(
                "Compliance Operations scheduled reconciliation failed for Organization {OrganizationId}, Source {SourceKey}. FailureCode={FailureCode}.",
                organizationId,
                sourceKey,
                exception.Code);

            return new(
                organizationId,
                sourceKey,
                ComplianceOperationsScheduledReconciliationStates
                    .Failed,
                ComplianceOperationsSyncModes.Full,
                null,
                0,
                0,
                exception.Code,
                exception.Message);
        }
        catch (Exception exception)
        {
            var failureType =
                exception.GetType().Name;

            _logger.LogWarning(
                "Compliance Operations scheduled reconciliation failed for Organization {OrganizationId}, Source {SourceKey}. FailureType={FailureType}.",
                organizationId,
                sourceKey,
                failureType);

            return new(
                organizationId,
                sourceKey,
                ComplianceOperationsScheduledReconciliationStates
                    .Failed,
                ComplianceOperationsSyncModes.Full,
                null,
                0,
                0,
                failureType,
                "Scheduled reconciliation failed unexpectedly.");
        }
    }

    private static DateTime NormalizeUtc(
        DateTime value) =>
        value.Kind == DateTimeKind.Utc
            ? value
            : value.ToUniversalTime();
}

public sealed class
    ComplianceOperationsScheduledReconciliationHostedService
    : BackgroundService
{
    /*
     * Delay initial execution so API startup, migrations, CLI
     * maintenance modes, and short-lived test hosts are not coupled
     * to external connector execution.
     */
    public static readonly TimeSpan InitialDelay =
        TimeSpan.FromMinutes(
            5);

    public static readonly TimeSpan PollInterval =
        TimeSpan.FromMinutes(
            5);

    private readonly IServiceScopeFactory
        _scopeFactory;

    private readonly ILogger<
        ComplianceOperationsScheduledReconciliationHostedService>
        _logger;

    public ComplianceOperationsScheduledReconciliationHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<
            ComplianceOperationsScheduledReconciliationHostedService>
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

                var sweep =
                    scope.ServiceProvider
                        .GetRequiredService<
                            ComplianceOperationsScheduledReconciliationSweepService>();

                var result =
                    await sweep.ExecuteAsync(
                        DateTime.UtcNow,
                        stoppingToken);

                _logger.LogInformation(
                    "Compliance Operations scheduled reconciliation sweep completed. Organizations={OrganizationCount}, Attempts={SourceAttemptCount}, Succeeded={SourceSucceededCount}, Replayed={SourceReplayCount}, ConcurrentSkips={SourceConcurrentSkipCount}, Failures={SourceFailureCount}.",
                    result.OrganizationCount,
                    result.SourceAttemptCount,
                    result.SourceSucceededCount,
                    result.SourceReplayCount,
                    result.SourceConcurrentSkipCount,
                    result.SourceFailureCount);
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
                /*
                 * The worker survives individual sweep failures. Keep
                 * logging metadata-only at this boundary to avoid
                 * accidental credential or connector payload disclosure.
                 */
                _logger.LogError(
                    "Compliance Operations scheduled reconciliation sweep failed. FailureType={FailureType}.",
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