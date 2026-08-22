using System.Text.Json;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.Ssp;
using Arty.Application.Assurance;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assurance;

public sealed class AssessmentAssuranceTenantService
{
    private readonly ICurrentSecurityContext
        _securityContext;

    public AssessmentAssuranceTenantService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<
        IReadOnlyList<AssessmentAssuranceReview>>
        ListReviewsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.View);

        return await db.AssessmentAssuranceReviews
            .AsNoTracking()
            .Where(
                x =>
                    x.AssessmentId ==
                        assessmentId)
            .OrderByDescending(x => x.OpenedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<AssessmentAssuranceReview>
        GetReviewAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.View);

        return await RequireReviewAsync(
            db,
            assessmentId,
            reviewId,
            tracking: false,
            cancellationToken);
    }

    public async Task<AssessmentAssuranceReview>
        CreateReviewAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CreateAssessmentAssuranceReviewRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.Manage);

        var reviewKey =
            RequireText(
                request.ReviewKey,
                nameof(request.ReviewKey),
                150);

        var reviewType =
            RequireText(
                request.ReviewType,
                nameof(request.ReviewType),
                100);

        var title =
            RequireText(
                request.Title,
                nameof(request.Title),
                500);

        var duplicate =
            await db.AssessmentAssuranceReviews
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        x.ReviewKey ==
                            reviewKey,
                    cancellationToken);

        if (duplicate)
        {
            throw Conflict(
                "assurance.review.key_exists",
                "An Assurance review with this key already exists for the Assessment.");
        }

        var review =
            new AssessmentAssuranceReview
            {
                AssessmentId =
                    assessmentId,

                ReviewKey =
                    reviewKey,

                ReviewType =
                    reviewType,

                Title =
                    title,

                Notes =
                    OptionalText(
                        request.Notes,
                        8000),

                Status =
                    AssuranceReviewStates.Open,

                OpenedByUserId =
                    current.UserId,

                OpenedActorOrganizationId =
                    current.ActorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                OpenedAccessPath =
                    current.AccessPath.ToString(),

                OpenedDesignation =
                    current.Designation?.ToString(),

                OpenedAccessGrantId =
                    current.AccessGrantId,

                OpenedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AssessmentAssuranceReviews.Add(
            review);

        AddHistory(
            db,
            review,
            observation: null,
            current,
            "ReviewCreated",
            fromState: null,
            toState: review.Status,
            detail: new
            {
                review.ReviewKey,
                review.ReviewType
            });

        await SaveAsync(
            db,
            cancellationToken);

        return review;
    }

    public async Task<AssessmentAssuranceReview>
        TransitionReviewAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            TransitionAssessmentAssuranceReviewRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.Review);

        var review =
            await RequireReviewAsync(
                db,
                assessmentId,
                reviewId,
                tracking: true,
                cancellationToken);

        RequireConcurrency(
            review.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        var targetState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        if (!AssuranceReviewStates.All.Contains(
                targetState))
        {
            throw Validation(
                "assurance.review.state_invalid",
                "The requested Assurance review state is invalid.");
        }

        if (!AssuranceRules.CanTransitionReview(
                review.Status,
                targetState))
        {
            throw Conflict(
                "assurance.review.transition_invalid",
                $"Assurance review cannot transition from '{review.Status}' to '{targetState}'.");
        }

        if (
            string.Equals(
                targetState,
                AssuranceReviewStates.Cancelled,
                StringComparison.Ordinal) &&
            !current.HasPermission(
                ArtyPermissions.Assurance.Manage))
        {
            throw Forbidden(
                "assurance.review.cancel_forbidden",
                "Cancelling an Assurance review requires assurance.manage.");
        }

        if (
            string.Equals(
                targetState,
                AssuranceReviewStates.Completed,
                StringComparison.Ordinal))
        {
            var hasBlockingObservations =
                await db.AssessmentAssuranceObservations
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.ReviewId == review.Id &&
                            (
                                x.Status ==
                                    AssuranceObservationStates.Open ||
                                x.Status ==
                                    AssuranceObservationStates.Acknowledged
                            ),
                        cancellationToken);

            if (hasBlockingObservations)
            {
                throw Conflict(
                    "assurance.review.blocking_observations",
                    "All open or acknowledged Assurance observations must be resolved or withdrawn before review completion.");
            }
        }

        var previousState =
            review.Status;

        review.Status =
            targetState;

        review.UpdatedAtUtc =
            DateTime.UtcNow;

        review.ConcurrencyToken =
            Guid.NewGuid();

        if (
            string.Equals(
                targetState,
                AssuranceReviewStates.Completed,
                StringComparison.Ordinal))
        {
            review.CompletedByUserId =
                current.UserId;

            review.CompletedAtUtc =
                DateTime.UtcNow;
        }

        if (
            string.Equals(
                targetState,
                AssuranceReviewStates.Cancelled,
                StringComparison.Ordinal))
        {
            review.CancelledByUserId =
                current.UserId;

            review.CancelledAtUtc =
                DateTime.UtcNow;
        }

        AddHistory(
            db,
            review,
            observation: null,
            current,
            "ReviewTransition",
            previousState,
            targetState,
            new
            {
                Comment =
                    OptionalText(
                        request.Comment,
                        4000)
            });

        await SaveAsync(
            db,
            cancellationToken);

        return review;
    }

    public async Task<
        IReadOnlyList<AssessmentAssuranceObservation>>
        ListObservationsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.View);

        await RequireReviewAsync(
            db,
            assessmentId,
            reviewId,
            tracking: false,
            cancellationToken);

        return await db
            .AssessmentAssuranceObservations
            .AsNoTracking()
            .Where(x => x.ReviewId == reviewId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<AssessmentAssuranceObservation>
        CreateObservationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            CreateAssessmentAssuranceObservationRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.Review);

        var review =
            await RequireReviewAsync(
                db,
                assessmentId,
                reviewId,
                tracking: false,
                cancellationToken);

        RequireReviewMutable(review);

        var targetType =
            RequireText(
                request.TargetType,
                nameof(request.TargetType),
                100);

        if (!AssuranceTargetTypes.Allowed.Contains(
                targetType))
        {
            throw Validation(
                "assurance.observation.target_type_invalid",
                "The requested Assurance target type is not permitted.");
        }

        await ValidateTargetAsync(
            db,
            assessmentId,
            targetType,
            request.TargetId,
            request.TargetVersionId,
            cancellationToken);

        var observation =
            new AssessmentAssuranceObservation
            {
                ReviewId =
                    review.Id,

                AssessmentId =
                    assessmentId,

                ReferenceCode =
                    $"OBS-{Guid.NewGuid():N}",

                TargetType =
                    targetType,

                TargetId =
                    request.TargetId,

                TargetVersionId =
                    request.TargetVersionId,

                Category =
                    RequireText(
                        request.Category,
                        nameof(request.Category),
                        100),

                SeverityKey =
                    OptionalText(
                        request.SeverityKey,
                        100),

                Title =
                    RequireText(
                        request.Title,
                        nameof(request.Title),
                        500),

                Body =
                    RequireText(
                        request.Body,
                        nameof(request.Body),
                        12000),

                Status =
                    AssuranceObservationStates.Open,

                CreatedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                CreatedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.AssessmentAssuranceObservations.Add(
            observation);

        AddHistory(
            db,
            review,
            observation,
            current,
            "ObservationCreated",
            fromState: null,
            toState: observation.Status,
            detail: new
            {
                observation.TargetType,
                observation.TargetId,
                observation.TargetVersionId,
                observation.Category,
                observation.SeverityKey
            });

        await SaveAsync(
            db,
            cancellationToken);

        return observation;
    }

    public async Task<AssessmentAssuranceObservation>
        TransitionObservationAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            Guid observationId,
            TransitionAssessmentAssuranceObservationRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.Review);

        var review =
            await RequireReviewAsync(
                db,
                assessmentId,
                reviewId,
                tracking: false,
                cancellationToken);

        RequireReviewMutable(review);

        var observation =
            await db.AssessmentAssuranceObservations
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == observationId &&
                        x.ReviewId == reviewId &&
                        x.AssessmentId ==
                            assessmentId,
                    cancellationToken)
                ?? throw NotFound(
                    "assurance.observation.not_found",
                    "Assurance observation was not found.");

        RequireConcurrency(
            observation.ConcurrencyToken,
            request.ExpectedConcurrencyToken);

        var targetState =
            RequireText(
                request.ToState,
                nameof(request.ToState),
                50);

        if (
            !AssuranceObservationStates.All.Contains(
                targetState) ||
            !AssuranceRules.CanTransitionObservation(
                observation.Status,
                targetState))
        {
            throw Conflict(
                "assurance.observation.transition_invalid",
                $"Assurance observation cannot transition from '{observation.Status}' to '{targetState}'.");
        }

        if (
            string.Equals(
                targetState,
                AssuranceObservationStates.Withdrawn,
                StringComparison.Ordinal) &&
            observation.CreatedByUserId !=
                current.UserId &&
            !current.HasPermission(
                ArtyPermissions.Assurance.Manage))
        {
            throw Forbidden(
                "assurance.observation.withdraw_forbidden",
                "Only the observation creator or an Assurance manager may withdraw this observation.");
        }

        var resolution =
            OptionalText(
                request.Resolution,
                8000);

        if (
            string.Equals(
                targetState,
                AssuranceObservationStates.Resolved,
                StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(resolution))
        {
            throw Validation(
                "assurance.observation.resolution_required",
                "Resolving an Assurance observation requires a resolution.");
        }

        var previousState =
            observation.Status;

        observation.Status =
            targetState;

        observation.Resolution =
            resolution;

        observation.UpdatedByUserId =
            current.UserId;

        observation.UpdatedAtUtc =
            DateTime.UtcNow;

        observation.ConcurrencyToken =
            Guid.NewGuid();

        if (
            string.Equals(
                targetState,
                AssuranceObservationStates.Resolved,
                StringComparison.Ordinal))
        {
            observation.ResolvedByUserId =
                current.UserId;

            observation.ResolvedAtUtc =
                DateTime.UtcNow;
        }

        if (
            string.Equals(
                targetState,
                AssuranceObservationStates.Withdrawn,
                StringComparison.Ordinal))
        {
            observation.WithdrawnByUserId =
                current.UserId;

            observation.WithdrawnAtUtc =
                DateTime.UtcNow;
        }

        AddHistory(
            db,
            review,
            observation,
            current,
            "ObservationTransition",
            previousState,
            targetState,
            new
            {
                Resolution =
                    resolution
            });

        await SaveAsync(
            db,
            cancellationToken);

        return observation;
    }

    public async Task<
        IReadOnlyList<AssessmentAssuranceComment>>
        ListCommentsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.View);

        await RequireReviewAsync(
            db,
            assessmentId,
            reviewId,
            tracking: false,
            cancellationToken);

        return await db.AssessmentAssuranceComments
            .AsNoTracking()
            .Where(x => x.ReviewId == reviewId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<AssessmentAssuranceComment>
        AddCommentAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            CreateAssessmentAssuranceCommentRequest
                request,
            CancellationToken cancellationToken =
                default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.Comment);

        var review =
            await RequireReviewAsync(
                db,
                assessmentId,
                reviewId,
                tracking: false,
                cancellationToken);

        RequireReviewMutable(review);

        if (request.ObservationId.HasValue)
        {
            var observationExists =
                await db
                    .AssessmentAssuranceObservations
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Id ==
                                request.ObservationId.Value &&
                            x.ReviewId == reviewId &&
                            x.AssessmentId ==
                                assessmentId,
                        cancellationToken);

            if (!observationExists)
            {
                throw NotFound(
                    "assurance.comment.observation_not_found",
                    "The comment observation was not found in this Assurance review.");
            }
        }

        var comment =
            new AssessmentAssuranceComment
            {
                ReviewId =
                    reviewId,

                ObservationId =
                    request.ObservationId,

                AssessmentId =
                    assessmentId,

                Body =
                    RequireText(
                        request.Body,
                        nameof(request.Body),
                        12000),

                CreatedByUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                CreatedAtUtc =
                    DateTime.UtcNow
            };

        db.AssessmentAssuranceComments.Add(
            comment);

        AddHistory(
            db,
            review,
            observation: null,
            current,
            "CommentAdded",
            fromState: null,
            toState: null,
            detail: new
            {
                comment.Id,
                comment.ObservationId
            });

        await SaveAsync(
            db,
            cancellationToken);

        return comment;
    }

    public async Task<
        IReadOnlyList<AssessmentAssuranceHistory>>
        ListHistoryAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid reviewId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireContextAndAssessmentAsync(
                db,
                organizationId,
                assessmentId,
                cancellationToken);

        RequirePermission(
            current,
            ArtyPermissions.Assurance.View);

        await RequireReviewAsync(
            db,
            assessmentId,
            reviewId,
            tracking: false,
            cancellationToken);

        return await db.AssessmentAssuranceHistory
            .AsNoTracking()
            .Where(x => x.ReviewId == reviewId)
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    private async Task<ActiveSecurityContext>
        RequireContextAndAssessmentAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken)
            ?? throw Forbidden(
                "assurance.context.required",
                "An active security context is required.");

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            throw Forbidden(
                "assurance.context.target_mismatch",
                "The requested Organization does not match the active target Organization.");
        }

        if (
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId)
        {
            throw Forbidden(
                "assurance.context.assessment_mismatch",
                "The active security context is scoped to a different Assessment.");
        }

        var assessmentExists =
            await db.Assessments
                .AsNoTracking()
                .AnyAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (!assessmentExists)
        {
            throw NotFound(
                "assurance.assessment.not_found",
                "Assessment was not found.");
        }

        return current;
    }

    private static async Task<AssessmentAssuranceReview>
        RequireReviewAsync(
            TenantDbContext db,
            Guid assessmentId,
            Guid reviewId,
            bool tracking,
            CancellationToken cancellationToken)
    {
        IQueryable<AssessmentAssuranceReview> query =
            db.AssessmentAssuranceReviews;

        if (!tracking)
        {
            query =
                query.AsNoTracking();
        }

        return await query
            .SingleOrDefaultAsync(
                x =>
                    x.Id == reviewId &&
                    x.AssessmentId ==
                        assessmentId,
                cancellationToken)
            ?? throw NotFound(
                "assurance.review.not_found",
                "Assurance review was not found.");
    }

    private static void RequireReviewMutable(
        AssessmentAssuranceReview review)
    {
        if (
            AssuranceReviewStates.Terminal.Contains(
                review.Status))
        {
            throw Conflict(
                "assurance.review.immutable",
                "Completed or cancelled Assurance reviews are immutable.");
        }
    }

    private static async Task ValidateTargetAsync(
        TenantDbContext db,
        Guid assessmentId,
        string targetType,
        Guid targetId,
        Guid? targetVersionId,
        CancellationToken cancellationToken)
    {
        switch (targetType)
        {
            case AssuranceTargetTypes.Assessment:
            {
                RequireNoVersion(
                    targetVersionId,
                    targetType);

                if (targetId != assessmentId)
                {
                    throw NotFound(
                        "assurance.target.assessment_not_found",
                        "Assurance target Assessment does not match the active Assessment.");
                }

                break;
            }

            case AssuranceTargetTypes.AssessmentNode:
            {
                RequireNoVersion(
                    targetVersionId,
                    targetType);

                var exists =
                    await db.AssessmentFrameworkNodes
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == targetId &&
                                x.AssessmentId ==
                                    assessmentId,
                            cancellationToken);

                RequireTargetExists(
                    exists,
                    targetType);

                break;
            }

            case AssuranceTargetTypes.ArtifactVersion:
            {
                var versionId =
                    RequireVersion(
                        targetVersionId,
                        targetType);

                var artifactExists =
                    await db.Artifacts
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == targetId &&
                                x.AssessmentId ==
                                    assessmentId &&
                                !x.IsDeleted,
                            cancellationToken);

                RequireTargetExists(
                    artifactExists,
                    targetType);

                var versionExists =
                    await db.ArtifactVersions
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == versionId &&
                                x.ArtifactId ==
                                    targetId,
                            cancellationToken);

                RequireTargetExists(
                    versionExists,
                    targetType);

                break;
            }

            case AssuranceTargetTypes.ManagedDocumentVersion:
            {
                var versionId =
                    RequireVersion(
                        targetVersionId,
                        targetType);

                await RequireAssessmentDocumentAsync(
                    db,
                    assessmentId,
                    targetId,
                    cancellationToken);

                var exists =
                    await db.ManagedDocumentVersions
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == versionId &&
                                x.ManagedDocumentId ==
                                    targetId,
                            cancellationToken);

                RequireTargetExists(
                    exists,
                    targetType);

                break;
            }

            case AssuranceTargetTypes.ManagedDocumentRevision:
            {
                var revisionId =
                    RequireVersion(
                        targetVersionId,
                        targetType);

                await RequireAssessmentDocumentAsync(
                    db,
                    assessmentId,
                    targetId,
                    cancellationToken);

                var exists =
                    await db
                        .ManagedDocumentContentRevisions
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == revisionId &&
                                x.ManagedDocumentId ==
                                    targetId,
                            cancellationToken);

                RequireTargetExists(
                    exists,
                    targetType);

                break;
            }

            case AssuranceTargetTypes.SspRevision:
            {
                var revisionId =
                    RequireVersion(
                        targetVersionId,
                        targetType);

                var ssp =
                    await db
                        .AssessmentSystemSecurityPlans
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            x =>
                                x.Id == targetId &&
                                x.AssessmentId ==
                                    assessmentId,
                            cancellationToken)
                    ?? throw NotFound(
                        "assurance.target.ssp_not_found",
                        "Assurance SSP target was not found in this Assessment.");

                var revisionExists =
                    await db
                        .ManagedDocumentContentRevisions
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == revisionId &&
                                x.ManagedDocumentId ==
                                    ssp.ManagedDocumentId,
                            cancellationToken);

                RequireTargetExists(
                    revisionExists,
                    targetType);

                break;
            }

            case AssuranceTargetTypes.Finding:
            {
                RequireNoVersion(
                    targetVersionId,
                    targetType);

                var exists =
                    await db.Set<AssessmentFinding>()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == targetId &&
                                x.AssessmentId ==
                                    assessmentId &&
                                !x.IsArchived,
                            cancellationToken);

                RequireTargetExists(
                    exists,
                    targetType);

                break;
            }

            case AssuranceTargetTypes.Poam:
            {
                RequireNoVersion(
                    targetVersionId,
                    targetType);

                var exists =
                    await db.Set<AssessmentPoamPlan>()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.Id == targetId &&
                                x.AssessmentId ==
                                    assessmentId &&
                                !x.IsArchived,
                            cancellationToken);

                RequireTargetExists(
                    exists,
                    targetType);

                break;
            }

            default:
                throw Validation(
                    "assurance.target.type_invalid",
                    "Unsupported Assurance target type.");
        }
    }

    private static async Task RequireAssessmentDocumentAsync(
        TenantDbContext db,
        Guid assessmentId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var exists =
            await db.ManagedDocuments
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id == documentId &&
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived,
                    cancellationToken);

        RequireTargetExists(
            exists,
            "ManagedDocument");
    }

    private static Guid RequireVersion(
        Guid? targetVersionId,
        string targetType)
    {
        if (!targetVersionId.HasValue)
        {
            throw Validation(
                "assurance.target.version_required",
                $"Assurance target '{targetType}' requires an immutable version or revision identifier.");
        }

        return targetVersionId.Value;
    }

    private static void RequireNoVersion(
        Guid? targetVersionId,
        string targetType)
    {
        if (targetVersionId.HasValue)
        {
            throw Validation(
                "assurance.target.version_not_allowed",
                $"Assurance target '{targetType}' does not accept a version identifier.");
        }
    }

    private static void RequireTargetExists(
        bool exists,
        string targetType)
    {
        if (!exists)
        {
            throw NotFound(
                "assurance.target.not_found",
                $"Assurance target '{targetType}' was not found inside the active Assessment.");
        }
    }

    private static void AddHistory(
        TenantDbContext db,
        AssessmentAssuranceReview review,
        AssessmentAssuranceObservation? observation,
        ActiveSecurityContext current,
        string action,
        string? fromState,
        string? toState,
        object? detail)
    {
        db.AssessmentAssuranceHistory.Add(
            new AssessmentAssuranceHistory
            {
                ReviewId =
                    review.Id,

                ObservationId =
                    observation?.Id,

                AssessmentId =
                    review.AssessmentId,

                Action =
                    action,

                FromState =
                    fromState,

                ToState =
                    toState,

                SnapshotJson =
                    observation is null
                        ? Snapshot(review)
                        : Snapshot(observation),

                DetailJson =
                    detail is null
                        ? null
                        : JsonSerializer.Serialize(
                            detail),

                ActorUserId =
                    current.UserId,

                ActorOrganizationId =
                    current.ActorOrganizationId,

                TargetOrganizationId =
                    current.TargetOrganizationId,

                AccessPath =
                    current.AccessPath.ToString(),

                Designation =
                    current.Designation?.ToString(),

                AccessGrantId =
                    current.AccessGrantId,

                CreatedAtUtc =
                    DateTime.UtcNow
            });
    }

    private static string Snapshot(
        AssessmentAssuranceReview review) =>
        JsonSerializer.Serialize(
            new
            {
                review.Id,
                review.AssessmentId,
                review.ReviewKey,
                review.ReviewType,
                review.Title,
                review.Notes,
                review.Status,
                review.OpenedByUserId,
                review.OpenedActorOrganizationId,
                review.TargetOrganizationId,
                review.OpenedAccessPath,
                review.OpenedDesignation,
                review.OpenedAccessGrantId,
                review.OpenedAtUtc,
                review.CompletedByUserId,
                review.CompletedAtUtc,
                review.CancelledByUserId,
                review.CancelledAtUtc,
                review.UpdatedAtUtc,
                review.ConcurrencyToken
            });

    private static string Snapshot(
        AssessmentAssuranceObservation observation) =>
        JsonSerializer.Serialize(
            new
            {
                observation.Id,
                observation.ReviewId,
                observation.AssessmentId,
                observation.ReferenceCode,
                observation.TargetType,
                observation.TargetId,
                observation.TargetVersionId,
                observation.Category,
                observation.SeverityKey,
                observation.Title,
                observation.Body,
                observation.Status,
                observation.Resolution,
                observation.CreatedByUserId,
                observation.ActorOrganizationId,
                observation.TargetOrganizationId,
                observation.AccessPath,
                observation.Designation,
                observation.AccessGrantId,
                observation.CreatedAtUtc,
                observation.UpdatedByUserId,
                observation.UpdatedAtUtc,
                observation.ResolvedByUserId,
                observation.ResolvedAtUtc,
                observation.WithdrawnByUserId,
                observation.WithdrawnAtUtc,
                observation.ConcurrencyToken
            });

    private static void RequirePermission(
        ActiveSecurityContext current,
        string permission)
    {
        if (!current.HasPermission(permission))
        {
            throw Forbidden(
                "assurance.permission.denied",
                $"The active security context does not grant '{permission}'.");
        }
    }

    private static void RequireConcurrency(
        Guid actual,
        Guid expected)
    {
        if (actual != expected)
        {
            throw Conflict(
                "assurance.concurrency_conflict",
                "Assurance data changed during this operation.");
        }
    }

    private static string RequireText(
        string? value,
        string field,
        int maxLength)
    {
        var normalized =
            value?.Trim();

        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw Validation(
                "assurance.field.required",
                $"{field} is required.");
        }

        if (normalized.Length > maxLength)
        {
            throw Validation(
                "assurance.field.too_long",
                $"{field} exceeds the maximum length of {maxLength}.");
        }

        return normalized;
    }

    private static string? OptionalText(
        string? value,
        int maxLength)
    {
        var normalized =
            string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim();

        if (
            normalized is not null &&
            normalized.Length > maxLength)
        {
            throw Validation(
                "assurance.field.too_long",
                $"A supplied Assurance field exceeds the maximum length of {maxLength}.");
        }

        return normalized;
    }

    private static async Task SaveAsync(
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
            throw Conflict(
                "assurance.concurrency_conflict",
                "Assurance data changed during this operation.");
        }
    }

    private static AssessmentAssuranceTenantException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static AssessmentAssuranceTenantException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static AssessmentAssuranceTenantException
        NotFound(
            string code,
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            code,
            message);

    private static AssessmentAssuranceTenantException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}