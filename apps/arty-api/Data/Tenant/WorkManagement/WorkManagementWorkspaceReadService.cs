using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Arty.Application.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.WorkManagement;

/*
 * STEP240OBR35BB1_CANONICAL_TASK_WORKSPACE_QUERY
 *
 * Production Tasks / My Tasks reads remain projections over the
 * canonical AssessmentWorkItem aggregate. This service adds no new
 * Task persistence model.
 *
 * Security rules:
 * - target Organization must match the active security context;
 * - work.view is revalidated in the service;
 * - an Assessment-narrowed context cannot escape its Assessment;
 * - My Tasks is evaluated server-side from canonical ownership and
 *   currently-active work-item assignments.
 */
public sealed class WorkManagementWorkspaceReadService
{
    private const int MaximumSearchLength =
        200;

    private const int MaximumPageSize =
        100;

    private readonly ICurrentSecurityContext
        _securityContext;

    public WorkManagementWorkspaceReadService(
        ICurrentSecurityContext securityContext)
    {
        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    public async Task<WorkItemWorkspaceListResult>
        ListAsync(
            TenantDbContext db,
            Guid organizationId,
            WorkItemWorkspaceQuery query,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        ArgumentNullException.ThrowIfNull(
            query);

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var normalized =
            Normalize(
                query);

        var now =
            DateTime.UtcNow;

        var scoped =
            db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .AsQueryable();

        scoped =
            ApplyAssessmentScope(
                scoped,
                current,
                normalized.AssessmentId);

        if (!normalized.IncludeArchived)
        {
            scoped =
                scoped.Where(
                    value =>
                        !value.IsArchived);
        }

        var availableStatuses =
            await scoped
                .Select(
                    value =>
                        value.Status)
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .ToArrayAsync(
                    cancellationToken);

        var availablePriorities =
            await scoped
                .Select(
                    value =>
                        value.Priority)
                .Distinct()
                .OrderBy(
                    value =>
                        value)
                .ToArrayAsync(
                    cancellationToken);

        var filtered =
            scoped;

        if (normalized.Search is not null)
        {
            var search =
                normalized.Search.ToLower();

            filtered =
                filtered.Where(
                    value =>
                        value.WorkItemKey
                            .ToLower()
                            .Contains(search) ||
                        value.Title
                            .ToLower()
                            .Contains(search) ||
                        (
                            value.Description != null &&
                            value.Description
                                .ToLower()
                                .Contains(search)
                        ));
        }

        if (normalized.Statuses.Count > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.Statuses
                            .Contains(
                                value.Status));
        }

        if (normalized.Priorities.Count > 0)
        {
            filtered =
                filtered.Where(
                    value =>
                        normalized.Priorities
                            .Contains(
                                value.Priority));
        }

        var currentUserId =
            current.UserId;

        if (normalized.AssignedToMeOnly)
        {
            filtered =
                filtered.Where(
                    value =>
                        value.OwnerUserId ==
                            currentUserId ||
                        db.Set<AssessmentWorkItemAssignment>()
                            .Any(
                                assignment =>
                                    assignment.WorkItemId ==
                                        value.Id &&
                                    assignment.AssignedUserId ==
                                        currentUserId &&
                                    assignment.IsActive &&
                                    assignment.EffectiveFromUtc <=
                                        now &&
                                    (
                                        assignment.EffectiveToUtc ==
                                            null ||
                                        assignment.EffectiveToUtc >=
                                            now
                                    )));
        }

        var totalCount =
            await filtered.CountAsync(
                cancellationToken);

        var myMatchingCount =
            await filtered.CountAsync(
                value =>
                    value.OwnerUserId ==
                        currentUserId ||
                    db.Set<AssessmentWorkItemAssignment>()
                        .Any(
                            assignment =>
                                assignment.WorkItemId ==
                                    value.Id &&
                                assignment.AssignedUserId ==
                                    currentUserId &&
                                assignment.IsActive &&
                                assignment.EffectiveFromUtc <=
                                    now &&
                                (
                                    assignment.EffectiveToUtc ==
                                        null ||
                                    assignment.EffectiveToUtc >=
                                        now
                                )),
                cancellationToken);

        var overdueCount =
            await filtered.CountAsync(
                value =>
                    value.DueAtUtc.HasValue &&
                    value.DueAtUtc.Value <
                        now &&
                    value.Status !=
                        WorkItemStatuses.Complete &&
                    value.Status !=
                        WorkItemStatuses.Cancelled,
                cancellationToken);

        var dueSoonBoundary =
            now.AddDays(
                7);

        var dueSoonCount =
            await filtered.CountAsync(
                value =>
                    value.DueAtUtc.HasValue &&
                    value.DueAtUtc.Value >=
                        now &&
                    value.DueAtUtc.Value <=
                        dueSoonBoundary &&
                    value.Status !=
                        WorkItemStatuses.Complete &&
                    value.Status !=
                        WorkItemStatuses.Cancelled,
                cancellationToken);

        var ordered =
            Order(
                filtered,
                normalized.Sort,
                normalized.Direction);

        var rows =
            await ordered
                .Skip(
                    (
                        normalized.Page -
                        1
                    ) *
                    normalized.PageSize)
                .Take(
                    normalized.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        var items =
            await ProjectItemsAsync(
                db,
                current,
                rows,
                now,
                cancellationToken);

        return new(
            items,
            new WorkItemWorkspaceSummary(
                totalCount,
                myMatchingCount,
                overdueCount,
                dueSoonCount),
            availableStatuses,
            availablePriorities,
            normalized.Page,
            normalized.PageSize,
            totalCount,
            normalized.Sort,
            normalized.Direction);
    }

    public async Task<WorkItemWorkspaceDetailResult>
        GetAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid workItemId,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            db);

