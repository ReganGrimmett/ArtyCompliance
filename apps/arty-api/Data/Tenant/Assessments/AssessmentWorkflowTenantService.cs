using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Assessments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed class AssessmentWorkflowTenantService
{
    private readonly TenantDbContext _db;

    public AssessmentWorkflowTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<AssessmentWorkflowResult>
        TransitionAsync(
            TransitionAssessmentWorkflowCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        var assessment =
            await GetAssessmentAsync(
                command.AssessmentId,
                cancellationToken);

        EnsureToken(
            assessment,
            command.ExpectedConcurrencyToken);

        if (!AssessmentWorkflowStateMachine.IsKnown(
                command.TargetState))
        {
            throw Validation(
                "assessment.workflow.state_invalid",
                "Assessment workflow target state is invalid.");
        }

        if (
            command.TargetState ==
                AssessmentWorkflowStates.Approved ||
            command.TargetState ==
                AssessmentWorkflowStates.Archived)
        {
            throw Validation(
                "assessment.workflow.dedicated_operation_required",
                "Approval and archive require their dedicated workflow operations.");
        }

        if (assessment.WorkflowState ==
            AssessmentWorkflowStates.Approved)
        {
            throw Validation(
                "assessment.workflow.reopen_required",
                "Approved assessments must be reopened through the dedicated reopen operation.");
        }

        if (assessment.WorkflowState ==
            AssessmentWorkflowStates.Archived)
        {
            throw Validation(
                "assessment.workflow.restore_required",
                "Archived assessments must be restored before other transitions.");
        }

        if (string.Equals(
                assessment.WorkflowState,
                command.TargetState,
                StringComparison.Ordinal))
        {
            return Result(assessment);
        }

        if (!AssessmentWorkflowStateMachine.CanTransition(
                assessment.WorkflowState,
                command.TargetState))
        {
            throw Validation(
                "assessment.workflow.transition_invalid",
                $"Assessment cannot transition from '{assessment.WorkflowState}' to '{command.TargetState}'.");
        }

        var transitionType =
            command.TargetState ==
                AssessmentWorkflowStates.Rejected
                ? AssessmentWorkflowTransitionTypes.Reject
                : AssessmentWorkflowTransitionTypes.Transition;

        ApplyTransition(
            assessment,
            command.TargetOrganizationId,
            command.TargetState,
            transitionType,
            command.Reason,
            command.Comment,
            command.Actor);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<AssessmentWorkflowResult>
        ApproveAsync(
            ApproveAssessmentWorkflowCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        IDbContextTransaction? transaction = null;

        if (_db.Database.IsRelational())
        {
            transaction =
                await _db.Database
                    .BeginTransactionAsync(
                        cancellationToken);
        }

        try
        {
            var assessment =
                await GetAssessmentAsync(
                    command.AssessmentId,
                    cancellationToken);

            EnsureToken(
                assessment,
                command.ExpectedConcurrencyToken);

            if (
                assessment.WorkflowState ==
                    AssessmentWorkflowStates.Approved &&
                assessment.IsFinalized)
            {
                return Result(assessment);
            }

            if (assessment.WorkflowState !=
                AssessmentWorkflowStates.UnderReview)
            {
                throw Validation(
                    "assessment.workflow.review_required",
                    "Assessment must be UnderReview before approval.");
            }

            if (assessment.IsFinalized)
            {
                throw Validation(
                    "assessment.workflow.finalization_inconsistent",
                    "Assessment finalization state is inconsistent with its workflow state.");
            }

            var now =
                DateTime.UtcNow;

            assessment.IsFinalized = true;

            assessment.FinalizedAtUtc = now;

            assessment.FinalizedByUserId =
                command.Actor.UserId;

            ApplyTransition(
                assessment,
                command.TargetOrganizationId,
                AssessmentWorkflowStates.Approved,
                AssessmentWorkflowTransitionTypes.Approve,
                command.Reason,
                command.Comment,
                command.Actor,
                now);

            await SaveAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(
                    cancellationToken);
            }

            return Result(assessment);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<AssessmentWorkflowResult>
        ReopenAsync(
            ReopenAssessmentWorkflowCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        if (string.IsNullOrWhiteSpace(
                command.Reason))
        {
            throw Validation(
                "assessment.workflow.reopen_reason_required",
                "Reopening an approved assessment requires a reason.");
        }

        var assessment =
            await GetAssessmentAsync(
                command.AssessmentId,
                cancellationToken);

        EnsureToken(
            assessment,
            command.ExpectedConcurrencyToken);

        if (
            assessment.WorkflowState !=
                AssessmentWorkflowStates.Approved ||
            !assessment.IsFinalized)
        {
            throw Validation(
                "assessment.workflow.approved_required",
                "Only an approved finalized assessment can be reopened.");
        }

        var now =
            DateTime.UtcNow;

        assessment.IsFinalized = false;

        assessment.ReopenedAtUtc = now;

        assessment.ReopenedByUserId =
            command.Actor.UserId;

        assessment.VersionNumber =
            checked(
                assessment.VersionNumber + 1);

        ApplyTransition(
            assessment,
            command.TargetOrganizationId,
            AssessmentWorkflowStates.InProgress,
            AssessmentWorkflowTransitionTypes.Reopen,
            command.Reason,
            command.Comment,
            command.Actor,
            now);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<AssessmentWorkflowResult>
        ArchiveAsync(
            ArchiveAssessmentWorkflowCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        var assessment =
            await GetAssessmentAsync(
                command.AssessmentId,
                cancellationToken);

        EnsureToken(
            assessment,
            command.ExpectedConcurrencyToken);

        if (assessment.WorkflowState ==
            AssessmentWorkflowStates.Archived)
        {
            return Result(assessment);
        }

        var previous =
            assessment.WorkflowState;

        assessment.ArchivedFromWorkflowState =
            previous;

        ApplyTransition(
            assessment,
            command.TargetOrganizationId,
            AssessmentWorkflowStates.Archived,
            AssessmentWorkflowTransitionTypes.Archive,
            command.Reason,
            null,
            command.Actor);

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    public async Task<AssessmentWorkflowResult>
        RestoreAsync(
            RestoreAssessmentWorkflowCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ValidateActor(command.Actor);

        var assessment =
            await GetAssessmentAsync(
                command.AssessmentId,
                cancellationToken);

        EnsureToken(
            assessment,
            command.ExpectedConcurrencyToken);

        if (assessment.WorkflowState !=
            AssessmentWorkflowStates.Archived)
        {
            throw Validation(
                "assessment.workflow.archived_required",
                "Only an archived assessment can be restored.");
        }

        var restoreState =
            string.IsNullOrWhiteSpace(
                assessment.ArchivedFromWorkflowState)
                ? AssessmentWorkflowStates.InProgress
                : assessment.ArchivedFromWorkflowState;

        if (
            restoreState ==
                AssessmentWorkflowStates.Archived ||
            !AssessmentWorkflowStateMachine.IsKnown(
                restoreState))
        {
            restoreState =
                AssessmentWorkflowStates.InProgress;
        }

        ApplyTransition(
            assessment,
            command.TargetOrganizationId,
            restoreState,
            AssessmentWorkflowTransitionTypes.Restore,
            command.Reason,
            null,
            command.Actor);

        assessment.ArchivedFromWorkflowState =
            null;

        await SaveAsync(cancellationToken);

        return Result(assessment);
    }

    private async Task<Assessment>
        GetAssessmentAsync(
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        return
            await _db.Assessments
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            assessmentId,
                    cancellationToken)
            ??
            throw Validation(
                "assessment.workflow.not_found",
                "Assessment was not found.");
    }

    private void ApplyTransition(
        Assessment assessment,
        Guid targetOrganizationId,
        string targetState,
        string transitionType,
        string? reason,
        string? comment,
        DefinitionActorContext actor,
        DateTime? occurredAtUtc = null)
    {
        var now =
            occurredAtUtc ??
            DateTime.UtcNow;

        var fromState =
            assessment.WorkflowState;

        assessment.WorkflowSequenceNumber =
            checked(
                assessment.WorkflowSequenceNumber + 1);

        assessment.WorkflowState =
            targetState;

        assessment.WorkflowStateChangedAtUtc =
            now;

        assessment.UpdatedAtUtc =
            now;

        assessment.UpdatedByUserId =
            actor.UserId;

        assessment.ConcurrencyToken =
            Guid.NewGuid();

        _db.AssessmentWorkflowTransitions.Add(
            new AssessmentWorkflowTransition
            {
                AssessmentId =
                    assessment.Id,

                SequenceNumber =
                    assessment.WorkflowSequenceNumber,

                FromState =
                    fromState,

                ToState =
                    targetState,

                TransitionType =
                    transitionType,

                Reason =
                    Normalize(reason),

                Comment =
                    Normalize(comment),

                UserId =
                    actor.UserId,

                TargetOrganizationId =
                    targetOrganizationId,

                ActorOrganizationId =
                    actor.ActorOrganizationId,

                AccessPath =
                    actor.AccessPath!,

                Designation =
                    actor.Designation,

                AccessGrantId =
                    actor.AccessGrantId,

                OccurredAtUtc =
                    now
            });
    }

    private async Task SaveAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AssessmentWorkflowConcurrencyException(
                "Assessment workflow changed during the operation.");
        }
    }

    private static void EnsureToken(
        Assessment assessment,
        Guid expectedToken)
    {
        if (assessment.ConcurrencyToken !=
            expectedToken)
        {
            throw new AssessmentWorkflowConcurrencyException(
                "Assessment was modified by another operation.");
        }
    }

    private static void ValidateActor(
        DefinitionActorContext actor)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (string.IsNullOrWhiteSpace(
                actor.AccessPath))
        {
            throw Validation(
                "assessment.workflow.actor_invalid",
                "Assessment workflow operations require an attributed security context.");
        }
    }

    private static AssessmentWorkflowResult Result(
        Assessment assessment)
    {
        var transitions =
            assessment.WorkflowState ==
                AssessmentWorkflowStates.Approved
                ? Array.Empty<string>()
                : AssessmentWorkflowStateMachine
                    .GetAllowedTransitions(
                        assessment.WorkflowState);

        return new AssessmentWorkflowResult(
            assessment.Id,
            assessment.WorkflowState,
            assessment.WorkflowSequenceNumber,
            assessment.IsFinalized,
            assessment.VersionNumber,
            assessment.ConcurrencyToken,
            assessment.WorkflowStateChangedAtUtc,
            transitions);
    }

    private static AssessmentWorkflowValidationException
        Validation(
            string code,
            string message)
    {
        return new AssessmentWorkflowValidationException(
            code,
            message);
    }

    private static string? Normalize(
        string? value)
    {
        return
            string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();
    }
}