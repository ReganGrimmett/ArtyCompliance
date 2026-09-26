using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.Poam;
using Arty.Api.Services;
using Arty.Application.Findings;
using Arty.Application.Poam;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class FindingsPoamWorkspaceReadEndpoints
{
    private const int DefaultPageSize = 50;
    private const int MaximumPageSize = 200;
    private const int MaximumSearchLength = 200;
    private const int MaximumFilterLength = 100;

    public static void MapFindingsPoamWorkspaceReadEndpoints(
        this WebApplication app)
    {
        app.MapGet(
                "/api/organizations/{organizationId:guid}/findings/summary",
                GetFindingSummaryAsync)
            .RequirePermission(
                ArtyPermissions.Finding.View);

        app.MapGet(
                "/api/organizations/{organizationId:guid}/poam/summary",
                GetPoamSummaryAsync)
            .RequirePermission(
                ArtyPermissions.Poam.View);

        app.MapGet(
                "/api/organizations/{organizationId:guid}/poam/inventory",
                GetPoamInventoryAsync)
            .RequirePermission(
                ArtyPermissions.Poam.View);
    }

    private static async Task<IResult>
        GetFindingSummaryAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var contextFailure =
            await ValidateTargetContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (contextFailure is not null)
        {
            return contextFailure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var findings =
            db.Set<AssessmentFinding>()
                .AsNoTracking();

        var liveFindings =
            findings.Where(
                value =>
                    !value.IsArchived);

        var totalFindings =
            await liveFindings.CountAsync(
                cancellationToken);

        var openFindings =
            await liveFindings.CountAsync(
                value =>
                    value.LifecycleState !=
                        FindingLifecycleStates.Closed,
                cancellationToken);

        var criticalFindings =
            await liveFindings.CountAsync(
                value =>
                    value.SeverityKey != null &&
                    value.SeverityKey.ToLower() ==
                        "critical",
                cancellationToken);

        var highRiskFindings =
            await liveFindings.CountAsync(
                value =>
                    value.SeverityKey != null &&
                    (
                        value.SeverityKey.ToLower() ==
                            "critical" ||
                        value.SeverityKey.ToLower() ==
                            "high"
                    ),
                cancellationToken);

        var archivedFindings =
            await findings.CountAsync(
                value =>
                    value.IsArchived,
                cancellationToken);

        return Results.Ok(
            new FindingWorkspaceSummaryResponse(
                organizationId,
                totalFindings,
                openFindings,
                criticalFindings,
                highRiskFindings,
                archivedFindings,
                DateTime.UtcNow));
    }

    private static async Task<IResult>
        GetPoamSummaryAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var contextFailure =
            await ValidateTargetContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (contextFailure is not null)
        {
            return contextFailure;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var plans =
            db.Set<AssessmentPoamPlan>()
                .AsNoTracking();

        var livePlans =
            plans.Where(
                value =>
                    !value.IsArchived);

        var totalPlans =
            await livePlans.CountAsync(
                cancellationToken);

        var activePlans =
            await livePlans.CountAsync(
                value =>
                    value.Status !=
                        PoamPlanStates.Closed &&
                    value.Status !=
                        PoamPlanStates.Expired &&
                    value.Status !=
                        PoamPlanStates.Cancelled,
                cancellationToken);

        var readyForCloseoutPlans =
            await livePlans.CountAsync(
                value =>
                    value.Status ==
                        PoamPlanStates.ReadyForCloseout,
                cancellationToken);

        var closedPlans =
            await livePlans.CountAsync(
                value =>
                    value.Status ==
                        PoamPlanStates.Closed,
                cancellationToken);

        var archivedPlans =
            await plans.CountAsync(
                value =>
                    value.IsArchived,
                cancellationToken);

        var livePlanIds =
            livePlans.Select(
                value =>
                    value.Id);

        var nowUtc =
            DateTime.UtcNow;

        var overdueItems =
            await db.Set<AssessmentPoamItem>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        livePlanIds.Contains(
                            value.PlanId) &&
                        !value.IsArchived &&
                        value.Status !=
                            PoamItemStates.Closed &&
                        value.TargetCompletionDateUtc.HasValue &&
                        value.TargetCompletionDateUtc.Value <
                            nowUtc,
                    cancellationToken);

        return Results.Ok(
            new PoamWorkspaceSummaryResponse(
                organizationId,
                totalPlans,
                activePlans,
                readyForCloseoutPlans,
                closedPlans,
                overdueItems,
                archivedPlans,
                nowUtc));
    }

    private static async Task<IResult>
        GetPoamInventoryAsync(
            Guid organizationId,
            string? search,
            string? status,
            string? purpose,
            bool? includeArchived,
            bool? overdueOnly,
            string? sortBy,
            string? sortDirection,
            int? page,
            int? pageSize,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var contextFailure =
            await ValidateTargetContextAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (contextFailure is not null)
        {
            return contextFailure;
        }

        var pagination =
            ValidatePagination(
                page,
                pageSize);

        if (pagination.Failure is not null)
        {
            return pagination.Failure;
        }

        var normalizedSearch =
            Normalize(search);

        var normalizedStatus =
            Normalize(status);

        var normalizedPurpose =
            Normalize(purpose);

        if (
            normalizedSearch is not null &&
            normalizedSearch.Length >
                MaximumSearchLength)
        {
            return BadRequest(
                $"Search cannot exceed {MaximumSearchLength} characters.");
        }

        if (
            normalizedStatus is not null &&
            normalizedStatus.Length >
                MaximumFilterLength)
        {
            return BadRequest(
                $"Status cannot exceed {MaximumFilterLength} characters.");
        }

        if (
            normalizedPurpose is not null &&
            normalizedPurpose.Length >
                MaximumFilterLength)
        {
            return BadRequest(
                $"Purpose cannot exceed {MaximumFilterLength} characters.");
        }

        var normalizedSort =
            string.IsNullOrWhiteSpace(
                sortBy)
                ? "updated"
                : sortBy
                    .Trim()
                    .ToLowerInvariant();

        if (
            normalizedSort is not
                (
                    "key" or
                    "title" or
                    "assessment" or
                    "status" or
                    "purpose" or
                    "due" or
                    "created" or
                    "updated"
                ))
        {
            return BadRequest(
                "POA&M sortBy must be key, title, assessment, status, purpose, due, created, or updated.");
        }

        var direction =
            NormalizeSortDirection(
                sortDirection);

        if (direction is null)
        {
            return BadRequest(
                "sortDirection must be asc or desc.");
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var query =
            from plan in
                db.Set<AssessmentPoamPlan>()
                    .AsNoTracking()
            join assessment in
                db.Assessments
                    .AsNoTracking()
                on plan.AssessmentId
                equals assessment.Id
            select new
            {
                plan.Id,
                plan.AssessmentId,
                AssessmentName =
                    assessment.Name,
                plan.PlanKey,
                plan.PurposeKey,
                plan.Title,
                plan.Status,
                plan.ComplianceLevelKey,
                plan.AssessmentTrackKey,
                plan.ConditionalStatusDateUtc,
                plan.CloseoutDueAtUtc,
                plan.CreatedAtUtc,
                plan.UpdatedAtUtc,
                plan.ClosedAtUtc,
                plan.IsArchived,
                plan.ConcurrencyToken
            };

        if (includeArchived != true)
        {
            query =
                query.Where(
                    value =>
                        !value.IsArchived);
        }

        if (normalizedSearch is not null)
        {
            var searchValue =
                normalizedSearch
                    .ToLowerInvariant();

            query =
                query.Where(
                    value =>
                        value.PlanKey
                            .ToLower()
                            .Contains(
                                searchValue) ||
                        value.Title
                            .ToLower()
                            .Contains(
                                searchValue) ||
                        value.AssessmentName
                            .ToLower()
                            .Contains(
                                searchValue) ||
                        value.Status
                            .ToLower()
                            .Contains(
                                searchValue) ||
                        value.PurposeKey
                            .ToLower()
                            .Contains(
                                searchValue) ||
                        (
                            value.ComplianceLevelKey != null &&
                            value.ComplianceLevelKey
                                .ToLower()
                                .Contains(
                                    searchValue)
                        ));
        }

        if (normalizedStatus is not null)
        {
            var statusValue =
                normalizedStatus
                    .ToLowerInvariant();

            query =
                query.Where(
                    value =>
                        value.Status
                            .ToLower() ==
                        statusValue);
        }

        if (normalizedPurpose is not null)
        {
            var purposeValue =
                normalizedPurpose
                    .ToLowerInvariant();

            query =
                query.Where(
                    value =>
                        value.PurposeKey
                            .ToLower() ==
                        purposeValue);
        }

        var nowUtc =
            DateTime.UtcNow;

        if (overdueOnly == true)
        {
            var overduePlanIds =
                db.Set<AssessmentPoamItem>()
                    .AsNoTracking()
                    .Where(
                        value =>
                            !value.IsArchived &&
                            value.Status !=
                                PoamItemStates.Closed &&
                            value.TargetCompletionDateUtc.HasValue &&
                            value.TargetCompletionDateUtc.Value <
                                nowUtc)
                    .Select(
                        value =>
                            value.PlanId);

            query =
                query.Where(
                    value =>
                        overduePlanIds.Contains(
                            value.Id));
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var descending =
            direction == "desc";

        query =
            normalizedSort switch
            {
                "key" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.PlanKey)
                        .ThenByDescending(
                            value =>
                                value.Id),

                "key" =>
                    query
                        .OrderBy(
                            value =>
                                value.PlanKey)
                        .ThenBy(
                            value =>
                                value.Id),

                "title" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.Title)
                        .ThenByDescending(
                            value =>
                                value.PlanKey),

                "title" =>
                    query
                        .OrderBy(
                            value =>
                                value.Title)
                        .ThenBy(
                            value =>
                                value.PlanKey),

                "assessment" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.AssessmentName)
                        .ThenByDescending(
                            value =>
                                value.PlanKey),

                "assessment" =>
                    query
                        .OrderBy(
                            value =>
                                value.AssessmentName)
                        .ThenBy(
                            value =>
                                value.PlanKey),

                "status" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.Status)
                        .ThenByDescending(
                            value =>
                                value.PlanKey),

                "status" =>
                    query
                        .OrderBy(
                            value =>
                                value.Status)
                        .ThenBy(
                            value =>
                                value.PlanKey),

                "purpose" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.PurposeKey)
                        .ThenByDescending(
                            value =>
                                value.PlanKey),

                "purpose" =>
                    query
                        .OrderBy(
                            value =>
                                value.PurposeKey)
                        .ThenBy(
                            value =>
                                value.PlanKey),

                "due" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.CloseoutDueAtUtc)
                        .ThenByDescending(
                            value =>
                                value.PlanKey),

                "due" =>
                    query
                        .OrderBy(
                            value =>
                                value.CloseoutDueAtUtc)
                        .ThenBy(
                            value =>
                                value.PlanKey),

                "created" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.CreatedAtUtc)
                        .ThenByDescending(
                            value =>
                                value.Id),

                "created" =>
                    query
                        .OrderBy(
                            value =>
                                value.CreatedAtUtc)
                        .ThenBy(
                            value =>
                                value.Id),

                "updated" when descending =>
                    query
                        .OrderByDescending(
                            value =>
                                value.UpdatedAtUtc ??
                                value.CreatedAtUtc)
                        .ThenByDescending(
                            value =>
                                value.Id),

                _ =>
                    query
                        .OrderBy(
                            value =>
                                value.UpdatedAtUtc ??
                                value.CreatedAtUtc)
                        .ThenBy(
                            value =>
                                value.Id)
            };

        var pageRows =
            await query
                .Skip(
                    (
                        pagination.Page -
                        1
                    ) *
                    pagination.PageSize)
                .Take(
                    pagination.PageSize)
                .ToArrayAsync(
                    cancellationToken);

        var planIds =
            pageRows
                .Select(
                    value =>
                        value.Id)
                .ToArray();

        var itemCounts =
            await db.Set<AssessmentPoamItem>()
                .AsNoTracking()
                .Where(
                    value =>
                        planIds.Contains(
                            value.PlanId) &&
                        !value.IsArchived)
                .GroupBy(
                    value =>
                        value.PlanId)
                .Select(
                    group =>
                        new
                        {
                            PlanId =
                                group.Key,

                            ItemCount =
                                group.Count(),

                            OpenItemCount =
                                group.Count(
                                    item =>
                                        item.Status !=
                                            PoamItemStates.Closed),

                            OverdueItemCount =
                                group.Count(
                                    item =>
                                        item.Status !=
                                            PoamItemStates.Closed &&
                                        item.TargetCompletionDateUtc.HasValue &&
                                        item.TargetCompletionDateUtc.Value <
                                            nowUtc)
                        })
                .ToDictionaryAsync(
                    value =>
                        value.PlanId,
                    cancellationToken);

        var items =
            pageRows
                .Select(
                    row =>
                    {
                        itemCounts.TryGetValue(
                            row.Id,
                            out var counts);

                        return new PoamInventoryItem(
                            row.Id,
                            row.AssessmentId,
                            row.AssessmentName,
                            row.PlanKey,
                            row.PurposeKey,
                            row.Title,
                            row.Status,
                            row.ComplianceLevelKey,
                            row.AssessmentTrackKey,
                            row.ConditionalStatusDateUtc,
                            row.CloseoutDueAtUtc,
                            counts?.ItemCount ??
                                0,
                            counts?.OpenItemCount ??
                                0,
                            counts?.OverdueItemCount ??
                                0,
                            row.CreatedAtUtc,
                            row.UpdatedAtUtc,
                            row.ClosedAtUtc,
                            row.IsArchived,
                            row.ConcurrencyToken);
                    })
                .ToArray();

        return Results.Ok(
            new PoamInventoryResponse(
                organizationId,
                items,
                totalCount,
                pagination.Page,
                pagination.PageSize));
    }

    private static async Task<IResult?>
        ValidateTargetContextAsync(
            Guid organizationId,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext
                .GetCurrentAsync(
                    cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        if (
            current.TargetOrganizationId !=
                organizationId)
        {
            return Results.Forbid();
        }

        return null;
    }

    private static PaginationValidation
        ValidatePagination(
            int? page,
            int? pageSize)
    {
        var resolvedPage =
            page ??
            1;

        var resolvedPageSize =
            pageSize ??
            DefaultPageSize;

        if (resolvedPage < 1)
        {
            return new(
                resolvedPage,
                resolvedPageSize,
                BadRequest(
                    "page must be greater than or equal to 1."));
        }

        if (
            resolvedPageSize < 1 ||
            resolvedPageSize >
                MaximumPageSize)
        {
            return new(
                resolvedPage,
                resolvedPageSize,
                BadRequest(
                    $"pageSize must be between 1 and {MaximumPageSize}."));
        }

        return new(
            resolvedPage,
            resolvedPageSize,
            null);
    }

    private static string?
        NormalizeSortDirection(
            string? value)
    {
        if (string.IsNullOrWhiteSpace(
                value))
        {
            return "desc";
        }

        var normalized =
            value
                .Trim()
                .ToLowerInvariant();

        return normalized is
            ("asc" or "desc")
                ? normalized
                : null;
    }

    private static string? Normalize(
        string? value) =>
        string.IsNullOrWhiteSpace(
            value)
            ? null
            : value.Trim();

    private static IResult BadRequest(
        string message) =>
        Results.BadRequest(
            new
            {
                error =
                    message
            });

    private sealed record PaginationValidation(
        int Page,
        int PageSize,
        IResult? Failure);
}

public sealed record FindingWorkspaceSummaryResponse(
    Guid OrganizationId,
    int TotalFindings,
    int OpenFindings,
    int CriticalFindings,
    int HighRiskFindings,
    int ArchivedFindings,
    DateTime GeneratedAtUtc);

public sealed record PoamWorkspaceSummaryResponse(
    Guid OrganizationId,
    int TotalPlans,
    int ActivePlans,
    int ReadyForCloseoutPlans,
    int ClosedPlans,
    int OverdueItems,
    int ArchivedPlans,
    DateTime GeneratedAtUtc);

public sealed record PoamInventoryResponse(
    Guid OrganizationId,
    IReadOnlyList<PoamInventoryItem> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record PoamInventoryItem(
    Guid Id,
    Guid AssessmentId,
    string AssessmentName,
    string PlanKey,
    string PurposeKey,
    string Title,
    string Status,
    string? ComplianceLevelKey,
    string? AssessmentTrackKey,
    DateTime? ConditionalStatusDateUtc,
    DateTime? CloseoutDueAtUtc,
    int ItemCount,
    int OpenItemCount,
    int OverdueItemCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DateTime? ClosedAtUtc,
    bool IsArchived,
    Guid ConcurrencyToken);
