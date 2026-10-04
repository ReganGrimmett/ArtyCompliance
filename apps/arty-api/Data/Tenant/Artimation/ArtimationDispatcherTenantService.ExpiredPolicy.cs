using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    // Shared policy only: caller owns transaction, liveness guards, Save and exact capacity release.
    private async Task<bool> StageExpiredAttemptAsync(TenantDbContext db, ArtimationJobAttempt attempt,
        DateTime now, CancellationToken cancellationToken)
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
            return false;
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
        return true;
    }
}
