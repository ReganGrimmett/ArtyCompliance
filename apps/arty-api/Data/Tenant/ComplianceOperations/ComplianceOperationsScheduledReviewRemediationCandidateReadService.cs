using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P =
    Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ComplianceOperationsScheduledReviewRemediationCandidatesResponse(
        Guid ScheduledReviewId,
        Guid ScheduledReviewItemId,
        string ScopeKey,
        IReadOnlyList<string> AvailableKinds,
        IReadOnlyList<
            ComplianceOperationsChangeReviewRemediationCandidate>
            Items);

public sealed class
    ComplianceOperationsScheduledReviewRemediationCandidateReadService
{
    private const int MaximumSearchLength =
        200;

    private const int MaximumTake =
        50;

    private readonly ICurrentSecurityContext
        _securityContext;

    public ComplianceOperationsScheduledReviewRemediationCandidateReadService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<
        ComplianceOperationsScheduledReviewRemediationCandidatesResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid scheduledReviewId,
            Guid scheduledReviewItemId,
            string? search,
            int take = 25,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (
            targetOrganizationId == Guid.Empty ||
            scheduledReviewId == Guid.Empty ||
            scheduledReviewItemId == Guid.Empty)
        {
            throw Validation(
                "scheduled-review.remediation-candidates.identity-invalid",
                "A valid target Organization, Scheduled Review, and Scheduled Review item are required.");
        }

        if (
            take < 1 ||
            take > MaximumTake)
        {
            throw Validation(
                "scheduled-review.remediation-candidates.take-invalid",
                $"Remediation candidate take must be between 1 and {MaximumTake}.");
        }

        var normalizedSearch =
            string.IsNullOrWhiteSpace(
                search)
                ? null
                : search.Trim();

        if (
            normalizedSearch?.Length >
            MaximumSearchLength)
        {
            throw Validation(
                "scheduled-review.remediation-candidates.search-invalid",
                $"Remediation candidate search cannot exceed {MaximumSearchLength} characters.");
        }

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "scheduled-review.security.context-required",
                    "An active security context is required.");

        if (
            current.TargetOrganizationId !=
            targetOrganizationId)
        {
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "scheduled-review.security.target-mismatch",
                    "The Scheduled Review target is not available in the active security context.");
        }

        var review =
            await db
                .Set<ComplianceScheduledReview>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scheduledReviewId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "scheduled-review.not-found",
                    "The Scheduled Review was not found.");

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    current.Permissions,
                    P.ScheduledReviews.Execute,
                    review.ScopeKey))
        {
            throw Forbidden(
                "scheduled-review.security.subject-denied",
                "The active security context is not authorized to certify the Scheduled Review subject area.");
        }

        if (
            !string.Equals(
                review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .Pending,
                StringComparison.Ordinal) &&
            !string.Equals(
                review.Status,
                ComplianceOperationsScheduledReviewStatuses
                    .InProgress,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.remediation-candidates.review-not-mutable",
                "Remediation candidates are available only while the Scheduled Review is pending or in progress.");
        }

        var item =
            await db
                .Set<ComplianceScheduledReviewItem>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            scheduledReviewItemId &&
                        value.ScheduledReviewId ==
                            review.Id &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsScheduledReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "scheduled-review.item.not-found",
                    "The Scheduled Review item was not found.");

        if (
            !string.Equals(
                item.ScopeKey,
                review.ScopeKey,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.item.scope-mismatch",
                "The Scheduled Review item scope does not match its review.");
        }

        if (
            !string.Equals(
                item.Disposition,
                ComplianceOperationsScheduledReviewItemDispositions
                    .Pending,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "scheduled-review.remediation-candidates.item-not-pending",
                "Remediation candidates are available only for pending Scheduled Review items.");
        }

        var availableKinds =
            new List<string>();

        var candidates =
            new List<
                ComplianceOperationsChangeReviewRemediationCandidate>();

        if (
            current.Permissions.Contains(
                ArtyPermissions.Work.View,
                StringComparer.Ordinal))
        {
            availableKinds.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Task);

            candidates.AddRange(
                await ComplianceOperationsChangeReviewRemediationCandidateReadService
                    .ListTasksAsync(
                        db,
                        normalizedSearch,
                        take,
                        cancellationToken));
        }

        if (
            current.Permissions.Contains(
                ArtyPermissions.Finding.View,
                StringComparer.Ordinal))
        {
            availableKinds.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Finding);

            candidates.AddRange(
                await ComplianceOperationsChangeReviewRemediationCandidateReadService
                    .ListFindingsAsync(
                        db,
                        normalizedSearch,
                        take,
                        cancellationToken));
        }

        if (
            current.Permissions.Contains(
                ArtyPermissions.Poam.View,
                StringComparer.Ordinal))
        {
            availableKinds.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Poam);

            candidates.AddRange(
                await ComplianceOperationsChangeReviewRemediationCandidateReadService
                    .ListPoamItemsAsync(
                        db,
                        normalizedSearch,
                        take,
                        cancellationToken));
        }

        var items =
            candidates
                .OrderBy(
                    value =>
                        value.Reference,
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(
                    value =>
                        value.Title,
                    StringComparer.OrdinalIgnoreCase)
                .ThenBy(
                    value =>
                        value.Kind,
                    StringComparer.Ordinal)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(
                    take)
                .ToArray();

        return new(
            review.Id,
            item.Id,
            review.ScopeKey,
            availableKinds.ToArray(),
            items);
    }

    private static
        ComplianceOperationsScheduledReviewLifecycleException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private static
        ComplianceOperationsScheduledReviewLifecycleException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static
        ComplianceOperationsScheduledReviewLifecycleException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);
}