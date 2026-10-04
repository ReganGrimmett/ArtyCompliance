using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    private static readonly TimeSpan
        LeaseDuration =
            TimeSpan.FromSeconds(90);

    private readonly ArtimationRunnerRegistryService
        _runnerRegistry;

    private readonly
        ArtimationRunnerCapacityLeaseService
        _capacityLeases;

    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ArtimationDispatcherTenantService(
        ArtimationRunnerRegistryService runnerRegistry)
        : this(
            runnerRegistry,
            new ArtimationRunnerCapacityLeaseService(
                runnerRegistry?.ControlPlaneDb ??
                throw new ArgumentNullException(
                    nameof(runnerRegistry))))
    {
    }

    public ArtimationDispatcherTenantService(
        ArtimationRunnerRegistryService runnerRegistry,
        ArtimationRunnerCapacityLeaseService
            capacityLeases)
        : this(
            runnerRegistry,
            capacityLeases,
            ArtimationConnectionExecutionAuthorityUnavailable.Instance)
    {
    }

    public ArtimationDispatcherTenantService(
        ArtimationRunnerRegistryService runnerRegistry,
        ArtimationRunnerCapacityLeaseService capacityLeases,
        IArtimationConnectionExecutionAuthority connectionAuthority)
    {
        _connectionAuthority = connectionAuthority ??
            throw new ArgumentNullException(nameof(connectionAuthority));
        _runnerRegistry =
            runnerRegistry ??
            throw new ArgumentNullException(
                nameof(runnerRegistry));

        _capacityLeases =
            capacityLeases ??
            throw new ArgumentNullException(
                nameof(capacityLeases));
    }

    public Task<ArtimationDispatchLease?> ClaimNextAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid runnerInstanceId, CancellationToken cancellationToken = default) =>
        ClaimNextCoreAsync(db, targetOrganizationId, runnerInstanceId, null, null, null, cancellationToken);

    // Only the validated workload request marker and live identity resolver can construct this internal pin.
    internal async Task<ArtimationDispatchLease?> ClaimNextForWorkloadAsync(
        TenantDbContext db, Guid targetOrganizationId, ArtimationRunnerWorkloadClaimPin workload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workload);
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null ||
            System.Transactions.Transaction.Current is not null)
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid", "A clean owned claim scope is required.");
        await using var fence = await workload.AcquireAsync(cancellationToken);
        await workload.RequireCurrentAsync(workload.Registration, cancellationToken);
        return await ClaimNextCoreAsync(db, targetOrganizationId, workload.Registration.RunnerInstanceId, workload, null, null, cancellationToken);
    }

    private async Task<ArtimationDispatchLease?> ClaimNextCoreAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid runnerInstanceId, ArtimationRunnerWorkloadClaimPin? workload,
        ArtimationRunnerWorkloadClaimRequestPin? claimRequest,
        Func<ArtimationJob, ArtimationJobAttempt, ArtimationRunnerDescriptor, bool, CancellationToken, Task>? requireAdmission,
        CancellationToken cancellationToken)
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

        var candidates = db.ArtimationJobs.AsNoTracking()
            .Where(value => value.TargetOrganizationId == targetOrganizationId && value.State == ArtimationJobStates.Queued &&
                value.RunnerType == runner.RunnerType && !value.CancellationRequestedAtUtc.HasValue &&
                (!value.NextAttemptAtUtc.HasValue || value.NextAttemptAtUtc <= now));
        if (claimRequest is not null)
        {
            // Immutable eligibility narrows the authenticated queue before the bound.
            // Final live registry/Actor/source checks still authorize each selected job.
            var allowedClouds = runner.AllowedCloudEnvironments.ToArray();
            candidates = candidates.Where(value => value.ExecutionBinding.RunnerType == runner.RunnerType &&
                allowedClouds.Contains(value.ExecutionBinding.CloudEnvironment) &&
                (runner.ScopeType == ArtimationRunnerScopes.Hosted && runner.ScopeOrganizationId == null ||
                 runner.ScopeType == ArtimationRunnerScopes.Organization && runner.ScopeOrganizationId == targetOrganizationId ||
                 runner.ScopeType == ArtimationRunnerScopes.Provider &&
                    value.ExecutionBinding.AccessPath == "ProviderDelegated" &&
                    value.ExecutionBinding.ActorOrganizationId == runner.ScopeOrganizationId));
        }
        var candidateIds = await candidates
            .OrderBy(value => value.NextAttemptAtUtc).ThenBy(value => value.CreatedAtUtc).ThenBy(value => value.Id)
            .Select(value => value.Id).Take(20).ToArrayAsync(cancellationToken);

        foreach (var candidateId in candidateIds)
        {
            var job = await db.ArtimationJobs.Include(value => value.ExecutionBinding)
                .SingleOrDefaultAsync(value => value.Id == candidateId && value.TargetOrganizationId == targetOrganizationId,
                    cancellationToken);
            if (job is null || job.State != ArtimationJobStates.Queued || job.CancellationRequestedAtUtc.HasValue ||
                job.NextAttemptAtUtc is DateTime due && due > DateTime.UtcNow) continue;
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
                if (claimRequest is not null)
                    throw new ArtimationDispatchException(409, "artimation.dispatch.connection.source_denied",
                        "Approved Connection authority is required for a new claim.");
                await FailPolicyPreflightAsync(
                    db,
                    job,
                    now,
                    "dispatch.connection.stale",
                    cancellationToken);

                return null;
            }

            var chargedAttempts =
                await RetryChargedAttemptCountAsync(
                    db,
                    job.Id,
                    cancellationToken);

            if (chargedAttempts >= job.MaxAttempts)
            {
                if (claimRequest is not null) continue;
                await FailPolicyPreflightAsync(
                    db,
                    job,
                    now,
                    "dispatch.attempt_limit",
                    cancellationToken);

                return null;
            }

            await using var connectionAuthority =
                await AcquireConnectionAuthorityAsync(
                    db,
                    targetOrganizationId,
                    binding.ConnectionId,
                    binding.ConnectionVersionId,
                    binding.ConnectionFingerprint,
                    cancellationToken);

            await using var requestFence = claimRequest is null ? null :
                await AcquireClaimRequestJobFenceAsync(db, job.Id, targetOrganizationId, binding,
                    connectionAuthority.OwnsTenantTransaction, cancellationToken);
            if (claimRequest is not null)
            {
                if (requestFence is null) continue;
                // The source/job fence may have waited. Never retain a before-await tracked candidate.
                db.Entry(job).State = EntityState.Detached;
                job = await db.ArtimationJobs.Include(value => value.ExecutionBinding)
                    .SingleAsync(value => value.Id == candidateId && value.TargetOrganizationId == targetOrganizationId,
                        cancellationToken);
                binding = job.ExecutionBinding;
                now = DateTime.UtcNow;
                if (job.State != ArtimationJobStates.Queued || job.CancellationRequestedAtUtc.HasValue ||
                    job.NextAttemptAtUtc is DateTime freshDue && freshDue > now ||
                    await RetryChargedAttemptCountAsync(db, job.Id, cancellationToken) >= job.MaxAttempts) continue;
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
                    WorkloadBindingId = workload?.BindingId,
                    WorkloadIdentityFingerprint = workload?.IdentityFingerprint,
                    WorkloadClaimRequestId = claimRequest?.Request.RequestId,
                    WorkloadClaimRequestFingerprint = claimRequest?.Fingerprint,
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
            if (workload is not null) await workload.RequireCurrentAsync(eligibleRunner, cancellationToken);
            if (requireAdmission is not null) await requireAdmission(job, attempt, eligibleRunner, false, cancellationToken);
            var capacityLease =
                await _capacityLeases
                    .TryAcquireAsync(
                        eligibleRunner.RunnerInstanceId,
                        eligibleRunner.ConcurrencyToken,
                        targetOrganizationId,
                        job.Id,
                        attempt.Id,
                        attempt.LeaseToken,
                        attempt.LeaseExpiresAtUtc,
                        cancellationToken);

            if (capacityLease is null)
            {
                return null;
            }

            var requestCommitInitiated = false;
            try
            {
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

                // Capacity and transition allocation await after preflight; this is the final workload authority check.
                if (workload is not null) await workload.RequireCurrentAsync(eligibleRunner, cancellationToken);
                if (requireAdmission is not null) await requireAdmission(job, attempt, eligibleRunner, true, cancellationToken);
                await db.SaveChangesAsync(
                    cancellationToken);
                if (claimRequest is not null)
                {
                    // Save awaits under an owned transaction; current roles/grants and policy must still hold before commit.
                    await workload!.RequireCurrentAsync(eligibleRunner, cancellationToken);
                    await requireAdmission!(job, attempt, eligibleRunner, true, cancellationToken);
                }
                if (claimRequest is not null) requestCommitInitiated = true;
                if (requestFence is not null) await requestFence.CommitAsync(cancellationToken);
                await CommitConnectionAuthorityAsync(connectionAuthority, cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (claimRequest is not null && requestCommitInitiated) { db.ChangeTracker.Clear(); throw; }
                await ReleaseCapacityBestEffortAsync(
                    attempt,
                    targetOrganizationId,
                    job.Id,
                    "dispatch.tenant_concurrency_conflict",
                    cancellationToken);

                db.ChangeTracker.Clear();

                return null;
            }
            catch (DbUpdateException exception)
            {
                if (claimRequest is not null && requestCommitInitiated) { db.ChangeTracker.Clear(); throw; }
                await ReleaseCapacityBestEffortAsync(
                    attempt,
                    targetOrganizationId,
                    job.Id,
                    "dispatch.tenant_persistence_conflict",
                    cancellationToken);

                db.ChangeTracker.Clear();
                if (claimRequest is not null && !(exception.InnerException is Npgsql.PostgresException postgres &&
                    postgres.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation &&
                    postgres.ConstraintName == "UX_artimation_attempt_workload_claim_request"))
                    throw new ArtimationDispatchException(503, "artimation.dispatch.claim_request.persistence_unavailable",
                        "The claim request could not be durably admitted.");

                return null;
            }

            catch
            {
                // Once commit begins, a lost/late callback may follow a durable PostgreSQL commit.
                // Preserve the exact bounded reservation; only durable same-request replay settles that uncertainty.
                if (claimRequest is not null && requestCommitInitiated) { db.ChangeTracker.Clear(); throw; }
                try
                {
                    await ReleaseCapacityBestEffortAsync(
                        attempt,
                        targetOrganizationId,
                        job.Id,
                        "dispatch.tenant_commit_failed",
                        CancellationToken.None);
                }
                catch
                {
                    // The central reservation still has its bounded expiry.
                    // Preserve the original tenant admission failure.
                }

                db.ChangeTracker.Clear();
                throw;
            }
            return Lease(
                job,
                binding,
                attempt,
                eligibleRunner);
        }

        return null;
    }

    public Task<ArtimationDispatchControl> StartAsync(
        TenantDbContext db, Guid jobId, Guid attemptId, Guid runnerInstanceId, Guid leaseToken,
        CancellationToken cancellationToken = default) =>
        StartCoreAsync(db, jobId, attemptId, runnerInstanceId, leaseToken, null, cancellationToken);

    private async Task<ArtimationDispatchControl> StartCoreAsync(
        TenantDbContext db, Guid jobId, Guid attemptId, Guid runnerInstanceId, Guid leaseToken,
        Func<CancellationToken, Task>? requireWorkload, CancellationToken cancellationToken)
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


        var capacityRenewed =
            await _capacityLeases.RenewAsync(
                runnerInstanceId,
                job.TargetOrganizationId,
                job.Id,
                attempt.Id,
                leaseToken,
                now.Add(
                    LeaseDuration),
                cancellationToken);

        if (!capacityRenewed)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.capacity_lease_lost",
                "The runner no longer owns a valid global capacity reservation.");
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
                "dispatch.cancelled.before_start",
                cancellationToken, requireWorkload);


            await ReleaseCapacityBestEffortAsync(
                attempt,
                job.TargetOrganizationId,
                job.Id,
                "dispatch.cancelled.before_start.capacity_released",
                cancellationToken);

            return Control(
                job,
                attempt);
        }

        await using var connectionAuthority =
            await AcquireJobConnectionAsync(db, job, cancellationToken);
        await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, job.TargetOrganizationId,
            requireWorkload, connectionAuthority, cancellationToken);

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

        if (requireWorkload is not null) await requireWorkload(cancellationToken);
        await SaveDispatchAsync(
            db,
            cancellationToken);
        await mutation.CommitAsync(token => CommitConnectionAuthorityAsync(connectionAuthority, token), cancellationToken);

        return Control(
            job,
            attempt);
    }

    public Task<ArtimationDispatchControl> HeartbeatAsync(
        TenantDbContext db, Guid jobId, Guid attemptId, Guid runnerInstanceId, Guid leaseToken,
        CancellationToken cancellationToken = default) =>
        HeartbeatCoreAsync(db, jobId, attemptId, runnerInstanceId, leaseToken, null, cancellationToken);

    private async Task<ArtimationDispatchControl> HeartbeatCoreAsync(
        TenantDbContext db, Guid jobId, Guid attemptId, Guid runnerInstanceId, Guid leaseToken,
        Func<CancellationToken, Task>? requireWorkload, CancellationToken cancellationToken)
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


        var capacityRenewed =
            await _capacityLeases.RenewAsync(
                runnerInstanceId,
                job.TargetOrganizationId,
                job.Id,
                attempt.Id,
                leaseToken,
                now.Add(
                    LeaseDuration),
                cancellationToken);

        if (!capacityRenewed)
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.capacity_lease_lost",
                "The runner no longer owns a valid global capacity reservation.");
        }

        await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, job.TargetOrganizationId,
            requireWorkload, source: null, cancellationToken);
        attempt.LastHeartbeatAtUtc =
            now;

        attempt.LeaseExpiresAtUtc =
            now.Add(
                LeaseDuration);

        attempt.ConcurrencyToken =
            Guid.NewGuid();

        if (requireWorkload is not null) await requireWorkload(cancellationToken);
        await SaveDispatchAsync(
            db,
            cancellationToken);
        await mutation.CommitAsync(static _ => Task.CompletedTask, cancellationToken);

        return Control(
            job,
            attempt);
    }

    public Task<ArtimationJobState> CompleteAsync(TenantDbContext db, Guid jobId, Guid attemptId,
        Guid runnerInstanceId, Guid leaseToken, ArtimationAttemptCompletion completion, CancellationToken cancellationToken = default) =>
        CompleteCoreAsync(db, jobId, attemptId, runnerInstanceId, leaseToken, completion, null, cancellationToken);

    private async Task<ArtimationJobState> CompleteCoreAsync(TenantDbContext db, Guid jobId, Guid attemptId,
        Guid runnerInstanceId, Guid leaseToken, ArtimationAttemptCompletion completion,
        Func<CancellationToken, Task>? requireWorkload, CancellationToken cancellationToken)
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
                cancellationToken, requireWorkload);


            await ReleaseCapacityBestEffortAsync(
                attempt,
                job.TargetOrganizationId,
                job.Id,
                "dispatch.cancelled.capacity_released",
                cancellationToken);

            return ArtimationJobTenantService
                .State(job);
        }

        if (completion.Succeeded &&
            await ArtimationInvocationRecovery.HasUnsettledAsync(
                db, job.Id, cancellationToken))
        {
            throw new ArtimationDispatchException(
                "artimation.dispatch.invocation_unsettled",
                "A job cannot succeed while an invocation is running or its outcome is unknown.");
        }

        if (!completion.Succeeded)
            return await CompleteOutcomeAsync(
                db, job, attempt, runnerInstanceId, completion, now,
                static _ => Task.CompletedTask, cancellationToken, beforeSaveAuthority: requireWorkload);

        await using var connectionAuthority =
            await AcquireJobConnectionAsync(db, job, cancellationToken);
        return await CompleteOutcomeAsync(
            db, job, attempt, runnerInstanceId, completion, now,
            async token => await CommitConnectionAuthorityAsync(connectionAuthority, token),
            cancellationToken, beforeSaveAuthority: requireWorkload);
    }

    private async Task<ArtimationJobState> CompleteOutcomeAsync(
        TenantDbContext db,
        ArtimationJob job,
        ArtimationJobAttempt attempt,
        Guid runnerInstanceId,
        ArtimationAttemptCompletion completion,
        DateTime now,
        Func<CancellationToken, Task> commitAuthority,
        CancellationToken cancellationToken,
        string successfulReason = "dispatch.succeeded",
        Func<CancellationToken, Task>? beforeSaveAuthority = null)
    {
        var previous =
            job.State;

        var committedBrowserSessionState =
            !completion.Succeeded &&
            string.Equals(
                job.RunnerType,
                ArtimationRunnerTypes.Web,
                StringComparison.Ordinal) &&
            await ArtimationInvocationRecovery
                .HasCommittedSessionStateAsync(
                    db,
                    job.Id,
                    attempt.Id,
                    cancellationToken);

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

        var chargedAttempts =
            await RetryChargedAttemptCountAsync(
                db,
                job.Id,
                cancellationToken);

        attempt.Retryable =
            !completion.Succeeded &&
            completion.Retryable &&
            !committedBrowserSessionState &&
            chargedAttempts < job.MaxAttempts;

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
            attempt.Retryable)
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

        if (!completion.Succeeded)
        {
            await ArtimationInvocationRecovery.StageInDoubtAsync(
                db, job, attempt, cancellationToken);
        }

        await ArtimationJobTenantService
            .AddTransitionAsync(
                db,
                job,
                attempt.Id,
                previous,
                job.State,
                completion.Succeeded
                    ? successfulReason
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

        if (beforeSaveAuthority is not null) await beforeSaveAuthority(cancellationToken);
        await SaveDispatchAsync(
            db,
            cancellationToken);
        await commitAuthority(cancellationToken);

        await ReleaseCapacityBestEffortAsync(
            attempt,
            job.TargetOrganizationId,
            job.Id,
            "dispatch.attempt_terminal.capacity_released",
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

        var recoveredCapacityAttempts =
            new List<ArtimationJobAttempt>();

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

            var committedBrowserSessionState =
                string.Equals(
                    job.RunnerType,
                    ArtimationRunnerTypes.Web,
                    StringComparison.Ordinal) &&
                await ArtimationInvocationRecovery
                    .HasCommittedSessionStateAsync(
                        db,
                        job.Id,
                        attempt.Id,
                        cancellationToken);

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
                    committedBrowserSessionState
                        ? "runner.session_lost"
                        : (
                            timedOut
                                ? "execution.timeout"
                                : "runner.lease_lost"
                        );

                var chargedAttempts =
                    await RetryChargedAttemptCountAsync(
                        db,
                        job.Id,
                        cancellationToken);

                attempt.Retryable =
                    !committedBrowserSessionState &&
                    chargedAttempts < job.MaxAttempts;

                if (
                    attempt.Retryable)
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
                        timedOut &&
                        !committedBrowserSessionState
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

            await ArtimationInvocationRecovery.StageInDoubtAsync(
                db, job, attempt, cancellationToken);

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
            recoveredCapacityAttempts.Add(
                attempt);

            recovered++;
        }

        if (recovered > 0)
        {
            await SaveDispatchAsync(
                db,
                cancellationToken);
        }

        foreach (
            var recoveredAttempt
            in recoveredCapacityAttempts)
        {
            await ReleaseCapacityBestEffortAsync(
                recoveredAttempt,
                recoveredAttempt.Job
                    .TargetOrganizationId,
                recoveredAttempt.JobId,
                "recovery.capacity_released",
                cancellationToken);
        }

        return recovered;
    }

    private static Task<int>
        RetryChargedAttemptCountAsync(
            TenantDbContext db,
            Guid jobId,
            CancellationToken cancellationToken) =>
        db.ArtimationJobAttempts
            .AsNoTracking()
            .CountAsync(
                value =>
                    value.JobId == jobId &&
                    value.State !=
                        ArtimationAttemptStates.ReviewPending,
                cancellationToken);

    private async Task<bool> ConnectionStillExecutableAsync(
        TenantDbContext db,
        ArtimationExecutionBinding binding,
        CancellationToken cancellationToken)
    {
        try
        {
            await _connectionAuthority.RequireAsync(
                db,
                binding.TargetOrganizationId,
                binding.ConnectionId,
                binding.ConnectionVersionId,
                binding.ConnectionFingerprint,
                cancellationToken);
            return true;
        }
        catch (ArtimationConnectionAuthorityUnavailableException)
        {
            // An outage leaves the queued job intact for a later dispatch attempt.
            throw SourceUnavailable();
        }
        catch (ArtimationPolicyException)
        {
            return false;
        }
        catch (ArtimationNotFoundException)
        {
            return false;
        }
    }

    private Task<ArtimationConnectionAuthorityLease> AcquireConnectionAuthorityAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string expectedFingerprint, CancellationToken cancellationToken) =>
        MapConnectionAuthorityAsync(() => _connectionAuthority.AcquireAsync(db, targetOrganizationId,
            connectionId, connectionVersionId, expectedFingerprint, cancellationToken));

    private static Task CommitConnectionAuthorityAsync(
        ArtimationConnectionAuthorityLease lease, CancellationToken cancellationToken) =>
        MapConnectionAuthorityAsync(async () =>
        {
            await lease.CommitAsync(cancellationToken);
            return true;
        });

    private static async Task<T> MapConnectionAuthorityAsync<T>(Func<Task<T>> operation)
    {
        try { return await operation(); }
        catch (ArtimationConnectionAuthorityUnavailableException) { throw SourceUnavailable(); }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException)
        {
            throw new ArtimationDispatchException(409, "artimation.dispatch.connection.source_denied",
                "Approved Connection source authority is no longer current for this execution.");
        }
    }

    private static ArtimationDispatchException SourceUnavailable() =>
        new(503, "artimation.dispatch.connection.source_unavailable",
            "Approved Connection source authority is temporarily unavailable.");
    private async Task<ArtimationConnectionAuthorityLease> AcquireJobConnectionAsync(
        TenantDbContext db,
        ArtimationJob job,
        CancellationToken cancellationToken)
    {
        var binding = await db.ArtimationExecutionBindings.AsNoTracking()
            .SingleOrDefaultAsync(
                value => value.Id == job.ExecutionBindingId,
                cancellationToken);
        if (binding is null ||
            binding.TargetOrganizationId != job.TargetOrganizationId ||
            binding.ExecutionId != job.ExecutionId ||
            binding.CorrelationId != job.CorrelationId ||
            binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint ||
            binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode ||
            binding.RunnerType != job.RunnerType ||
            binding.CloudEnvironment != job.CloudEnvironment)
            throw new ArtimationDispatchException(
                "artimation.dispatch.binding.invalid",
                "The target job does not match its immutable execution binding.");

        return await AcquireConnectionAuthorityAsync(
            db,
            job.TargetOrganizationId,
            binding.ConnectionId,
            binding.ConnectionVersionId,
            binding.ConnectionFingerprint,
            cancellationToken);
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
            CancellationToken cancellationToken,
            Func<CancellationToken, Task>? requireWorkload = null)
    {
        await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, job.TargetOrganizationId,
            requireWorkload, source: null, cancellationToken);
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

        await ArtimationInvocationRecovery.StageInDoubtAsync(
            db, job, attempt, cancellationToken);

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

        if (requireWorkload is not null) await requireWorkload(cancellationToken);
        await SaveDispatchAsync(
            db,
            cancellationToken);
        await mutation.CommitAsync(static _ => Task.CompletedTask, cancellationToken);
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
    private async Task ReleaseCapacityBestEffortAsync(
        ArtimationJobAttempt attempt,
        Guid targetOrganizationId,
        Guid jobId,
        string reason,
        CancellationToken cancellationToken)
    {
        try
        {
            await _capacityLeases.ReleaseAsync(
                attempt.RunnerInstanceId,
                targetOrganizationId,
                jobId,
                attempt.Id,
                attempt.LeaseToken,
                reason,
                cancellationToken);
        }
        catch (ArtimationDispatchException)
        {
            /*
             * Terminal tenant state is authoritative.
             * Capacity leases expire and are reclaimed
             * centrally if immediate release fails.
             */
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
            job.TimeoutSeconds)
            {
                ExecutablePlanSchemaVersion =
                    job.ExecutablePlanSchemaVersion,
                ExecutablePlanJson =
                    job.ExecutablePlanJson,
                ExecutablePlanFingerprint =
                    job.ExecutablePlanFingerprint,
                WorkflowCompatibilityMode =
                    job.WorkflowCompatibilityMode
            };
    }

    private sealed record LeaseContext(
        ArtimationJob Job,
        ArtimationJobAttempt Attempt);
}