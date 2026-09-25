using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.ComplianceOperations;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed record
    ComplianceOperationsChangeReviewRemediationCandidate(
        string Kind,
        Guid Id,
        string Reference,
        string Title,
        string Status,
        Guid? AssessmentId);

public sealed record
    ComplianceOperationsChangeReviewRemediationCandidatesResponse(
        Guid ChangeReviewId,
        string CategoryKey,
        IReadOnlyList<string> AvailableKinds,
        IReadOnlyList<string> CreatableKinds,
        IReadOnlyList<
            ComplianceOperationsChangeReviewRemediationCandidate>
            Items);

public sealed class
    ComplianceOperationsChangeReviewRemediationCandidateReadService
{
    private const int MaximumSearchLength =
        200;

    private const int MaximumTake =
        50;

    private readonly ICurrentSecurityContext
        _securityContext;

    public ComplianceOperationsChangeReviewRemediationCandidateReadService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<
        ComplianceOperationsChangeReviewRemediationCandidatesResponse>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid changeReviewId,
            string? search,
            int take = 25,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (
            targetOrganizationId == Guid.Empty ||
            changeReviewId == Guid.Empty)
        {
            throw Validation(
                "change-review.remediation-candidates.identity-invalid",
                "A valid target Organization and Change Review are required.");
        }

        if (
            take < 1 ||
            take > MaximumTake)
        {
            throw Validation(
                "change-review.remediation-candidates.take-invalid",
                $"Remediation candidate take must be between 1 and {MaximumTake}.");
        }

        var normalizedSearch =
            string.IsNullOrWhiteSpace(search)
                ? null
                : search.Trim();

        if (
            normalizedSearch?.Length >
            MaximumSearchLength)
        {
            throw Validation(
                "change-review.remediation-candidates.search-invalid",
                $"Remediation candidate search cannot exceed {MaximumSearchLength} characters.");
        }

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status401Unauthorized,
                    "change-review.security.context-missing",
                    "An active security context is required.");

        if (
            current.TargetOrganizationId !=
            targetOrganizationId)
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "change-review.security.target-mismatch",
                    "The Change Review target is not available in the active security context.");
        }

        var review =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            changeReviewId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken)
            ??
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status404NotFound,
                    "change-review.not-found",
                    "The Change Review was not found.");

        if (
            !ComplianceOperationsPermissionCatalog
                .CanAccessSubject(
                    current.Permissions,
                    P.ChangeReviews.Decline,
                    review.CategoryKey))
        {
            throw Forbidden(
                "change-review.security.subject-denied",
                "The active security context is not authorized to decline Change Reviews for this subject area.");
        }

        if (
            !string.Equals(
                review.Status,
                ComplianceOperationsChangeReviewStatuses
                    .Pending,
                StringComparison.Ordinal))
        {
            throw new
                ComplianceOperationsChangeReviewLifecycleException(
                    StatusCodes.Status409Conflict,
                    "change-review.remediation-candidates.review-not-pending",
                    "Remediation candidates are available only while the Change Review is pending.");
        }

        var availableKinds =
            new List<string>();


        var creatableKinds =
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
                ComplianceOperationsLinkedWorkKinds.Task);

            candidates.AddRange(
                await ListTasksAsync(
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
                ComplianceOperationsLinkedWorkKinds.Finding);

            candidates.AddRange(
                await ListFindingsAsync(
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
                ComplianceOperationsLinkedWorkKinds.Poam);

            candidates.AddRange(
                await ListPoamItemsAsync(
                    db,
                    normalizedSearch,
                    take,
                    cancellationToken));
        }

        /*
         * Existing-remediation visibility and Create New authority are
         * intentionally separate. A user may be permitted to link an
         * existing canonical record without being permitted to create one.
         *
         * Creation also requires the corresponding read permission because
         * the decline lifecycle immediately validates and links the new
         * canonical remediation record.
         */
        if (
            current.Permissions.Contains(
                ArtyPermissions.Work.View) &&
            current.Permissions.Contains(
                ArtyPermissions.Work.Create))
        {
            creatableKinds.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Task);
        }

        if (
            current.Permissions.Contains(
                ArtyPermissions.Finding.View) &&
            current.Permissions.Contains(
                ArtyPermissions.Finding.Create))
        {
            creatableKinds.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Finding);
        }

        if (
            current.Permissions.Contains(
                ArtyPermissions.Poam.View) &&
            current.Permissions.Contains(
                ArtyPermissions.Poam.Create) &&
            current.Permissions.Contains(
                ArtyPermissions.Poam.Manage))
        {
            creatableKinds.Add(
                ComplianceOperationsLinkedWorkKinds
                    .Poam);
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
                .Take(take)
                .ToArray();

        return new(
            review.Id,
            review.CategoryKey,
            availableKinds.ToArray(),
            creatableKinds.ToArray(),
            items);
    }

    internal static async Task<
        IReadOnlyList<
            ComplianceOperationsChangeReviewRemediationCandidate>>
        ListTasksAsync(
            TenantDbContext db,
            string? search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<AssessmentWorkItem>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsArchived &&
                        value.Status !=
                            WorkItemStatuses.Complete &&
                        value.Status !=
                            WorkItemStatuses.Cancelled);

        if (search is not null)
        {
            var normalized =
                search.ToLower();

            query =
                query.Where(
                    value =>
                        value.WorkItemKey
                            .ToLower()
                            .Contains(normalized) ||
                        value.Title
                            .ToLower()
                            .Contains(normalized));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.WorkItemKey)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(take)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.WorkItemKey,
                            value.Title,
                            value.Status,
                            value.AssessmentId
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                value =>
                    new
                        ComplianceOperationsChangeReviewRemediationCandidate(
                            ComplianceOperationsLinkedWorkKinds
                                .Task,
                            value.Id,
                            value.WorkItemKey,
                            value.Title,
                            value.Status,
                            value.AssessmentId))
            .ToArray();
    }

    internal static async Task<
        IReadOnlyList<
            ComplianceOperationsChangeReviewRemediationCandidate>>
        ListFindingsAsync(
            TenantDbContext db,
            string? search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            db
                .Set<AssessmentFinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        !value.IsArchived &&
                        value.LifecycleState !=
                            FindingLifecycleStates.Closed);

        if (search is not null)
        {
            var normalized =
                search.ToLower();

            query =
                query.Where(
                    value =>
                        value.ReferenceCode
                            .ToLower()
                            .Contains(normalized) ||
                        value.Title
                            .ToLower()
                            .Contains(normalized));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.ReferenceCode)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(take)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.ReferenceCode,
                            value.Title,
                            value.LifecycleState,
                            value.AssessmentId
                        })
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                value =>
                    new
                        ComplianceOperationsChangeReviewRemediationCandidate(
                            ComplianceOperationsLinkedWorkKinds
                                .Finding,
                            value.Id,
                            value.ReferenceCode,
                            value.Title,
                            value.LifecycleState,
                            value.AssessmentId))
            .ToArray();
    }

    internal static async Task<
        IReadOnlyList<
            ComplianceOperationsChangeReviewRemediationCandidate>>
        ListPoamItemsAsync(
            TenantDbContext db,
            string? search,
            int take,
            CancellationToken cancellationToken)
    {
        var query =
            from item in
                db.Set<AssessmentPoamItem>()
                    .AsNoTracking()
            join plan in
                db.Set<AssessmentPoamPlan>()
                    .AsNoTracking()
                on item.PlanId equals plan.Id
            where
                !item.IsArchived &&
                !plan.IsArchived &&
                item.Status !=
                    PoamItemStates.Closed
            select new
            {
                item.Id,
                item.Title,
                item.Status,
                item.RequirementStableKey,
                plan.PlanKey,
                plan.AssessmentId
            };

        if (search is not null)
        {
            var normalized =
                search.ToLower();

            query =
                query.Where(
                    value =>
                        value.Title
                            .ToLower()
                            .Contains(normalized) ||
                        value.PlanKey
                            .ToLower()
                            .Contains(normalized) ||
                        (
                            value.RequirementStableKey !=
                                null &&
                            value.RequirementStableKey
                                .ToLower()
                                .Contains(normalized)
                        ));
        }

        var rows =
            await query
                .OrderBy(
                    value =>
                        value.PlanKey)
                .ThenBy(
                    value =>
                        value.RequirementStableKey)
                .ThenBy(
                    value =>
                        value.Title)
                .ThenBy(
                    value =>
                        value.Id)
                .Take(take)
                .ToArrayAsync(
                    cancellationToken);

        return rows
            .Select(
                value =>
                    new
                        ComplianceOperationsChangeReviewRemediationCandidate(
                            ComplianceOperationsLinkedWorkKinds
                                .Poam,
                            value.Id,
                            string.IsNullOrWhiteSpace(
                                value.RequirementStableKey)
                                ? value.PlanKey
                                : $"{value.PlanKey} / {value.RequirementStableKey}",
                            value.Title,
                            value.Status,
                            value.AssessmentId))
            .ToArray();
    }

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Validation(
            string code,
            string message) =>
        new(
            StatusCodes.Status422UnprocessableEntity,
            code,
            message);

    private static
        ComplianceOperationsChangeReviewLifecycleException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);
}