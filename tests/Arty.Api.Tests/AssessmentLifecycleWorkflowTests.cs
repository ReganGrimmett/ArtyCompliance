using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentLifecycleWorkflowTests
{
    [Fact]
    public void Preparation_To_QaSubmitted_IsAllowed()
    {
        Assert.True(
            AssessmentLifecycleTransitions.CanTransition(
                AssessmentLifecycleStatuses.Preparation,
                AssessmentLifecycleStatuses.QaSubmitted));
    }


    [Fact]
    public void Preparation_To_Execution_IsRejected()
    {
        Assert.False(
            AssessmentLifecycleTransitions.CanTransition(
                AssessmentLifecycleStatuses.Preparation,
                AssessmentLifecycleStatuses.Execution));
    }


    [Fact]
    public void QaReview_To_Returned_IsAllowed()
    {
        Assert.True(
            AssessmentLifecycleTransitions.CanTransition(
                AssessmentLifecycleStatuses.QaReview,
                AssessmentLifecycleStatuses.Returned));
    }


    [Fact]
    public async Task TransitionAsync_UpdatesAssessmentAndCreatesHistory()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        await using var db =
            new TenantDbContext(options);

        var assessment =
            new Assessment
            {
                Status =
                    AssessmentLifecycleStatuses.Preparation
            };

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            new AssessmentLifecycleTenantService(db);

        await service.TransitionAsync(
            assessment.Id,
            AssessmentLifecycleStatuses.QaSubmitted,
            Guid.NewGuid(),
            "Submitted for QA",
            CancellationToken.None);

        var updated =
            await db.Assessments
                .SingleAsync(
                    x => x.Id == assessment.Id);

        var history =
            await db.AssessmentLifecycleTransitionHistories
                .SingleAsync(
                    x => x.AssessmentId == assessment.Id);

        Assert.Equal(
            AssessmentLifecycleStatuses.QaSubmitted,
            updated.Status);

        Assert.Equal(
            AssessmentLifecycleStatuses.Preparation,
            history.FromStatus);

        Assert.Equal(
            AssessmentLifecycleStatuses.QaSubmitted,
            history.ToStatus);
    }
}