        if (workItemId == Guid.Empty)
        {
            throw Validation(
                "A valid Task identifier is required.");
        }

        var current =
            await RequireContextAsync(
                organizationId,
                cancellationToken);

        var query =
            db.Set<AssessmentWorkItem>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.Id ==
                            workItemId);

        if (current.AssessmentId.HasValue)
        {
            var assessmentId =
                current.AssessmentId.Value;

            query =
                query.Where(
                    value =>
                        value.AssessmentId ==
                            assessmentId);
        }

        var item =
            await query.SingleOrDefaultAsync(
                cancellationToken)
            ??
            throw NotFound(
                "The Task was not found in the active security context.");

        var now =
            DateTime.UtcNow;

        var projectedItems =
            await ProjectItemsAsync(
                db,
                current,
                new[]
                {
                    item
                },
                now,
                cancellationToken);

        if (projectedItems.Count != 1)
        {
            throw new InvalidOperationException(
                "Exactly one canonical Task projection was expected.");
        }

        var projected =
            projectedItems[0];

        var assignments =
            await db
                .Set<AssessmentWorkItemAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.WorkItemId ==
                            workItemId)
                .OrderByDescending(
                    value =>
                        value.IsActive)
                .ThenByDescending(
                    value =>
                        value.AssignedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .Select(
                    value =>
                        new WorkItemWorkspaceAssignmentResult(
                            value.Id,
                            value.AssignedUserId,
                            value.AssignmentKind,
                            value.EffectiveFromUtc,
                            value.EffectiveToUtc,
                            value.IsActive,
                            value.AssignedUserId ==
                                current.UserId,
                            value.AssignedAtUtc,
                            value.EndedAtUtc,
                            value.ChangeReason,
                            value.ConcurrencyToken))
                .ToArrayAsync(
                    cancellationToken);

        var history =
            await db
                .Set<AssessmentWorkItemHistory>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.WorkItemId ==
                            workItemId)
                .OrderByDescending(
                    value =>
                        value.CreatedAtUtc)
                .ThenByDescending(
                    value =>
                        value.Id)
                .Select(
                    value =>
                        new WorkItemWorkspaceHistoryResult(
                            value.Id,
                            value.Action,
                            value.ActorUserId,
                            value.ActorUserId ==
                                current.UserId,
                            value.ActorOrganizationId,
                            value.AccessPath,
                            value.Designation,
                            value.AccessGrantId,
                            value.CreatedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        return new(
            projected,
            assignments,
            history);
    }

    private static IQueryable<AssessmentWorkItem>
        ApplyAssessmentScope(
            IQueryable<AssessmentWorkItem> query,
            ActiveSecurityContext current,
            Guid? requestedAssessmentId)
    {
        if (current.AssessmentId.HasValue)
        {
            if (
                requestedAssessmentId.HasValue &&
                requestedAssessmentId.Value !=
                    current.AssessmentId.Value)
            {
                throw NotFound(
                    "The requested Task scope is not available in the active security context.");
            }

            var assessmentId =
                current.AssessmentId.Value;

            return query.Where(
                value =>
                    value.AssessmentId ==
                        assessmentId);
        }

        if (requestedAssessmentId.HasValue)
        {
            var assessmentId =
                requestedAssessmentId.Value;

            return query.Where(
                value =>
                    value.AssessmentId ==
                        assessmentId);
        }

        return query;
    }

    private static async Task<
        IReadOnlyList<WorkItemWorkspaceItemResult>>
        ProjectItemsAsync(
            TenantDbContext db,
            ActiveSecurityContext current,
            IReadOnlyCollection<AssessmentWorkItem> items,
            DateTime now,
            CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return Array.Empty<
                WorkItemWorkspaceItemResult>();
        }

        var ids =
            items
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var assignments =
            await db
                .Set<AssessmentWorkItemAssignment>()
                .AsNoTracking()
                .Where(
                    value =>
                        ids.Contains(
                            value.WorkItemId) &&
                        value.IsActive &&
                        value.EffectiveFromUtc <=
                            now &&
                        (
                            value.EffectiveToUtc ==
                                null ||
                            value.EffectiveToUtc >=
                                now
                        ))
                .ToArrayAsync(
                    cancellationToken);

        var links =
            await db
                .Set<AssessmentWorkItemLink>()
                .AsNoTracking()
                .Where(
                    value =>
                        ids.Contains(
                            value.WorkItemId) &&
                        !value.IsRevoked)
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .ThenBy(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var roleIds =
            items
                .Where(
                    value =>
                        value.OwnerResourceRoleDefinitionId
                            .HasValue)
                .Select(
                    value =>
                        value.OwnerResourceRoleDefinitionId!
                            .Value)
                .Distinct()
                .ToArray();

        var roles =
            roleIds.Length == 0
                ? new Dictionary<Guid, string>()
                : await db
                    .Set<ResourceRoleDefinition>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            roleIds.Contains(
                                value.Id))
                    .ToDictionaryAsync(
                        value =>
                            value.Id,
                        value =>
                            value.Name,
                        cancellationToken);

        var changeReviews =
            await db
                .Set<ComplianceChangeReview>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.LinkedWorkKind ==
                            ComplianceOperationsLinkedWorkKinds
                                .Task &&
                        value.LinkedWorkId.HasValue &&
                        ids.Contains(
                            value.LinkedWorkId.Value))
                .OrderByDescending(
                    value =>
                        value.UpdatedAtUtc)
                .ThenBy(
                    value =>
                        value.FriendlyNumber)
                .Select(
                    value =>
                        new
                        {
                            value.Id,
                            value.FriendlyNumber,
                            WorkItemId =
                                value.LinkedWorkId!.Value
                        })
                .ToArrayAsync(
                    cancellationToken);

        var assignmentsByItem =
            assignments
                .GroupBy(
                    value =>
                        value.WorkItemId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.ToArray());

        var linksByItem =
            links
                .GroupBy(
                    value =>
                        value.WorkItemId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.ToArray());

        var changeReviewByItem =
            changeReviews
                .GroupBy(
                    value =>
                        value.WorkItemId)
                .ToDictionary(
                    value =>
                        value.Key,
                    value =>
                        value.First());

        var projected =
            new List<
                WorkItemWorkspaceItemResult>(
                    items.Count);

        foreach (var item in items)
        {
            assignmentsByItem.TryGetValue(
                item.Id,
                out var itemAssignments);

            itemAssignments ??=
                Array.Empty<
                    AssessmentWorkItemAssignment>();

            linksByItem.TryGetValue(
                item.Id,
                out var itemLinks);

            itemLinks ??=
                Array.Empty<
                    AssessmentWorkItemLink>();

            changeReviewByItem.TryGetValue(
                item.Id,
                out var changeReview);

            var assigneeIds =
                itemAssignments
                    .Select(
                        value =>
                            value.AssignedUserId)
                    .ToHashSet();

            if (item.OwnerUserId.HasValue)
            {
                assigneeIds.Add(
                    item.OwnerUserId.Value);
            }

            var assignedToCurrent =
                item.OwnerUserId ==
                    current.UserId ||
                assigneeIds.Contains(
                    current.UserId);

            string? ownerRoleName =
                null;

            if (
                item.OwnerResourceRoleDefinitionId
                    .HasValue &&
                roles.TryGetValue(
                    item.OwnerResourceRoleDefinitionId
                        .Value,
                    out var roleName)
            )
            {
                ownerRoleName =
                    roleName;
            }

            var sourceWorkspace =
                changeReview is not null
                    ? "Change Review"
                    : item.AssessmentId.HasValue
                        ? "Assessment"
                        : itemLinks.Length > 0
                            ? LinkedSourceLabel(
                                itemLinks[0]
                                    .LinkType)
                            : "Organization";

            projected.Add(
                new WorkItemWorkspaceItemResult(
                    item.Id,
                    item.AssessmentId,
                    item.WorkItemKey,
                    item.Title,
                    item.Description,
                    item.Status,
                    item.Priority,
                    item.OwnerUserId,
                    item.OwnerResourceRoleDefinitionId,
                    ownerRoleName,
                    item.StartAtUtc,
                    item.DueAtUtc,
                    item.IsArchived,
                    assignedToCurrent,
                    assigneeIds.Count,
                    sourceWorkspace,
                    changeReview?.Id,
                    changeReview?.FriendlyNumber,
                    itemLinks
                        .Select(
                            value =>
                                new WorkItemWorkspaceLinkResult(
                                    value.Id,
                                    value.LinkType,
                                    value.TargetId,
                                    value.TargetVersionId,
                                    value.TargetStableKey))
                        .ToArray(),
                    item.CreatedAtUtc,
                    item.UpdatedAtUtc,
                    item.ConcurrencyToken));
        }

        return projected;
    }

    private static string LinkedSourceLabel(
        string linkType) =>
        linkType switch
        {
            WorkItemLinkTypes.Finding =>
                "Finding",

            WorkItemLinkTypes.PoamPlan or
            WorkItemLinkTypes.PoamItem =>
                "POA&M",

            WorkItemLinkTypes.Artifact or
            WorkItemLinkTypes.ArtifactVersion =>
                "Artifact",

            WorkItemLinkTypes.ManagedDocument or
            WorkItemLinkTypes.ManagedDocumentVersion =>
                "Document",

            WorkItemLinkTypes.Technology =>
                "Technology",

            WorkItemLinkTypes.CalendarItem =>
                "Calendar",

            WorkItemLinkTypes.Assessment or
            WorkItemLinkTypes.AssessmentNode =>
                "Assessment",

            _ =>
                "Linked work"
        };

    private async Task<ActiveSecurityContext>
        RequireContextAsync(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        if (organizationId == Guid.Empty)
        {
            throw Validation(
                "A valid target Organization is required.");
        }

        var current =
            await _securityContext
                .GetCurrentAsync(
                    cancellationToken)
            ??
            throw new WorkManagementTenantException(
                StatusCodes.Status401Unauthorized,
                "An active security context is required.");

        if (
            current.UserId ==
                Guid.Empty ||
            current.TargetOrganizationId !=
                organizationId)
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "The requested Organization does not match the active target Organization.");
        }

        if (
            !current.Permissions.Contains(
                ArtyPermissions.Work.View,
                StringComparer.Ordinal))
        {
            throw new WorkManagementTenantException(
                StatusCodes.Status403Forbidden,
                "Viewing Tasks requires work.view.");
        }

        return current;
    }

    private static IOrderedQueryable<AssessmentWorkItem>
        Order(
            IQueryable<AssessmentWorkItem> query,
            string sort,
            string direction)
    {
        var descending =
            string.Equals(
                direction,
                "desc",
                StringComparison.Ordinal);

        return sort switch
        {
            "reference" =>
                descending
                    ? query
                        .OrderByDescending(
                            value =>
                                value.WorkItemKey)
                        .ThenByDescending(
                            value =>
                                value.Id)
                    : query
                        .OrderBy(
                            value =>
                                value.WorkItemKey)
                        .ThenBy(
                            value =>
                                value.Id),

            "title" =>
                descending
                    ? query
                        .OrderByDescending(
                            value =>
                                value.Title)
                        .ThenByDescending(
                            value =>
                                value.Id)
                    : query
                        .OrderBy(
                            value =>
                                value.Title)
                        .ThenBy(
                            value =>
                                value.Id),

            "status" =>
                descending
                    ? query
                        .OrderByDescending(
                            value =>
                                value.Status)
                        .ThenByDescending(
                            value =>
                                value.Id)
                    : query
                        .OrderBy(
                            value =>
                                value.Status)
                        .ThenBy(
                            value =>
                                value.Id),

            "priority" =>
                descending
                    ? query
                        .OrderByDescending(
                            value =>
                                value.Priority)
                        .ThenByDescending(
                            value =>
                                value.Id)
                    : query
                        .OrderBy(
                            value =>
                                value.Priority)
                        .ThenBy(
                            value =>
                                value.Id),

            "updated" =>
                descending
                    ? query
                        .OrderByDescending(
                            value =>
                                value.UpdatedAtUtc ??
                                value.CreatedAtUtc)
                        .ThenByDescending(
                            value =>
                                value.Id)
                    : query
                        .OrderBy(
                            value =>
                                value.UpdatedAtUtc ??
                                value.CreatedAtUtc)
                        .ThenBy(
                            value =>
                                value.Id),

            _ =>
                descending
                    ? query
                        .OrderBy(
                            value =>
                                !value.DueAtUtc.HasValue)
                        .ThenByDescending(
                            value =>
                                value.DueAtUtc)
                        .ThenByDescending(
                            value =>
                                value.Id)
                    : query
                        .OrderBy(
                            value =>
                                !value.DueAtUtc.HasValue)
                        .ThenBy(
                            value =>
                                value.DueAtUtc)
                        .ThenBy(
                            value =>
                                value.Id)
        };
    }

    private static NormalizedQuery Normalize(
        WorkItemWorkspaceQuery query)
    {
        var search =
            string.IsNullOrWhiteSpace(
                query.Search)
                ? null
                : query.Search.Trim();

        if (
            search is not null &&
            search.Length >
                MaximumSearchLength)
        {
            throw Validation(
                $"Task search cannot exceed {MaximumSearchLength} characters.");
        }

        if (query.Page < 1)
        {
            throw Validation(
                "Task page must be greater than or equal to 1.");
        }

        if (
            query.PageSize < 1 ||
            query.PageSize >
                MaximumPageSize)
        {
            throw Validation(
                $"Task page size must be between 1 and {MaximumPageSize}.");
        }

        if (
            query.AssessmentId.HasValue &&
            query.AssessmentId.Value ==
                Guid.Empty)
        {
            throw Validation(
                "Assessment filter must be a valid identifier.");
        }

        var sort =
            string.IsNullOrWhiteSpace(
                query.Sort)
                ? "due"
                : query.Sort.Trim()
                    .ToLowerInvariant();

        if (
            sort is not (
                "due" or
                "reference" or
                "title" or
                "status" or
                "priority" or
                "updated"
            ))
        {
            throw Validation(
                "Unsupported Task sort.");
        }

        var direction =
            string.IsNullOrWhiteSpace(
                query.Direction)
                ? "asc"
                : query.Direction.Trim()
                    .ToLowerInvariant();

        if (
            direction is not (
                "asc" or
                "desc"
            ))
        {
            throw Validation(
                "Task sort direction must be asc or desc.");
        }

        return new(
            search,
            Csv(
                query.Statuses,
                "status"),
            Csv(
                query.Priorities,
                "priority"),
            query.AssignedToMeOnly,
            query.AssessmentId,
            query.IncludeArchived,
            query.Page,
            query.PageSize,
            sort,
            direction);
    }

    private static IReadOnlyList<string> Csv(
        string? value,
        string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        var values =
            value
                .Split(
                    ',',
                    StringSplitOptions
                        .RemoveEmptyEntries |
                    StringSplitOptions
                        .TrimEntries)
                .Where(
                    candidate =>
                        !string.IsNullOrWhiteSpace(
                            candidate))
                .Distinct(
                    StringComparer.Ordinal)
                .ToArray();

        if (
            values.Length >
            20)
        {
            throw Validation(
                $"Too many Task {field} filters were supplied.");
        }

        if (
            values.Any(
                candidate =>
                    candidate.Length >
                        50))
        {
            throw Validation(
                $"Task {field} filters cannot exceed 50 characters.");
        }

        return values;
    }

    private static WorkManagementTenantException
        Validation(
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            message);

    private static WorkManagementTenantException
        NotFound(
            string message) =>
        new(
            StatusCodes.Status404NotFound,
            message);

    private sealed record NormalizedQuery(
        string? Search,
        IReadOnlyList<string> Statuses,
        IReadOnlyList<string> Priorities,
        bool AssignedToMeOnly,
        Guid? AssessmentId,
        bool IncludeArchived,
        int Page,
        int PageSize,
        string Sort,
        string Direction);
}