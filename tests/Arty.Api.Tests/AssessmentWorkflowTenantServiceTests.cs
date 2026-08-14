using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Assessments;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class AssessmentWorkflowTenantServiceTests
{
    [Fact]
    public async Task InProgress_CanEnterReview()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);
        var service =
            new AssessmentWorkflowTenantService(db);

        var result =
            await service.TransitionAsync(
                new TransitionAssessmentWorkflowCommand(
                    Guid.NewGuid(),
                    assessment.Id,
                    assessment.ConcurrencyToken,
                    AssessmentWorkflowStates.UnderReview,
                    null,
                    null,
                    Actor()));

        Assert.Equal(
            AssessmentWorkflowStates.UnderReview,
            result.WorkflowState);

        Assert.Single(
            db.AssessmentWorkflowTransitions);
    }

    [Fact]
    public async Task DirectApprovalFromInProgress_IsRejected()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);
        var service =
            new AssessmentWorkflowTenantService(db);

        await Assert.ThrowsAsync<
            AssessmentWorkflowValidationException>(
                () =>
                    service.ApproveAsync(
                        new ApproveAssessmentWorkflowCommand(
                            Guid.NewGuid(),
                            assessment.Id,
                            assessment.ConcurrencyToken,
                            null,
                            null,
                            Actor())));
    }

    [Fact]
    public async Task Approval_FinalizesAssessment()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);
        var service =
            new AssessmentWorkflowTenantService(db);

        var review =
            await service.TransitionAsync(
                new TransitionAssessmentWorkflowCommand(
                    Guid.NewGuid(),
                    assessment.Id,
                    assessment.ConcurrencyToken,
                    AssessmentWorkflowStates.UnderReview,
                    null,
                    null,
                    Actor()));

        var approved =
            await service.ApproveAsync(
                new ApproveAssessmentWorkflowCommand(
                    Guid.NewGuid(),
                    assessment.Id,
                    review.ConcurrencyToken,
                    "Ready for approval.",
                    null,
                    Actor()));

        Assert.True(
            approved.IsFinalized);

        Assert.Equal(
            AssessmentWorkflowStates.Approved,
            approved.WorkflowState);

        Assert.NotNull(
            assessment.FinalizedAtUtc);
    }

    [Fact]
    public async Task Reopen_RequiresReasonAndIncrementsVersion()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);

        assessment.WorkflowState =
            AssessmentWorkflowStates.Approved;

        assessment.IsFinalized = true;

        assessment.FinalizedAtUtc =
            DateTime.UtcNow;

        assessment.WorkflowSequenceNumber =
            1;

        db.AssessmentWorkflowTransitions.Add(
            new AssessmentWorkflowTransition
            {
                AssessmentId =
                    assessment.Id,

                SequenceNumber =
                    1,

                FromState =
                    AssessmentWorkflowStates.UnderReview,

                ToState =
                    AssessmentWorkflowStates.Approved,

                TransitionType =
                    AssessmentWorkflowTransitionTypes.Approve,

                TargetOrganizationId =
                    Guid.NewGuid(),

                AccessPath =
                    "DirectMember"
            });

        await db.SaveChangesAsync();

        var initialVersion =
            assessment.VersionNumber;

        var service =
            new AssessmentWorkflowTenantService(db);

        var result =
            await service.ReopenAsync(
                new ReopenAssessmentWorkflowCommand(
                    Guid.NewGuid(),
                    assessment.Id,
                    assessment.ConcurrencyToken,
                    "Additional evidence required.",
                    null,
                    Actor()));

        Assert.False(
            result.IsFinalized);

        Assert.Equal(
            initialVersion + 1,
            result.VersionNumber);

        Assert.Equal(
            AssessmentWorkflowStates.InProgress,
            result.WorkflowState);
    }

    [Fact]
    public async Task RejectedAssessment_CanReturnToReview()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);

        var targetOrganizationId =
            Guid.NewGuid();

        var actor =
            Actor();

        var service =
            new AssessmentWorkflowTenantService(db);

        var underReview =
            await service.TransitionAsync(
                new TransitionAssessmentWorkflowCommand(
                    targetOrganizationId,
                    assessment.Id,
                    assessment.ConcurrencyToken,
                    AssessmentWorkflowStates.UnderReview,
                    "Initial review.",
                    null,
                    actor));

        var rejected =
            await service.TransitionAsync(
                new TransitionAssessmentWorkflowCommand(
                    targetOrganizationId,
                    assessment.Id,
                    underReview.ConcurrencyToken,
                    AssessmentWorkflowStates.Rejected,
                    "Changes required.",
                    null,
                    actor));

        Assert.Equal(
            AssessmentWorkflowStates.Rejected,
            rejected.WorkflowState);

        var result =
            await service.TransitionAsync(
                new TransitionAssessmentWorkflowCommand(
                    targetOrganizationId,
                    assessment.Id,
                    rejected.ConcurrencyToken,
                    AssessmentWorkflowStates.UnderReview,
                    "Resubmitted for review.",
                    null,
                    actor));

        Assert.Equal(
            AssessmentWorkflowStates.UnderReview,
            result.WorkflowState);

        var transitions =
            await db.AssessmentWorkflowTransitions
                .OrderBy(x => x.SequenceNumber)
                .ToListAsync();

        Assert.Equal(
            3,
            transitions.Count);

        Assert.Equal(
            AssessmentWorkflowStates.Rejected,
            transitions[1].ToState);

        Assert.Equal(
            AssessmentWorkflowStates.UnderReview,
            transitions[2].ToState);
    }


    [Fact]
    public async Task ArchiveAndRestore_PreservePriorState()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);
        var service =
            new AssessmentWorkflowTenantService(db);

        var archived =
            await service.ArchiveAsync(
                new ArchiveAssessmentWorkflowCommand(
                    Guid.NewGuid(),
                    assessment.Id,
                    assessment.ConcurrencyToken,
                    "Historical assessment.",
                    Actor()));

        Assert.Equal(
            AssessmentWorkflowStates.Archived,
            archived.WorkflowState);

        var restored =
            await service.RestoreAsync(
                new RestoreAssessmentWorkflowCommand(
                    Guid.NewGuid(),
                    assessment.Id,
                    archived.ConcurrencyToken,
                    null,
                    Actor()));

        Assert.Equal(
            AssessmentWorkflowStates.InProgress,
            restored.WorkflowState);
    }

    [Fact]
    public async Task StaleConcurrencyToken_IsRejected()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);
        var service =
            new AssessmentWorkflowTenantService(db);

        await Assert.ThrowsAsync<
            AssessmentWorkflowConcurrencyException>(
                () =>
                    service.TransitionAsync(
                        new TransitionAssessmentWorkflowCommand(
                            Guid.NewGuid(),
                            assessment.Id,
                            Guid.NewGuid(),
                            AssessmentWorkflowStates.UnderReview,
                            null,
                            null,
                            Actor())));
    }

    [Fact]
    public async Task Transition_PreservesActorAttribution()
    {
        await using var db = CreateDb();
        var assessment = await SeedAsync(db);
        var actor = Actor();
        var targetOrganizationId =
            Guid.NewGuid();

        var service =
            new AssessmentWorkflowTenantService(db);

        await service.TransitionAsync(
            new TransitionAssessmentWorkflowCommand(
                targetOrganizationId,
                assessment.Id,
                assessment.ConcurrencyToken,
                AssessmentWorkflowStates.UnderReview,
                "Review started.",
                null,
                actor));

        var transition =
            await db.AssessmentWorkflowTransitions
                .SingleAsync();

        Assert.Equal(
            targetOrganizationId,
            transition.TargetOrganizationId);

        Assert.Equal(
            actor.ActorOrganizationId,
            transition.ActorOrganizationId);

        Assert.Equal(
            actor.AccessPath,
            transition.AccessPath);

        Assert.Equal(
            actor.AccessGrantId,
            transition.AccessGrantId);
    }

    private static async Task<Assessment>
        SeedAsync(
            TenantDbContext db)
    {
        var assessment =
            new Assessment
            {
                Name =
                    "Workflow Test",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "2",

                AssessmentType =
                    "Self",

                Status =
                    "In Progress",

                WorkflowState =
                    AssessmentWorkflowStates.InProgress
            };

        db.Assessments.Add(assessment);

        await db.SaveChangesAsync();

        return assessment;
    }

    private static DefinitionActorContext Actor()
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "DirectMember",
            null,
            null);
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }
}