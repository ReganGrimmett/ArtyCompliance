using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Execution;
using Arty.Api.Data.Tenant.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public sealed class AssessmentLandingTenantService
{
    private const string CompletedStatus =
        "Completed";

    private readonly TenantDbContext _db;

    public AssessmentLandingTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    public async Task<AssessmentLandingResult>
        GetAsync(
            AssessmentLandingQuery request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            request);

        var baseQuery =
            _db.Assessments
                .AsNoTracking();

        var completedCount =
            await baseQuery.CountAsync(
                x =>
                    x.IsFinalized ||
                    x.Status == "Completed" ||
                    x.Status == "Finalized",
                cancellationToken);

        var totalCount =
            await baseQuery.CountAsync(
                cancellationToken);

        var scheduledCount =
            await baseQuery.CountAsync(
                x =>
                    !x.IsFinalized &&
                    x.Status == "Scheduled",
                cancellationToken);

        var inProgressCount =
            await baseQuery.CountAsync(
                x =>
                    !x.IsFinalized &&
                    x.Status == "In Progress",
                cancellationToken);

        var summary =
            new AssessmentLandingSummary(
                totalCount,
                Math.Max(
                    0,
                    totalCount - completedCount),
                scheduledCount,
                inProgressCount,
                completedCount);

        IQueryable<Assessment> query =
            baseQuery;

        if (
            !string.IsNullOrWhiteSpace(
                request.Search)
        )
        {
            var search =
                request.Search
                    .Trim()
                    .ToLowerInvariant();

            query =
                query.Where(
                    x =>
                        x.Name
                            .ToLower()
                            .Contains(
                                search) ||
                        x.Framework
                            .ToLower()
                            .Contains(
                                search) ||
                        x.Level
                            .ToLower()
                            .Contains(
                                search) ||
                        x.Revision
                            .ToLower()
                            .Contains(
                                search));
        }

        if (request.ActiveOnly)
        {
            query =
                query.Where(
                    x =>
                        !x.IsFinalized &&
                        x.Status != "Completed" &&
                        x.Status != "Finalized");
        }

        if (request.Statuses.Count > 0)
        {
            var includeCompleted =
                request.Statuses.Any(
                    x =>
                        string.Equals(
                            x,
                            "Completed",
                            StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(
                            x,
                            "Finalized",
                            StringComparison.OrdinalIgnoreCase));

            var nonCompletedStatuses =
                request.Statuses
                    .Where(
                        x =>
                            !string.Equals(
                                x,
                                "Completed",
                                StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(
                                x,
                                "Finalized",
                                StringComparison.OrdinalIgnoreCase))
                    .Distinct(
                        StringComparer.OrdinalIgnoreCase)
                    .ToArray();

            query =
                query.Where(
                    x =>
                        (
                            includeCompleted &&
                            (
                                x.IsFinalized ||
                                x.Status == "Completed" ||
                                x.Status == "Finalized"
                            )
                        ) ||
                        (
                            !x.IsFinalized &&
                            nonCompletedStatuses.Contains(
                                x.Status)
                        ));
        }

        if (request.FrameworkIds.Count > 0)
        {
            var frameworkIds =
                request.FrameworkIds
                    .Distinct()
                    .ToArray();

            query =
                query.Where(
                    x =>
                        x.FrameworkId.HasValue &&
                        frameworkIds.Contains(
                            x.FrameworkId.Value));
        }

        if (
            request.ServiceAgreementIds.Count >
            0
        )
        {
            var serviceAgreementIds =
                request.ServiceAgreementIds
                    .Distinct()
                    .ToArray();

            query =
                query.Where(
                    assessment =>
                        _db.Set<
                                AssessmentServiceAgreement>()
                            .Any(
                                link =>
                                    link.AssessmentId ==
                                        assessment.Id &&
                                    serviceAgreementIds
                                        .Contains(
                                            link.ServiceAgreementDefinitionId)));
        }

        if (
            request.TechnologyIds.Count >
            0
        )
        {
            var technologyIds =
                request.TechnologyIds
                    .Distinct()
                    .ToArray();

            query =
                query.Where(
                    assessment =>
                        _db.Set<
                                AssessmentInScopeTechnology>()
                            .Any(
                                link =>
                                    link.AssessmentId ==
                                        assessment.Id &&
                                    link.IsInScope &&
                                    technologyIds
                                        .Contains(
                                            link.InScopeTechnologyDefinitionId)));
        }

        if (
            request.AssessmentDateFrom
                .HasValue
        )
        {
            var from =
                DateTime.SpecifyKind(
                    request.AssessmentDateFrom
                        .Value
                        .ToDateTime(
                            TimeOnly.MinValue),
                    DateTimeKind.Utc);

            query =
                query.Where(
                    x =>
                        x.AssessmentDate
                            .HasValue &&
                        x.AssessmentDate.Value >=
                            from);
        }

        if (
            request.AssessmentDateTo
                .HasValue
        )
        {
            var exclusiveTo =
                DateTime.SpecifyKind(
                    request.AssessmentDateTo
                        .Value
                        .AddDays(1)
                        .ToDateTime(
                            TimeOnly.MinValue),
                    DateTimeKind.Utc);

            query =
                query.Where(
                    x =>
                        x.AssessmentDate
                            .HasValue &&
                        x.AssessmentDate.Value <
                            exclusiveTo);
        }

        var filteredCount =
            await query.CountAsync(
                cancellationToken);

        var descending =
            string.Equals(
                request.Direction,
                "desc",
                StringComparison.OrdinalIgnoreCase);

        query =
            request.Sort switch
            {
                "name" =>
                    descending
                        ? query
                            .OrderByDescending(
                                x => x.Name)
                            .ThenBy(
                                x => x.Id)
                        : query
                            .OrderBy(
                                x => x.Name)
                            .ThenBy(
                                x => x.Id),

                "assessmentdate" =>
                    descending
                        ? query
                            .OrderBy(
                                x =>
                                    x.AssessmentDate ==
                                    null)
                            .ThenByDescending(
                                x =>
                                    x.AssessmentDate)
                            .ThenBy(
                                x => x.Id)
                        : query
                            .OrderBy(
                                x =>
                                    x.AssessmentDate ==
                                    null)
                            .ThenBy(
                                x =>
                                    x.AssessmentDate)
                            .ThenBy(
                                x => x.Id),

                "status" =>
                    descending
                        ? query
                            .OrderByDescending(
                                x =>
                                    x.IsFinalized ||
                                    x.Status ==
                                        "Completed" ||
                                    x.Status ==
                                        "Finalized"
                                        ? CompletedStatus
                                        : x.Status)
                            .ThenBy(
                                x => x.Name)
                        : query
                            .OrderBy(
                                x =>
                                    x.IsFinalized ||
                                    x.Status ==
                                        "Completed" ||
                                    x.Status ==
                                        "Finalized"
                                        ? CompletedStatus
                                        : x.Status)
                            .ThenBy(
                                x => x.Name),

                "framework" =>
                    descending
                        ? query
                            .OrderByDescending(
                                x => x.Framework)
                            .ThenBy(
                                x => x.Name)
                        : query
                            .OrderBy(
                                x => x.Framework)
                            .ThenBy(
                                x => x.Name),

                "progress" =>
                    descending
                        ? query
                            .OrderByDescending(
                                x =>
                                    x.ProgressPercent)
                            .ThenBy(
                                x => x.Name)
                        : query
                            .OrderBy(
                                x =>
                                    x.ProgressPercent)
                            .ThenBy(
                                x => x.Name),

                "readiness" =>
                    descending
                        ? query
                            .OrderBy(
                                x =>
                                    x.ReadinessPercent ==
                                    null)
                            .ThenByDescending(
                                x =>
                                    x.ReadinessPercent)
                            .ThenBy(
                                x => x.Name)
                        : query
                            .OrderBy(
                                x =>
                                    x.ReadinessPercent ==
                                    null)
                            .ThenBy(
                                x =>
                                    x.ReadinessPercent)
                            .ThenBy(
                                x => x.Name),

                "score" =>
                    descending
                        ? query
                            .OrderBy(
                                x =>
                                    x.CurrentScore ==
                                    null)
                            .ThenByDescending(
                                x =>
                                    x.CurrentScore)
                            .ThenBy(
                                x => x.Name)
                        : query
                            .OrderBy(
                                x =>
                                    x.CurrentScore ==
                                    null)
                            .ThenBy(
                                x =>
                                    x.CurrentScore)
                            .ThenBy(
                                x => x.Name),

                _ =>
                    descending
                        ? query
                            .OrderByDescending(
                                x =>
                                    x.UpdatedAtUtc ??
                                    x.CreatedAtUtc)
                            .ThenBy(
                                x => x.Id)
                        : query
                            .OrderBy(
                                x =>
                                    x.UpdatedAtUtc ??
                                    x.CreatedAtUtc)
                            .ThenBy(
                                x => x.Id)
            };

        var offset =
            (request.Page - 1) *
            request.PageSize;

        var rows =
            await query
                .Skip(offset)
                .Take(request.PageSize)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.Name,
                            x.Description,
                            x.FrameworkId,
                            x.Framework,
                            x.Level,
                            x.Revision,
                            x.AssessmentType,
                            x.Status,
                            x.AssessmentDate,
                            x.ProgressPercent,
                            x.ReadinessPercent,
                            x.CurrentScore,
                            x.MaximumScore,
                            x.ScoringComplete,
                            x.IsFinalized,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc
                        })
                .ToListAsync(
                    cancellationToken);

        var pageAssessmentIds =
            rows
                .Select(
                    x => x.Id)
                .ToArray();

        IReadOnlyList<
            AssessmentLandingFrameworkNodeProjection>
            frameworkNodes =
                Array.Empty<
                    AssessmentLandingFrameworkNodeProjection>();

        IReadOnlyDictionary<
            Guid,
            IReadOnlyCollection<string>>
            preparationStatusesByNodeId =
                new Dictionary<
                    Guid,
                    IReadOnlyCollection<string>>();

        IReadOnlyList<
            AssessmentLandingResourceProjection>
            resourceRows =
                Array.Empty<
                    AssessmentLandingResourceProjection>();

        if (pageAssessmentIds.Length > 0)
        {
            frameworkNodes =
                await _db
                    .AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        node =>
                            pageAssessmentIds
                                .Contains(
                                    node.AssessmentId))
                    .Select(
                        node =>
                            new AssessmentLandingFrameworkNodeProjection(
                                node.AssessmentId,
                                node.Id,
                                node.ParentAssessmentNodeId,
                                node.CanonicalType,
                                node.DisplayType,
                                node.IsAssessable,
                                node.Determination))
                    .ToListAsync(
                        cancellationToken);

            /*
             * Readiness is an Objective Preparation projection.
             * Load canonical operational states for the current
             * landing page in one query and reuse them for all
             * Domain / Control / Objective readiness rollups.
             */
            var objectiveOperationalStates =
                await _db.Set<
                        AssessmentObjectiveOperationalState>()
                    .AsNoTracking()
                    .Include(
                        state =>
                            state.PreparationStatuses)
                    .Where(
                        state =>
                            pageAssessmentIds
                                .Contains(
                                    state.AssessmentId))
                    .ToListAsync(
                        cancellationToken);

            preparationStatusesByNodeId =
                objectiveOperationalStates
                    .ToDictionary(
                        state =>
                            state.AssessmentFrameworkNodeId,
                        state =>
                            (
                                IReadOnlyCollection<string>
                            )
                            state.PreparationStatuses
                                .Select(
                                    status =>
                                        status.Status)
                                .ToArray());

            resourceRows =
                await (
                    from assignment in
                        _db.Set<
                                AssessmentResourceAssignment>()
                            .AsNoTracking()
                    join role in
                        _db.Set<
                                ResourceRoleDefinition>()
                            .AsNoTracking()
                        on assignment
                            .ResourceRoleDefinitionId
                        equals role.Id
                    where
                        pageAssessmentIds
                            .Contains(
                                assignment.AssessmentId) &&
                        assignment.IsActive &&
                        assignment.IsPrimary &&
                        !role.IsArchived
                    select
                        new AssessmentLandingResourceProjection(
                            assignment.AssessmentId,
                            assignment.Id,
                            role.Id,
                            role.RoleKey,
                            role.Name,
                            assignment.AssignedUserId,
                            assignment.EffectiveFromUtc,
                            assignment.AssignedAtUtc)
                )
                .ToListAsync(
                    cancellationToken);
        }

        var readinessByAssessment =
            frameworkNodes
                .GroupBy(
                    node =>
                        node.AssessmentId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        AssessmentLandingReadinessBuilder.Build(
                            group.ToArray(),
                            preparationStatusesByNodeId));
        var primaryResourcesByAssessment =
            resourceRows
                .GroupBy(
                    resource =>
                        resource.AssessmentId)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group
                            .OrderBy(
                                resource =>
                                    resource.RoleName)
                            .ThenBy(
                                resource =>
                                    resource.AssignedAtUtc)
                            .Select(
                                resource =>
                                    new AssessmentLandingAssignedResource(
                                        resource.AssignmentId,
                                        resource.ResourceRoleDefinitionId,
                                        resource.RoleKey,
                                        resource.RoleName,
                                        resource.AssignedUserId,
                                        null,
                                        resource.EffectiveFromUtc,
                                        resource.AssignedAtUtc))
                            .ToArray());

        var items =
            rows
                .Select(
                    x =>
                    {
                        var readiness =
                            readinessByAssessment
                                .TryGetValue(
                                    x.Id,
                                    out var resolvedReadiness)
                                ? resolvedReadiness
                                : EmptyReadiness();

                        var primaryResources =
                            primaryResourcesByAssessment
                                .TryGetValue(
                                    x.Id,
                                    out var resolvedResources)
                                ? resolvedResources
                                : Array.Empty<
                                    AssessmentLandingAssignedResource>();

                        return new AssessmentLandingItem(
                            x.Id,
                            x.Name,
                            x.Description,
                            x.FrameworkId,
                            x.Framework,
                            x.Level,
                            x.Revision,
                            x.AssessmentType,
                            NormalizeStatus(
                                x.Status,
                                x.IsFinalized),
                            x.AssessmentDate,
                            x.ProgressPercent,
                            x.ReadinessPercent,
                            x.CurrentScore,
                            x.MaximumScore,
                            x.ScoringComplete,
                            x.IsFinalized,
                            readiness.Domains,
                            readiness.Controls,
                            readiness.Objectives,
                            primaryResources,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc);
                    })
                .ToArray();
        return new AssessmentLandingResult(
            items,
            filteredCount,
            request.Page,
            request.PageSize,
            summary);
    }

    public async Task<
            AssessmentLandingFilterOptions>
        GetFilterOptionsAsync(
            CancellationToken cancellationToken =
                default)
    {
        var statusRows =
            await _db.Assessments
                .AsNoTracking()
                .Select(
                    x =>
                        new
                        {
                            x.Status,
                            x.IsFinalized
                        })
                .ToListAsync(
                    cancellationToken);

        var statuses =
            statusRows
                .Select(
                    x =>
                        NormalizeStatus(
                            x.Status,
                            x.IsFinalized))
                .Where(
                    x =>
                        !string.IsNullOrWhiteSpace(
                            x))
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    x => x)
                .ToArray();

        var frameworkRows =
            await _db.Assessments
                .AsNoTracking()
                .Where(
                    x =>
                        x.FrameworkId.HasValue)
                .Select(
                    x =>
                        new
                        {
                            Id =
                                x.FrameworkId!.Value,
                            x.Framework
                        })
                .ToListAsync(
                    cancellationToken);

        var frameworks =
            frameworkRows
                .GroupBy(
                    x => x.Id)
                .Select(
                    group =>
                        new AssessmentLandingFilterOption(
                            group.Key,
                            group
                                .Select(
                                    x =>
                                        x.Framework)
                                .FirstOrDefault(
                                    x =>
                                        !string
                                            .IsNullOrWhiteSpace(
                                                x)) ??
                            group.Key.ToString()))
                .OrderBy(
                    x => x.Name)
                .ToArray();

        var usedServiceAgreementIds =
            await _db.Set<
                    AssessmentServiceAgreement>()
                .AsNoTracking()
                .Select(
                    x =>
                        x.ServiceAgreementDefinitionId)
                .Distinct()
                .ToListAsync(
                    cancellationToken);

        var serviceAgreements =
            usedServiceAgreementIds.Count == 0
                ? Array.Empty<
                    AssessmentLandingFilterOption>()
                : await _db.Set<
                        ServiceAgreementDefinition>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            usedServiceAgreementIds
                                .Contains(
                                    x.Id))
                    .OrderBy(
                        x => x.Name)
                    .Select(
                        x =>
                            new AssessmentLandingFilterOption(
                                x.Id,
                                x.Name))
                    .ToArrayAsync(
                        cancellationToken);

        var usedTechnologyIds =
            await _db.Set<
                    AssessmentInScopeTechnology>()
                .AsNoTracking()
                .Where(
                    x =>
                        x.IsInScope)
                .Select(
                    x =>
                        x.InScopeTechnologyDefinitionId)
                .Distinct()
                .ToListAsync(
                    cancellationToken);

        var technologies =
            usedTechnologyIds.Count == 0
                ? Array.Empty<
                    AssessmentLandingFilterOption>()
                : await _db.Set<
                        InScopeTechnologyDefinition>()
                    .AsNoTracking()
                    .Where(
                        x =>
                            usedTechnologyIds
                                .Contains(
                                    x.Id))
                    .OrderBy(
                        x => x.Name)
                    .Select(
                        x =>
                            new AssessmentLandingFilterOption(
                                x.Id,
                                x.Name))
                    .ToArrayAsync(
                        cancellationToken);

        return new AssessmentLandingFilterOptions(
            statuses,
            frameworks,
            serviceAgreements,
            technologies);
    }

    private static AssessmentLandingReadinessBreakdown
        BuildReadinessBreakdown(
            IReadOnlyList<
                AssessmentLandingFrameworkNodeProjection>
                nodes)
    {
        var byId =
            nodes.ToDictionary(
                node =>
                    node.Id);

        var children =
            nodes
                .Where(
                    node =>
                        node.ParentAssessmentNodeId
                            .HasValue)
                .GroupBy(
                    node =>
                        node.ParentAssessmentNodeId!
                            .Value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        group.ToArray());

        var domains =
            nodes
                .Where(
                    node =>
                        IsNodeType(
                            node,
                            "domain"))
                .ToArray();

        var controls =
            nodes
                .Where(
                    node =>
                        IsNodeType(
                            node,
                            "requirement",
                            "control",
                            "practice"))
                .ToArray();

        var objectives =
            nodes
                .Where(
                    node =>
                        IsNodeType(
                            node,
                            "objective"))
                .ToArray();

        return new
            AssessmentLandingReadinessBreakdown(
                new AssessmentLandingReadinessCounts(
                    domains.Count(
                        node =>
                            IsHierarchyComplete(
                                node.Id,
                                byId,
                                children)),
                    domains.Length),

                new AssessmentLandingReadinessCounts(
                    controls.Count(
                        node =>
                            IsHierarchyComplete(
                                node.Id,
                                byId,
                                children)),
                    controls.Length),

                new AssessmentLandingReadinessCounts(
                    objectives.Count(
                        node =>
                            IsHierarchyComplete(
                                node.Id,
                                byId,
                                children)),
                    objectives.Length));
    }

    private static AssessmentLandingReadinessBreakdown
        EmptyReadiness() =>
            new(
                new AssessmentLandingReadinessCounts(
                    0,
                    0),

                new AssessmentLandingReadinessCounts(
                    0,
                    0),

                new AssessmentLandingReadinessCounts(
                    0,
                    0));

    private static bool IsHierarchyComplete(
        Guid rootId,
        IReadOnlyDictionary<
            Guid,
            AssessmentLandingFrameworkNodeProjection>
            byId,
        IReadOnlyDictionary<
            Guid,
            AssessmentLandingFrameworkNodeProjection[]>
            children)
    {
        if (
            !byId.TryGetValue(
                rootId,
                out var root)
        )
        {
            return false;
        }

        var stack =
            new Stack<
                AssessmentLandingFrameworkNodeProjection>();

        var visited =
            new HashSet<Guid>();

        stack.Push(
            root);

        var assessableCount =
            0;

        var determinedCount =
            0;

        while (stack.Count > 0)
        {
            var current =
                stack.Pop();

            if (
                !visited.Add(
                    current.Id)
            )
            {
                continue;
            }

            if (current.IsAssessable)
            {
                assessableCount++;

                if (
                    !string.IsNullOrWhiteSpace(
                        current.Determination)
                )
                {
                    determinedCount++;
                }
            }

            if (
                !children.TryGetValue(
                    current.Id,
                    out var childNodes)
            )
            {
                continue;
            }

            foreach (
                var child
                in childNodes)
            {
                stack.Push(
                    child);
            }
        }

        if (assessableCount > 0)
        {
            return
                assessableCount ==
                determinedCount;
        }

        /*
         * Objectives may be structural/non-assessable leaves.
         * Their readiness rolls up from the nearest assessable
         * ancestor instead of fabricating a direct determination.
         */
        var parentId =
            root.ParentAssessmentNodeId;

        while (
            parentId.HasValue &&
            byId.TryGetValue(
                parentId.Value,
                out var parent)
        )
        {
            if (parent.IsAssessable)
            {
                return
                    !string.IsNullOrWhiteSpace(
                        parent.Determination);
            }

            parentId =
                parent.ParentAssessmentNodeId;
        }

        return false;
    }

    private static bool IsNodeType(
        AssessmentLandingFrameworkNodeProjection node,
        params string[] expectedTypes)
    {
        var canonical =
            NormalizeNodeType(
                node.CanonicalType);

        var display =
            NormalizeNodeType(
                node.DisplayType);

        return expectedTypes.Any(
            expected =>
            {
                var normalized =
                    NormalizeNodeType(
                        expected);

                return
                    canonical ==
                        normalized ||
                    display ==
                        normalized ||
                    canonical.EndsWith(
                        normalized,
                        StringComparison.Ordinal) ||
                    display.EndsWith(
                        normalized,
                        StringComparison.Ordinal);
            });
    }

    private static string NormalizeNodeType(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value)
        )
        {
            return string.Empty;
        }

        return new string(
            value
                .Where(
                    char.IsLetterOrDigit)
                .Select(
                    char.ToLowerInvariant)
                .ToArray());
    }

    private sealed record AssessmentLandingResourceProjection(
        Guid AssessmentId,
        Guid AssignmentId,
        Guid ResourceRoleDefinitionId,
        string RoleKey,
        string RoleName,
        Guid AssignedUserId,
        DateTime EffectiveFromUtc,
        DateTime AssignedAtUtc);
    private static string NormalizeStatus(
        string status,
        bool isFinalized)
    {
        if (
            isFinalized ||
            string.Equals(
                status,
                "Completed",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                status,
                "Finalized",
                StringComparison.OrdinalIgnoreCase)
        )
        {
            return CompletedStatus;
        }

        return status.Trim();
    }
}