using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed class AssessmentLifecycleTenantService
{
    private readonly TenantDbContext _db;

    public AssessmentLifecycleTenantService(
        TenantDbContext db)
    {
        _db = db;
    }


    public async Task TransitionAsync(
        Guid assessmentId,
        string nextStatus,
        Guid? actorUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        var assessment =
            await _db.Assessments
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            throw new InvalidOperationException(
                "Assessment was not found.");
        }

        if (!AssessmentLifecycleTransitions.CanTransition(
                assessment.Status,
                nextStatus))
        {
            throw new InvalidOperationException(
                $"Invalid assessment lifecycle transition from {assessment.Status} to {nextStatus}.");
        }

        if (nextStatus ==
                AssessmentLifecycleStatuses.Execution &&
            assessment.Status !=
                AssessmentLifecycleStatuses.ReadyForExecution)
        {
            throw new InvalidOperationException(
                "Assessment cannot begin execution before lifecycle readiness is complete.");
        }

        var previousStatus =
            assessment.Status;

        assessment.Status =
            nextStatus;

        _db.AssessmentLifecycleTransitionHistories.Add(
            new AssessmentLifecycleTransitionHistory
            {
                AssessmentId =
                    assessmentId,

                FromStatus =
                    previousStatus,

                ToStatus =
                    nextStatus,

                ActorUserId =
                    actorUserId,

                Reason =
                    reason
            });

        await _db.SaveChangesAsync(
            cancellationToken);
    }
}

