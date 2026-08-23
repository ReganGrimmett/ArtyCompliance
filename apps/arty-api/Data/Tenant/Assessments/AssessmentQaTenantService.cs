using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed class AssessmentQaTenantService
{
    private readonly TenantDbContext _db;

    public AssessmentQaTenantService(
        TenantDbContext db)
    {
        _db = db;
    }

    public async Task<AssessmentQaReview?> GetAsync(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        return await _db.AssessmentQaReviews
            .Include(x => x.Comments)
            .Include(x => x.Flags)
            .Include(x => x.UpdateRequests)
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.AssessmentId == assessmentId,
                cancellationToken);
    }
    public async Task<AssessmentQaReview> StartReviewAsync(
        Guid assessmentId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var review =
            await _db.AssessmentQaReviews
                .SingleOrDefaultAsync(
                    x => x.AssessmentId == assessmentId,
                    cancellationToken);

        if (review is not null)
        {
            return review;
        }

        review =
            new AssessmentQaReview
            {
                AssessmentId = assessmentId,
                AssignedUserId = userId,
                Status = AssessmentQaStatuses.InReview
            };

        _db.AssessmentQaReviews.Add(review);

        _db.AssessmentQaHistory.Add(
            new AssessmentQaHistory
            {
                AssessmentId = assessmentId,
                ActorUserId = userId,
                Action = "QA_REVIEW_STARTED"
            });

        await _db.SaveChangesAsync(
            cancellationToken);

        return review;
    }


    public async Task CompleteReviewAsync(
        Guid reviewId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var review =
            await _db.AssessmentQaReviews
                .SingleAsync(
                    x => x.Id == reviewId,
                    cancellationToken);

        if (!AssessmentQaWorkflow.CanTransition(
                review.Status,
                AssessmentQaStatuses.Completed))
        {
            throw new InvalidOperationException(
                "Invalid QA workflow transition.");
        }

        review.Status =
            AssessmentQaStatuses.Completed;

        _db.AssessmentQaHistory.Add(
            new AssessmentQaHistory
            {
                AssessmentId =
                    review.AssessmentId,

                ActorUserId =
                    userId,

                Action =
                    "QA_COMPLETED"
            });

        await _db.SaveChangesAsync(
            cancellationToken);
    }


    public async Task ReturnReviewAsync(
        Guid reviewId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var review =
            await _db.AssessmentQaReviews
                .SingleAsync(
                    x => x.Id == reviewId,
                    cancellationToken);

        if (!AssessmentQaWorkflow.CanTransition(
                review.Status,
                AssessmentQaStatuses.Returned))
        {
            throw new InvalidOperationException(
                "Invalid QA workflow transition.");
        }

        review.Status =
            AssessmentQaStatuses.Returned;

        _db.AssessmentQaHistory.Add(
            new AssessmentQaHistory
            {
                AssessmentId =
                    review.AssessmentId,

                ActorUserId =
                    userId,

                Action =
                    "QA_RETURNED"
            });

        await _db.SaveChangesAsync(
            cancellationToken);
    }
    public async Task AddCommentAsync(
        Guid reviewId,
        Guid userId,
        string message,
        CancellationToken cancellationToken)
    {
        _db.AssessmentQaComments.Add(
            new AssessmentQaComment
            {
                AssessmentQaReviewId = reviewId,
                AuthorUserId = userId,
                Message = message
            });

        await _db.SaveChangesAsync(
            cancellationToken);
    }

    public async Task AddFlagAsync(
        Guid reviewId,
        Guid userId,
        string category,
        string description,
        CancellationToken cancellationToken)
    {
        _db.AssessmentQaFlags.Add(
            new AssessmentQaFlag
            {
                AssessmentQaReviewId = reviewId,
                CreatedByUserId = userId,
                Category = category,
                Description = description
            });

        await _db.SaveChangesAsync(
            cancellationToken);
    }
}


