using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Services;
using Arty.Application.ComplianceOperations;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Services.ComplianceOperations;

public sealed class ComplianceOperationsReviewsReadApiService
{
    private readonly ComplianceOperationsAccessService
        _access;

    private readonly TenantDbContextResolver
        _resolver;

    public ComplianceOperationsReviewsReadApiService(
        ComplianceOperationsAccessService access,
        TenantDbContextResolver resolver)
    {
        _access =
            access ??
            throw new ArgumentNullException(
                nameof(access));

        _resolver =
            resolver ??
            throw new ArgumentNullException(
                nameof(resolver));
    }

    public async Task<ComplianceOperationsChangeReviewsListResponse>
        ListChangeReviewsAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsChangeReviewsListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        var access =
            await _access.RequireAsync(
                target,
                P.ChangeReviews.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsChangeReviewsReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.UserId,
                access.SecurityContext.Permissions,
                query,
                cancellationToken);
    }

    public async Task<ComplianceOperationsChangeReviewDetailResponse>
        GetChangeReviewDetailAsync(
            ComplianceOperationsTarget target,
            Guid changeReviewId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (changeReviewId == Guid.Empty)
        {
            throw new ComplianceOperationsReviewsReadException(
                400,
                "compliance.change_reviews.id_invalid",
                "A valid Change Review identifier is required.");
        }

        var access =
            await _access.RequireAsync(
                target,
                P.ChangeReviews.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsChangeReviewDetailReadService()
            .GetAsync(
                db,
                target.Id,
                access.SecurityContext.UserId,
                changeReviewId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }

    public async Task<ComplianceOperationsScheduledReviewsListResponse>
        ListScheduledReviewsAsync(
            ComplianceOperationsTarget target,
            ComplianceOperationsScheduledReviewsListQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(query);

        var access =
            await _access.RequireAsync(
                target,
                P.ScheduledReviews.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new ComplianceOperationsScheduledReviewsReadService()
            .ListAsync(
                db,
                target.Id,
                access.SecurityContext.UserId,
                access.SecurityContext.Permissions,
                query,
                cancellationToken);
    }

    public async Task<ComplianceOperationsScheduledReviewDetailResponse>
        GetScheduledReviewDetailAsync(
            ComplianceOperationsTarget target,
            Guid scheduledReviewId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (scheduledReviewId == Guid.Empty)
        {
            throw new ComplianceOperationsReviewsReadException(
                400,
                "compliance.scheduled_reviews.id_invalid",
                "A valid Scheduled Review identifier is required.");
        }

        var access =
            await _access.RequireAsync(
                target,
                P.ScheduledReviews.View,
                cancellationToken);

        await using var db =
            await _resolver.CreateAsync(
                target.Id,
                cancellationToken);

        return await new
            ComplianceOperationsScheduledReviewDetailReadService()
            .GetAsync(
                db,
                target.Id,
                access.SecurityContext.UserId,
                scheduledReviewId,
                access.SecurityContext.Permissions,
                cancellationToken);
    }
}