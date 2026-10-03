using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Stages invocation uncertainty in the dispatcher's existing unit of work.
/// The dispatcher commits this history together with its job/attempt fences.
/// No additional SaveChanges call or independent transaction is introduced.
/// </summary>
internal static class ArtimationInvocationRecovery
{
    internal static async Task<bool>
        HasCommittedSessionStateAsync(
            TenantDbContext db,
            Guid jobId,
            Guid attemptId,
            CancellationToken cancellationToken) =>
        await db.ArtimationActionInvocations
            .AsNoTracking()
            .AnyAsync(
                value =>
                    value.JobId ==
                        jobId &&
                    value.AttemptId ==
                        attemptId &&
                    value.State ==
                        ArtimationInvocationStates.Succeeded,
                cancellationToken);

    internal static async Task<bool> HasUnsettledAsync(
        TenantDbContext db, Guid jobId, CancellationToken cancellationToken) =>
        await db.ArtimationActionInvocations.AsNoTracking().AnyAsync(
            value => value.JobId == jobId &&
                (value.State == ArtimationInvocationStates.Running ||
                 value.State == ArtimationInvocationStates.InDoubt),
            cancellationToken);

    internal static async Task StageInDoubtAsync(
        TenantDbContext db,
        ArtimationJob job,
        ArtimationJobAttempt attempt,
        CancellationToken cancellationToken)
    {
        if (job.Id == Guid.Empty || attempt.JobId != job.Id ||
            db.Entry(job).State == EntityState.Detached ||
            db.Entry(attempt).State == EntityState.Detached)
            throw new InvalidOperationException("Invocation recovery requires the tracked dispatcher authority.");

        var unfinished = await db.ArtimationActionInvocations.Where(
            value => value.JobId == job.Id && value.AttemptId == attempt.Id &&
                value.State == ArtimationInvocationStates.Running)
            .ToArrayAsync(cancellationToken);

        foreach (var invocation in unfinished)
        {
            var now = DateTime.UtcNow;
            if (now < invocation.StartedAtUtc)
                throw new InvalidOperationException("Invocation recovery detected a clock regression.");

            invocation.State = ArtimationInvocationStates.InDoubt;
            invocation.CompletedAtUtc = now;
            invocation.FailureCode = "artimation.invocation.outcome.unknown";
            invocation.FailureMessage = "The originating attempt ended without a durable outcome.";
            invocation.ConcurrencyToken = Guid.NewGuid();
            db.ArtimationInvocationEvents.Add(new ArtimationInvocationEvent
            {
                InvocationId = invocation.Id,
                AttemptId = attempt.Id,
                SequenceNumber = 2,
                State = ArtimationInvocationStates.InDoubt,
                OccurredAtUtc = now
            });
        }
    }
}
