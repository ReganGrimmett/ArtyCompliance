using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed class ArtimationDispatcherTenantService
{
    private static readonly TimeSpan
        LeaseDuration =
            TimeSpan.FromSeconds(90);

    private readonly ArtimationRunnerRegistryService
        _runnerRegistry;

    public ArtimationDispatcherTenantService(
        ArtimationRunnerRegistryService runnerRegistry)
    {
        _runnerRegistry =
            runnerRegistry ??
            throw new ArgumentNullException(
                nameof(runnerRegistry));
    }

    public async Task<ArtimationDispatchLease?>
        ClaimNextAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid runnerInstanceId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (
            targetOrganizationId == Guid.Empty ||
            runnerInstanceId == Guid.Empty)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.identity.invalid",
                "Target Organization and Runner Instance are required.");
        }

        var now =
            DateTime.UtcNow;

        var runner =
            await _runnerRegistry.GetAsync(
                runnerInstanceId,
                cancellationToken);

        if (
            runner is null ||
            !runner.IsEnabled ||
            runner.LastHeartbeatAtUtc <
                now.AddMinutes(-2))
        {
            return null;
        }

        var candidates =
            await db.ArtimationJobs
                .Include(
                    value =>
                        value.ExecutionBinding)
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.State ==
                            ArtimationJobStates.Queued &&
                        value.RunnerType ==
                            runner.RunnerType &&
                        !value.CancellationRequestedAtUtc
                            .HasValue &&
                        (
                            !value.NextAttemptAtUtc
                                .HasValue ||
                            value.NextAttemptAtUtc <=
                                now
                        ))
                .OrderBy(
                    value =>
                        value.NextAttemptAtUtc)
                .ThenBy(
                    value =>
                        value.CreatedAtUtc)
                .Take(20)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var job in candidates)
        {
            var binding =
                job.ExecutionBinding;

            var eligibleRunner =
                await _runnerRegistry
                    .GetEligibleAsync(
                        runnerInstanceId,
                        binding.ActorOrganizationId,
                        binding.TargetOrganizationId,
                        binding.AccessPath,
                        binding.RunnerType,
                        binding.CloudEnvironment,
                        now,
                        cancellationToken);

            if (eligibleRunner is null)
            {
                continue;
            }

            if (
                !await ConnectionStillExecutableAsync(
                    db,
                    binding,
                    cancellationToken))
            {
                await FailPolicyPreflightAsync(
                    db,
                    job,
                    now,
                    "dispatch.connection.stale",
                    cancellationToken);

                return null;
            }

            if (job.AttemptCount >= job.MaxAttempts)
            {
                await FailPolicyPreflightAsync(
                    db,
                    job,
                    now,
                    "dispatch.attempt_limit",
                    cancellationToken);

                return null;
            }

            var previousState =
                job.State;

            var attemptNumber =
                checked(
                    job.AttemptCount +
                    1);

            var attempt =
                new ArtimationJobAttempt
                {
                    JobId =
                        job.Id,
                    AttemptNumber =
                        attemptNumber,
                    RunnerInstanceId =
                        eligibleRunner.RunnerInstanceId,
                    RunnerApplicationVersion =
                        eligibleRunner.ApplicationVersion,
                    RunnerBuildSha256 =
                        eligibleRunner.BuildSha256,
                    State =
                        ArtimationAttemptStates
                            .Dispatching,
                    LeaseToken =
                        Guid.NewGuid(),
                    LeaseAcquiredAtUtc =
                        now,
                    LeaseExpiresAtUtc =
                        now.Add(
                            LeaseDuration),
                    LastHeartbeatAtUtc =
                        now,
                    ConcurrencyToken =
                        Guid.NewGuid()
                };

            db.ArtimationJobAttempts.Add(
                attempt);

            job.State =
                ArtimationJobStates.Dispatching;

            job.AttemptCount =
                attemptNumber;

            job.NextAttemptAtUtc =
                null;

            job.ConcurrencyToken =
                Guid.NewGuid();

            await ArtimationJobTenantService
                .AddTransitionAsync(
                    db,
                    job,
                    attempt.Id,
                    previousState,
                    job.State,
                    "dispatch.lease.acquired",
                    userId: null,
                    runnerInstanceId:
                        eligibleRunner.RunnerInstanceId,
                    now,
                    cancellationToken);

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
            catch (DbUpdateException)
            {
                db.ChangeTracker.Clear();
                return null;
            }

            return Lease(
                job,
                binding,
                attempt,
                eligibleRunner);
        }

        return null;
    }

    public async Task<ArtimationDispatchControl>
        StartAsync(
            TenantDbContext db,
            Guid jobId,
            Guid attemptId,
            Guid runnerInstanceId,
            Guid leaseToken,
            CancellationToken cancellationToken = default)
    {
        var context =
            await LoadLeaseAsync(
                db,
                jobId,
                attemptId,
                runnerInstanceId,
                leaseToken,
                cancellationToken);

        var job =
            context.Job;

        var attempt =
            context.Attempt;

        var now =
            DateTime.UtcNow;

        EnsureLeaseAlive(
            attempt,
            now);

        if (
            job.CancellationRequestedAtUtc
                .HasValue)
        {
            await CompleteCancelledAsync(
                db,
                job,
                attempt,
                now,
                "dispatch.cancelled.before_start",
                cancellationToken);

            return Control(
                job,
                attempt);
        }

        if (
            !string.Equals(
                job.State,
                ArtimationJobStates.Dispatching,
                StringComparison.Ordinal) ||
            !string.Equals(
                attempt.State,
                ArtimationAttemptStates.Dispatching,
                StringComparison.Ordinal))
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.state.invalid",
                "Only a dispatching Artimation lease may transition to Running.");
        }

        var previous =
            job.State;

        job.State =
            ArtimationJobStates.Running;

        job.StartedAtUtc ??=
            now;

        job.ConcurrencyToken =
            Guid.NewGuid();

        attempt.State =
            ArtimationAttemptStates.Running;

        attempt.StartedAtUtc =
            now;

        attempt.LastHeartbeatAtUtc =
            now;

        attempt.LeaseExpiresAtUtc =
            now.Add(
                LeaseDuration);

        attempt.ConcurrencyToken =
            Guid.NewGuid();

        await ArtimationJobTenantService
            .AddTransitionAsync(
                db,
                job,
                attempt.Id,
                previous,
                job.State,
                "dispatch.started",
                userId: null,
                runnerInstanceId,
                now,
                cancellationToken);

        await SaveDispatchAsync(
            db,
            cancellationToken);

        return Control(
            job,
            attempt);
    }

    public async Task<ArtimationDispatchControl>
        HeartbeatAsync(
            TenantDbContext db,
            Guid jobId,
            Guid attemptId,
            Guid runnerInstanceId,
            Guid leaseToken,
            CancellationToken cancellationToken = default)
    {
        var context =
            await LoadLeaseAsync(
                db,
                jobId,
                attemptId,
                runnerInstanceId,
                leaseToken,
                cancellationToken);

        var job =
            context.Job;

        var attempt =
            context.Attempt;

        var now =
            DateTime.UtcNow;

        EnsureLeaseAlive(
            attempt,
            now);

        if (
            ArtimationJobStates.IsTerminal(
                job.State) ||
            ArtimationAttemptStates.Terminal
                .Contains(
                    attempt.State))
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.terminal",
                "Terminal Artimation attempts cannot renew a lease.");
        }

        attempt.LastHeartbeatAtUtc =
            now;

        attempt.LeaseExpiresAtUtc =
            now.Add(
                LeaseDuration);

        attempt.ConcurrencyToken =
            Guid.NewGuid();

        await SaveDispatchAsync(
            db,
            cancellationToken);

        return Control(
            job,
            attempt);
    }

    public async Task<ArtimationJobState>
        CompleteAsync(
            TenantDbContext db,
            Guid jobId,
            Guid attemptId,
            Guid runnerInstanceId,
            Guid leaseToken,
            ArtimationAttemptCompletion completion,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(completion);

        var context =
            await LoadLeaseAsync(
                db,
                jobId,
                attemptId,
                runnerInstanceId,
                leaseToken,
                cancellationToken);

        var job =
            context.Job;

        var attempt =
            context.Attempt;

        var now =
            DateTime.UtcNow;

        EnsureLeaseAlive(
            attempt,
            now);

        if (
            ArtimationAttemptStates.Terminal
                .Contains(
                    attempt.State))
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.attempt_terminal",
                "The Artimation attempt is already terminal.");
        }

        if (
            job.CancellationRequestedAtUtc
                .HasValue)
        {
            await CompleteCancelledAsync(
                db,
                job,
                attempt,
                now,
                "dispatch.cancelled",
                cancellationToken);

            return ArtimationJobTenantService
                .State(job);
        }

        var previous =
            job.State;

        attempt.CompletedAtUtc =
            now;

        attempt.FailureCode =
            string.IsNullOrWhiteSpace(
                completion.FailureCode)
                ? null
                : completion.FailureCode
                    .Trim()[..
                        Math.Min(
                            completion.FailureCode
                                .Trim().Length,
                            128)];

        attempt.FailureMessage =
            ArtimationOrchestrationRules
                .SanitizeFailureMessage(
                    completion.FailureMessage);

        attempt.Retryable =
            !completion.Succeeded &&
            completion.Retryable;

        attempt.ConcurrencyToken =
            Guid.NewGuid();

        if (completion.Succeeded)
        {
            attempt.State =
                ArtimationAttemptStates.Succeeded;

            job.State =
                ArtimationJobStates.Succeeded;

            job.CompletedAtUtc =
                now;

            job.NextAttemptAtUtc =
                null;
        }
        else if (
            completion.Retryable &&
            job.AttemptCount <
                job.MaxAttempts)
        {
            attempt.State =
                ArtimationAttemptStates.Failed;

            job.State =
                ArtimationJobStates.Queued;

            job.NextAttemptAtUtc =
                now.Add(
                    ArtimationOrchestrationRules
                        .CalculateRetryDelay(
                            job.RetryBaseDelaySeconds,
                            attempt.AttemptNumber));
        }
        else
        {
            attempt.State =
                ArtimationAttemptStates.Failed;

            job.State =
                ArtimationJobStates.Failed;

            job.CompletedAtUtc =
                now;

            job.NextAttemptAtUtc =
                null;
        }

        job.ConcurrencyToken =
            Guid.NewGuid();

        await ArtimationJobTenantService
            .AddTransitionAsync(
                db,
                job,
                attempt.Id,
                previous,
                job.State,
                completion.Succeeded
                    ? "dispatch.succeeded"
                    : (
                        job.State ==
                            ArtimationJobStates.Queued
                            ? "dispatch.failed.retry_queued"
                            : "dispatch.failed"
                    ),
                userId: null,
                runnerInstanceId,
                now,
                cancellationToken);

        await SaveDispatchAsync(
            db,
            cancellationToken);

        return ArtimationJobTenantService
            .State(job);
    }

    public async Task<int> RecoverExpiredAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        CancellationToken cancellationToken = default)
    {
        var now =
            DateTime.UtcNow;

        var activeAttempts =
            await db.ArtimationJobAttempts
                .Include(value => value.Job)
                .Where(
                    value =>
                        value.Job.TargetOrganizationId ==
                            targetOrganizationId &&
                        (
                            value.Job.State ==
                                ArtimationJobStates.Dispatching ||
                            value.Job.State ==
                                ArtimationJobStates.Running
                        ) &&
                        (
                            value.State ==
                                ArtimationAttemptStates
                                    .Dispatching ||
                            value.State ==
                                ArtimationAttemptStates
                                    .Running
                        ))
                .ToArrayAsync(
                    cancellationToken);

        var recovered =
            0;

        foreach (
            var attempt
            in activeAttempts)
        {
            var job =
                attempt.Job;

            var timedOut =
                attempt.StartedAtUtc.HasValue &&
                attempt.StartedAtUtc.Value
                    .AddSeconds(
                        job.TimeoutSeconds) <=
                    now;

            var leaseExpired =
                attempt.LeaseExpiresAtUtc <=
                    now;

            if (
                !timedOut &&
                !leaseExpired)
            {
                continue;
            }

            var previous =
                job.State;

            if (
                job.CancellationRequestedAtUtc
                    .HasValue)
            {
                attempt.State =
                    ArtimationAttemptStates
                        .Cancelled;

                attempt.CompletedAtUtc =
                    now;

                attempt.Retryable =
                    false;

                job.State =
                    ArtimationJobStates.Cancelled;

                job.CompletedAtUtc =
                    now;

                job.NextAttemptAtUtc =
                    null;
            }
            else
            {
                attempt.State =
                    timedOut
                        ? ArtimationAttemptStates
                            .TimedOut
                        : ArtimationAttemptStates
                            .LeaseLost;

                attempt.CompletedAtUtc =
                    now;

                attempt.FailureCode =
                    timedOut
                        ? "execution.timeout"
                        : "runner.lease_lost";

                attempt.Retryable =
                    job.AttemptCount <
                        job.MaxAttempts;

                if (
                    job.AttemptCount <
                        job.MaxAttempts)
                {
                    job.State =
                        ArtimationJobStates.Queued;

                    job.NextAttemptAtUtc =
                        now.Add(
                            ArtimationOrchestrationRules
                                .CalculateRetryDelay(
                                    job.RetryBaseDelaySeconds,
                                    attempt.AttemptNumber));
                }
                else
                {
                    job.State =
                        timedOut
                            ? ArtimationJobStates
                                .TimedOut
                            : ArtimationJobStates
                                .Failed;

                    job.CompletedAtUtc =
                        now;

                    job.NextAttemptAtUtc =
                        null;
                }
            }

            attempt.ConcurrencyToken =
                Guid.NewGuid();

            job.ConcurrencyToken =
                Guid.NewGuid();

            await ArtimationJobTenantService
                .AddTransitionAsync(
                    db,
                    job,
                    attempt.Id,
                    previous,
                    job.State,
                    job.CancellationRequestedAtUtc
                        .HasValue
                        ? "recovery.cancelled"
                        : (
                            timedOut
                                ? (
                                    job.State ==
                                        ArtimationJobStates
                                            .Queued
                                        ? "recovery.timeout.retry_queued"
                                        : "recovery.timeout.final"
                                )
                                : (
                                    job.State ==
                                        ArtimationJobStates
                                            .Queued
                                        ? "recovery.lease_lost.retry_queued"
                                        : "recovery.lease_lost.final"
                                )
                        ),
                    userId: null,
                    attempt.RunnerInstanceId,
                    now,
                    cancellationToken);

            recovered++;
        }

        if (recovered > 0)
        {
            await SaveDispatchAsync(
                db,
                cancellationToken);
        }

        return recovered;
    }

    private static async Task<bool>
        ConnectionStillExecutableAsync(
            TenantDbContext db,
            ArtimationExecutionBinding binding,
            CancellationToken cancellationToken)
    {
        var connectionVersion =
            await db.ArtimationConnectionVersions
                .AsNoTracking()
                .Include(value => value.Connection)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            binding.ConnectionVersionId &&
                        value.ArtimationConnectionId ==
                            binding.ConnectionId,
                    cancellationToken);

        return
            connectionVersion is not null &&
            connectionVersion.Connection
                .TargetOrganizationId ==
                    binding.TargetOrganizationId &&
            string.Equals(
                connectionVersion.Connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) &&
            connectionVersion.Connection
                .CurrentPublishedVersionNumber ==
                    connectionVersion.VersionNumber &&
            string.Equals(
                connectionVersion.Fingerprint,
                binding.ConnectionFingerprint,
                StringComparison.Ordinal);
    }

    private static async Task
        FailPolicyPreflightAsync(
            TenantDbContext db,
            ArtimationJob job,
            DateTime now,
            string reasonCode,
            CancellationToken cancellationToken)
    {
        var previous =
            job.State;

        job.State =
            ArtimationJobStates.Failed;

        job.CompletedAtUtc =
            now;

        job.NextAttemptAtUtc =
            null;

        job.ConcurrencyToken =
            Guid.NewGuid();

        await ArtimationJobTenantService
            .AddTransitionAsync(
                db,
                job,
                attemptId: null,
                previous,
                job.State,
                reasonCode,
                userId: null,
                runnerInstanceId: null,
                now,
                cancellationToken);

        await SaveDispatchAsync(
            db,
            cancellationToken);
    }

    private static async Task
        CompleteCancelledAsync(
            TenantDbContext db,
            ArtimationJob job,
            ArtimationJobAttempt attempt,
            DateTime now,
            string reasonCode,
            CancellationToken cancellationToken)
    {
        var previous =
            job.State;

        attempt.State =
            ArtimationAttemptStates.Cancelled;

        attempt.CompletedAtUtc =
            now;

        attempt.Retryable =
            false;

        attempt.ConcurrencyToken =
            Guid.NewGuid();

        job.State =
            ArtimationJobStates.Cancelled;

        job.CompletedAtUtc =
            now;

        job.NextAttemptAtUtc =
            null;

        job.ConcurrencyToken =
            Guid.NewGuid();

        await ArtimationJobTenantService
            .AddTransitionAsync(
                db,
                job,
                attempt.Id,
                previous,
                job.State,
                reasonCode,
                userId: null,
                attempt.RunnerInstanceId,
                now,
                cancellationToken);

        await SaveDispatchAsync(
            db,
            cancellationToken);
    }

    private static async Task<LeaseContext>
        LoadLeaseAsync(
            TenantDbContext db,
            Guid jobId,
            Guid attemptId,
            Guid runnerInstanceId,
            Guid leaseToken,
            CancellationToken cancellationToken)
    {
        var attempt =
            await db.ArtimationJobAttempts
                .Include(value => value.Job)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id == attemptId &&
                        value.JobId == jobId,
                    cancellationToken);

        if (attempt is null)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.lease.not_found",
                "Artimation dispatch lease was not found.");
        }

        if (
            attempt.RunnerInstanceId !=
                runnerInstanceId ||
            attempt.LeaseToken !=
                leaseToken)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.lease.mismatch",
                "Artimation dispatch lease identity does not match the registered runner.");
        }

        return new LeaseContext(
            attempt.Job,
            attempt);
    }

    private static void EnsureLeaseAlive(
        ArtimationJobAttempt attempt,
        DateTime now)
    {
        if (
            attempt.LeaseExpiresAtUtc <=
                now)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.lease.expired",
                "Artimation dispatch lease has expired.");
        }
    }

    private static async Task SaveDispatchAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.concurrency",
                "Artimation dispatch state changed concurrently.");
        }
        catch (DbUpdateException)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.persistence_conflict",
                "Artimation dispatch state conflicts with an existing immutable orchestration record.");
        }
    }

    private static ArtimationDispatchControl Control(
        ArtimationJob job,
        ArtimationJobAttempt attempt)
    {
        return new ArtimationDispatchControl(
            job.Id,
            attempt.Id,
            job.State,
            attempt.State,
            job.CancellationRequestedAtUtc
                .HasValue,
            attempt.LeaseExpiresAtUtc);
    }

    private static ArtimationDispatchLease Lease(
        ArtimationJob job,
        ArtimationExecutionBinding binding,
        ArtimationJobAttempt attempt,
        ArtimationRunnerDescriptor runner)
    {
        return new ArtimationDispatchLease(
            job.Id,
            attempt.Id,
            attempt.AttemptNumber,
            binding.Id,
            binding.ExecutionId,
            binding.CorrelationId,
            binding.ActorOrganizationId,
            binding.TargetOrganizationId,
            binding.AccessPath,
            binding.AccessGrantId,
            binding.AssessmentId,
            binding.FrameworkId,
            binding.FrameworkVersionId,
            binding.ArtifactDefinitionId,
            binding.ArtifactDefinitionVersionId,
            binding.ArtifactDefinitionFingerprint,
            binding.ArtifactMappingFingerprint,
            binding.ArtimationDefinitionId,
            binding.ArtimationVersionId,
            binding.RecipeFingerprint,
            binding.RecipeSourceType,
            binding.RecipeOwnerOrganizationId,
            binding.ConnectionId,
            binding.ConnectionVersionId,
            binding.ConnectionFingerprint,
            binding.DestinationProfileFingerprint,
            binding.CloudEnvironment,
            runner.RunnerInstanceId,
            binding.RunnerType,
            runner.ApplicationVersion,
            runner.BuildSha256,
            attempt.LeaseToken,
            attempt.LeaseExpiresAtUtc,
            job.TimeoutSeconds);
    }

    private sealed record LeaseContext(
        ArtimationJob Job,
        ArtimationJobAttempt Attempt);
}