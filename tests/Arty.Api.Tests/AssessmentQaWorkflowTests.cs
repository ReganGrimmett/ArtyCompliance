using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Assessments;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Assessments;

public sealed class AssessmentQaWorkflowTests
{
    [Fact]
    public void Pending_To_InReview_IsAllowed()
    {
        Assert.True(
            AssessmentQaWorkflow.CanTransition(
                AssessmentQaStatuses.Pending,
                AssessmentQaStatuses.InReview));
    }


    [Fact]
    public void Pending_To_Completed_IsRejected()
    {
        Assert.False(
            AssessmentQaWorkflow.CanTransition(
                AssessmentQaStatuses.Pending,
                AssessmentQaStatuses.Completed));
    }


    [Fact]
    public async Task CompleteReview_ChangesStatus()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        await using var db =
            new TenantDbContext(options);

        var review =
            new AssessmentQaReview
            {
                AssessmentId =
                    Guid.NewGuid(),

                Status =
                    AssessmentQaStatuses.InReview
            };

        db.AssessmentQaReviews.Add(review);

        await db.SaveChangesAsync();

        var service =
            new AssessmentQaTenantService(db);

        await service.CompleteReviewAsync(
            review.Id,
            Guid.NewGuid(),
            CancellationToken.None);

        var updated =
            await db.AssessmentQaReviews
                .SingleAsync(
                    x => x.Id == review.Id);

        Assert.Equal(
            AssessmentQaStatuses.Completed,
            updated.Status);
    }
}
