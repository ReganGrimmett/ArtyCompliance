using Arty.Api.Data.Tenant.Entities;
using Arty.Contracts.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Frameworks;

public sealed class FrameworkDrilldownNotFoundException
    : Exception
{
    public FrameworkDrilldownNotFoundException(
        string message)
        : base(message)
    {
    }
}

public sealed class FrameworkDrilldownValidationException
    : Exception
{
    public FrameworkDrilldownValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed record FrameworkDrilldownHierarchyQuery(
    Guid? ParentNodeId,
    bool SearchAll,
    string? Search,
    string? CanonicalType,
    string? SortBy,
    string? SortDirection,
    int? Page,
    int? PageSize);

public sealed record FrameworkDrilldownUsageQuery(
    Guid? LogicalNodeId,
    string? Search,
    string? Status,
    string? AssessmentType,
    string? SortBy,
    string? SortDirection,
    int? Page,
    int? PageSize);

public sealed class FrameworkDrilldownTenantService
{
    private const int DefaultPageSize = 50;
    private const int MaximumPageSize = 200;
    private const int MaximumSearchLength = 200;

    private readonly TenantDbContext _db;

    public FrameworkDrilldownTenantService(
        TenantDbContext db)
    {
        _db =
            db ??
            throw new ArgumentNullException(
                nameof(db));
    }

    /*
     * STEP238HB_CANONICAL_FRAMEWORK_DRILLDOWN_READ_MODEL
     *
     * Read APIs below always operate on one exact Framework Version.
     * Stable LogicalNodeId is semantic identity; FrameworkNode.Id is
     * version-specific persistence identity.
     */

    public async Task<FrameworkDrilldownOverviewResponse>
        GetOverviewAsync(
            Guid frameworkId,
            Guid? requestedVersionId,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            frameworkId,
            nameof(frameworkId));

        var framework =
            await RequireFrameworkAsync(
                frameworkId,
                cancellationToken);

        var version =
            await ResolveOverviewVersionAsync(
                framework,
                requestedVersionId,
                cancellationToken);

        if (version is null)
        {
            return
                new FrameworkDrilldownOverviewResponse(
                    framework.Id,
                    framework.Code,
                    framework.Name,
                    framework.Description,
                    framework.Layer,
                    framework.OriginOrganizationId,
                    framework.CurrentPublishedVersionId,
                    framework.IsArchived,
                    null,
                    0,
                    0,
                    0,
                    0,
                    0,
                    null,
                    EmptyRelationships(
                        framework.Id));
        }

        var nodeQuery =
            _db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkVersionId ==
                            version.Id);

        var nodeCount =
            await nodeQuery.CountAsync(
                cancellationToken);

        var domainCount =
            await nodeQuery.CountAsync(
                value =>
                    value.CanonicalType ==
                        "Domain" ||
                    value.CanonicalType ==
                        "Family",
                cancellationToken);

        var controlCount =
            await nodeQuery.CountAsync(
                value =>
                    value.CanonicalType ==
                        "Control" ||
                    value.CanonicalType ==
                        "Requirement",
                cancellationToken);

        var objectiveCount =
            await nodeQuery.CountAsync(
                value =>
                    value.CanonicalType ==
                        "Objective" ||
                    value.CanonicalType ==
                        "SubObjective",
                cancellationToken);

        var otherCount =
            nodeCount -
            domainCount -
            controlCount -
            objectiveCount;

        var scoring =
            await (
                from profile
                in _db.FrameworkScoringProfiles
                    .AsNoTracking()
                where
                    profile.FrameworkVersionId ==
                    version.Id
                select
                    new FrameworkDrilldownScoringSummaryResponse(
                        profile.Name,
                        profile.Method,
                        profile.PresetKey,
                        profile.InitialScore,
                        profile.AllowNegativeScores,
                        profile.MinimumScore,
                        profile.MaximumScore,
                        profile.Rules.Count(),
                        nodeQuery.Count(
                            node =>
                                node.IsScoreBearing))
            )
            .SingleOrDefaultAsync(
                cancellationToken);

        var relationships =
            await GetRelationshipSummaryCoreAsync(
                framework.Id,
                version.Id,
                logicalNodeId: null,
                physicalNodeId: null,
                cancellationToken);

        return
            new FrameworkDrilldownOverviewResponse(
                framework.Id,
                framework.Code,
                framework.Name,
                framework.Description,
                framework.Layer,
                framework.OriginOrganizationId,
                framework.CurrentPublishedVersionId,
                framework.IsArchived,
                ToVersion(
                    framework,
                    version),
                nodeCount,
                domainCount,
                controlCount,
                objectiveCount,
                Math.Max(
                    0,
                    otherCount),
                scoring,
                relationships);
    }

    public async Task<FrameworkDrilldownHierarchyResponse>
        GetHierarchyAsync(
            Guid frameworkId,
            Guid frameworkVersionId,
            FrameworkDrilldownHierarchyQuery request,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            frameworkId,
            nameof(frameworkId));

        RequireIdentifier(
            frameworkVersionId,
            nameof(frameworkVersionId));

        ArgumentNullException.ThrowIfNull(
            request);

        _ =
            await RequireVersionAsync(
                frameworkId,
                frameworkVersionId,
                cancellationToken);

        var page =
            NormalizePage(
                request.Page);

        var pageSize =
            NormalizePageSize(
                request.PageSize);

        var search =
            NormalizeSearch(
                request.Search);

        var canonicalType =
            NormalizeOptional(
                request.CanonicalType);

        var sortBy =
            NormalizeHierarchySort(
                request.SortBy);

        var sortDirection =
            NormalizeDirection(
                request.SortDirection);

        var nodes =
            await LoadNodeIndexAsync(
                frameworkVersionId,
                cancellationToken);

        var nodeById =
            nodes.ToDictionary(
                value =>
                    value.Id);

        var childrenByParent =
            BuildChildrenLookup(
                nodes);

        if (
            request.ParentNodeId.HasValue &&
            !nodeById.ContainsKey(
                request.ParentNodeId.Value))
        {
            throw NotFound(
                "The requested Framework parent node does not belong to the selected Framework Version.");
        }

        IQueryable<FrameworkNode> query =
            _db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (!request.SearchAll)
        {
            query =
                request.ParentNodeId.HasValue
                    ? query.Where(
                        value =>
                            value.ParentNodeId ==
                            request.ParentNodeId.Value)
                    : query.Where(
                        value =>
                            value.ParentNodeId ==
                            null);
        }

        if (search is not null)
        {
            var searchLower =
                search.ToLowerInvariant();

            query =
                query.Where(
                    value =>
                        value.Key
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        value.Code
                            .ToLower()
                            .Contains(
                                searchLower) ||
                        value.Title
                            .ToLower()
                            .Contains(
                                searchLower));
        }

        query =
            ApplyCanonicalTypeFilter(
                query,
                canonicalType);

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var ordered =
            ApplyHierarchySort(
                query,
                sortBy,
                sortDirection);

        var ids =
            await ordered
                .Skip(
                    (page - 1) *
                    pageSize)
                .Take(
                    pageSize)
                .Select(
                    value =>
                        value.Id)
                .ToArrayAsync(
                    cancellationToken);

        var items =
            ids
                .Select(
                    id =>
                        BuildHierarchyItem(
                            nodeById[id],
                            nodeById,
                            childrenByParent))
                .ToArray();

        return
            new FrameworkDrilldownHierarchyResponse(
                frameworkId,
                frameworkVersionId,
                request.ParentNodeId,
                request.SearchAll,
                search,
                canonicalType,
                sortBy,
                sortDirection,
                totalCount,
                page,
                pageSize,
                items);
    }

    public async Task<FrameworkDrilldownNodeDetailResponse>
        GetNodeAsync(
            Guid frameworkId,
            Guid frameworkVersionId,
            Guid nodeId,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            frameworkId,
            nameof(frameworkId));

        RequireIdentifier(
            frameworkVersionId,
            nameof(frameworkVersionId));

        RequireIdentifier(
            nodeId,
            nameof(nodeId));

        var framework =
            await RequireFrameworkAsync(
                frameworkId,
                cancellationToken);

        var version =
            await RequireVersionAsync(
                frameworkId,
                frameworkVersionId,
                cancellationToken);

        var node =
            await _db.FrameworkNodes
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            nodeId &&
                        value.FrameworkVersionId ==
                            frameworkVersionId,
                    cancellationToken);

        if (node is null)
        {
            throw NotFound(
                "The requested Framework node does not belong to the selected Framework Version.");
        }

        var nodes =
            await LoadNodeIndexAsync(
                frameworkVersionId,
                cancellationToken);

        var nodeById =
            nodes.ToDictionary(
                value =>
                    value.Id);

        var childrenByParent =
            BuildChildrenLookup(
                nodes);

        if (!nodeById.TryGetValue(
                node.Id,
                out var indexedNode))
        {
            throw InvalidHierarchy(
                "The requested Framework node is missing from its own version hierarchy.");
        }

        var descendantCounts =
            CountDescendants(
                indexedNode.Id,
                childrenByParent);

        var scoringRule =
            await (
                from rule
                in _db.FrameworkScoringRules
                    .AsNoTracking()
                join profile
                    in _db.FrameworkScoringProfiles
                        .AsNoTracking()
                    on rule.FrameworkScoringProfileId
                    equals profile.Id
                where
                    profile.FrameworkVersionId ==
                        frameworkVersionId &&
                    rule.FrameworkNodeId ==
                        node.Id
                select
                    new FrameworkDrilldownScoringRuleResponse(
                        rule.Id,
                        rule.MetDelta,
                        rule.NotMetDelta,
                        rule.NeedsEvidenceDelta,
                        rule.NotApplicableDelta,
                        rule.IsRequiredForCompletion)
            )
            .SingleOrDefaultAsync(
                cancellationToken);

        return
            new FrameworkDrilldownNodeDetailResponse(
                framework.Id,
                framework.Code,
                framework.Name,
                version.Id,
                version.VersionLabel,
                version.Revision,
                version.Level,
                version.Profile,
                node.Id,
                node.LogicalNodeId,
                node.ParentNodeId,
                node.Key,
                node.CanonicalType,
                node.DisplayType,
                node.Code,
                node.Title,
                node.Description,
                node.Guidance,
                node.Discussion,
                node.FurtherDiscussion,
                node.SourceDocument,
                node.SourceVersion,
                node.SourcePublication,
                node.SourceUrl,
                node.SourceSha256,
                node.SourceReference,
                node.SourcePageStart,
                node.SourcePageEnd,
                node.ObjectiveSourcePage,
                node.DiscussionSourcePage,
                node.FurtherDiscussionSourcePageStart,
                node.FurtherDiscussionSourcePageEnd,
                node.SortOrder,
                node.IsAssessable,
                node.IsScoreBearing,
                node.AllowNotApplicable,
                node.RollupFromChildren,
                node.InheritanceAllowed,
                node.IsSupplemental,
                ChildCount(
                    indexedNode.Id,
                    childrenByParent),
                descendantCounts.Domains,
                descendantCounts.Controls,
                descendantCounts.Objectives,
                BuildBreadcrumbs(
                    indexedNode,
                    nodeById),
                scoringRule);
    }

    public async Task<
        FrameworkDrilldownRelationshipSummaryResponse>
        GetRelationshipsAsync(
            Guid frameworkId,
            Guid frameworkVersionId,
            Guid? logicalNodeId,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            frameworkId,
            nameof(frameworkId));

        RequireIdentifier(
            frameworkVersionId,
            nameof(frameworkVersionId));

        _ =
            await RequireVersionAsync(
                frameworkId,
                frameworkVersionId,
                cancellationToken);

        Guid? physicalNodeId =
            null;

        if (logicalNodeId.HasValue)
        {
            if (
                logicalNodeId.Value ==
                Guid.Empty)
            {
                throw Validation(
                    "framework.drilldown.logical_node_required",
                    "Logical node identifiers cannot be empty.");
            }

            physicalNodeId =
                await _db.FrameworkNodes
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.FrameworkVersionId ==
                                frameworkVersionId &&
                            value.LogicalNodeId ==
                                logicalNodeId.Value)
                    .Select(
                        value =>
                            (Guid?)value.Id)
                    .SingleOrDefaultAsync(
                        cancellationToken);

            if (!physicalNodeId.HasValue)
            {
                throw NotFound(
                    "The requested logical Framework node does not belong to the selected Framework Version.");
            }
        }

        return
            await GetRelationshipSummaryCoreAsync(
                frameworkId,
                frameworkVersionId,
                logicalNodeId,
                physicalNodeId,
                cancellationToken);
    }

    public async Task<FrameworkDrilldownUsageResponse>
        GetUsageAsync(
            Guid frameworkId,
            Guid frameworkVersionId,
            FrameworkDrilldownUsageQuery request,
            CancellationToken cancellationToken = default)
    {
        RequireIdentifier(
            frameworkId,
            nameof(frameworkId));

        RequireIdentifier(
            frameworkVersionId,
            nameof(frameworkVersionId));

        ArgumentNullException.ThrowIfNull(
            request);

        _ =
            await RequireVersionAsync(
                frameworkId,
                frameworkVersionId,
                cancellationToken);

        var page =
            NormalizePage(
                request.Page);

        var pageSize =
            NormalizePageSize(
                request.PageSize);

        var search =
            NormalizeSearch(
                request.Search);

        var status =
            NormalizeOptional(
                request.Status);

        var assessmentType =
            NormalizeOptional(
                request.AssessmentType);

        var sortBy =
            NormalizeUsageSort(
                request.SortBy);

        var sortDirection =
            NormalizeDirection(
                request.SortDirection);

        IQueryable<Assessment> query =
            _db.Assessments
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkId ==
                            frameworkId &&
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (request.LogicalNodeId.HasValue)
        {
            if (
                request.LogicalNodeId.Value ==
                Guid.Empty)
            {
                throw Validation(
                    "framework.drilldown.logical_node_required",
                    "Logical node identifiers cannot be empty.");
            }

            var nodeExists =
                await _db.FrameworkNodes
                    .AsNoTracking()
                    .AnyAsync(
                        value =>
                            value.FrameworkVersionId ==
                                frameworkVersionId &&
                            value.LogicalNodeId ==
                                request.LogicalNodeId.Value,
                        cancellationToken);

            if (!nodeExists)
            {
                throw NotFound(
                    "The requested logical Framework node does not belong to the selected Framework Version.");
            }

            var assessmentIds =
                _db.AssessmentFrameworkNodes
                    .AsNoTracking()
                    .Where(
                        value =>
                            value.FrameworkVersionId ==
                                frameworkVersionId &&
                            value.LogicalNodeId ==
                                request.LogicalNodeId.Value)
                    .Select(
                        value =>
                            value.AssessmentId)
                    .Distinct();

            query =
                query.Where(
                    value =>
                        assessmentIds.Contains(
                            value.Id));
        }

        if (search is not null)
        {
            var searchLower =
                search.ToLowerInvariant();

            query =
                query.Where(
                    value =>
                        value.Name
                            .ToLower()
                            .Contains(
                                searchLower));
        }

        if (status is not null)
        {
            query =
                query.Where(
                    value =>
                        value.Status ==
                            status);
        }

        if (assessmentType is not null)
        {
            query =
                query.Where(
                    value =>
                        value.AssessmentType ==
                            assessmentType);
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var ordered =
            ApplyUsageSort(
                query,
                sortBy,
                sortDirection);

        var items =
            await ordered
                .Skip(
                    (page - 1) *
                    pageSize)
                .Take(
                    pageSize)
                .Select(
                    value =>
                        new FrameworkDrilldownAssessmentUsageResponse(
                            value.Id,
                            value.Name,
                            value.AssessmentType,
                            value.Status,
                            value.IsFinalized,
                            value.ProgressPercent,
                            value.ReadinessPercent,
                            value.CreatedAtUtc,
                            value.UpdatedAtUtc))
                .ToArrayAsync(
                    cancellationToken);

        return
            new FrameworkDrilldownUsageResponse(
                frameworkId,
                frameworkVersionId,
                request.LogicalNodeId,
                search,
                status,
                assessmentType,
                sortBy,
                sortDirection,
                totalCount,
                page,
                pageSize,
                items);
    }

    private async Task<
        FrameworkDrilldownRelationshipSummaryResponse>
        GetRelationshipSummaryCoreAsync(
            Guid frameworkId,
            Guid frameworkVersionId,
            Guid? logicalNodeId,
            Guid? physicalNodeId,
            CancellationToken cancellationToken)
    {
        var assessmentNodeQuery =
            _db.AssessmentFrameworkNodes
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (logicalNodeId.HasValue)
        {
            assessmentNodeQuery =
                assessmentNodeQuery.Where(
                    value =>
                        value.LogicalNodeId ==
                            logicalNodeId.Value);
        }

        var assessmentNodeCount =
            await assessmentNodeQuery
                .CountAsync(
                    cancellationToken);

        var assessmentIds =
            assessmentNodeQuery
                .Select(
                    value =>
                        value.AssessmentId)
                .Distinct();

        var assessmentQuery =
            _db.Assessments
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkId ==
                            frameworkId &&
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (logicalNodeId.HasValue)
        {
            assessmentQuery =
                assessmentQuery.Where(
                    value =>
                        assessmentIds.Contains(
                            value.Id));
        }

        var assessmentCount =
            await assessmentQuery.CountAsync(
                cancellationToken);

        var artifactDefinitionMappings =
            _db.Set<
                    ArtifactDefinitionFrameworkMapping>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkId ==
                            frameworkId &&
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (logicalNodeId.HasValue)
        {
            artifactDefinitionMappings =
                artifactDefinitionMappings.Where(
                    value =>
                        value.LogicalNodeId ==
                            logicalNodeId.Value);
        }

        var artifactDefinitionMappingCount =
            await artifactDefinitionMappings
                .CountAsync(
                    cancellationToken);

        var organizationArtifactMappings =
            _db.Set<
                    OrganizationArtifactObjectiveMapping>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkId ==
                            frameworkId &&
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (logicalNodeId.HasValue)
        {
            organizationArtifactMappings =
                organizationArtifactMappings.Where(
                    value =>
                        value.LogicalNodeId ==
                            logicalNodeId.Value);
        }

        var organizationArtifactMappingCount =
            await organizationArtifactMappings
                .CountAsync(
                    cancellationToken);

        var evidenceBindings =
            _db.Set<
                    AssessmentArtifactRequirementControlBinding>()
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkVersionIdSnapshot ==
                            frameworkVersionId);

        if (logicalNodeId.HasValue)
        {
            evidenceBindings =
                evidenceBindings.Where(
                    value =>
                        value.LogicalNodeIdSnapshot ==
                            logicalNodeId.Value);
        }

        var evidenceBindingCount =
            await evidenceBindings.CountAsync(
                cancellationToken);

        var sourceLinks =
            _db.FrameworkSourceDocumentLinks
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkVersionId ==
                            frameworkVersionId);

        if (physicalNodeId.HasValue)
        {
            sourceLinks =
                sourceLinks.Where(
                    value =>
                        value.FrameworkNodeId ==
                            physicalNodeId.Value);
        }

        var sourceDocumentLinkCount =
            await sourceLinks.CountAsync(
                cancellationToken);

        /*
         * Semantic bridges are version-level relationships.
         * They never imply that historical downstream rows were
         * repointed to this version.
         */
        var semanticBridgeCount =
            await _db
                .Set<FrameworkVersionSemanticBridge>()
                .AsNoTracking()
                .CountAsync(
                    value =>
                        value.FrameworkId ==
                            frameworkId &&
                        (
                            value.SourceFrameworkVersionId ==
                                frameworkVersionId ||
                            value.TargetFrameworkVersionId ==
                                frameworkVersionId
                        ),
                    cancellationToken);

        return
            new FrameworkDrilldownRelationshipSummaryResponse(
                frameworkId,
                frameworkVersionId,
                logicalNodeId,
                logicalNodeId.HasValue,
                assessmentCount,
                assessmentNodeCount,
                artifactDefinitionMappingCount,
                organizationArtifactMappingCount,
                evidenceBindingCount,
                sourceDocumentLinkCount,
                semanticBridgeCount);
    }

    private async Task<FrameworkDefinition>
        RequireFrameworkAsync(
            Guid frameworkId,
            CancellationToken cancellationToken)
    {
        var framework =
            await _db.Frameworks
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            frameworkId,
                    cancellationToken);

        if (framework is null)
        {
            throw NotFound(
                "Framework was not found in the Target Organization tenant.");
        }

        return framework;
    }

    private async Task<FrameworkVersion>
        RequireVersionAsync(
            Guid frameworkId,
            Guid frameworkVersionId,
            CancellationToken cancellationToken)
    {
        var version =
            await _db.FrameworkVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            frameworkVersionId &&
                        value.FrameworkId ==
                            frameworkId,
                    cancellationToken);

        if (version is null)
        {
            throw NotFound(
                "Framework Version was not found for the selected Framework.");
        }

        return version;
    }

    private async Task<FrameworkVersion?>
        ResolveOverviewVersionAsync(
            FrameworkDefinition framework,
            Guid? requestedVersionId,
            CancellationToken cancellationToken)
    {
        if (requestedVersionId.HasValue)
        {
            if (
                requestedVersionId.Value ==
                Guid.Empty)
            {
                throw Validation(
                    "framework.drilldown.version_required",
                    "Framework Version identifiers cannot be empty.");
            }

            return
                await RequireVersionAsync(
                    framework.Id,
                    requestedVersionId.Value,
                    cancellationToken);
        }

        if (framework.CurrentPublishedVersionId.HasValue)
        {
            var current =
                await _db.FrameworkVersions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        value =>
                            value.Id ==
                                framework
                                    .CurrentPublishedVersionId
                                    .Value &&
                            value.FrameworkId ==
                                framework.Id,
                        cancellationToken);

            if (current is null)
            {
                throw Validation(
                    "framework.drilldown.current_version_invalid",
                    "The Framework current-version pointer does not resolve to a version owned by the Framework.");
            }

            return current;
        }

        return
            await _db.FrameworkVersions
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkId ==
                            framework.Id)
                .OrderByDescending(
                    value =>
                        value.PublishedAtUtc ??
                        value.CreatedAtUtc)
                .ThenByDescending(
                    value =>
                        value.CreatedAtUtc)
                .FirstOrDefaultAsync(
                    cancellationToken);
    }

    private async Task<IReadOnlyList<NodeIndexItem>>
        LoadNodeIndexAsync(
            Guid frameworkVersionId,
            CancellationToken cancellationToken)
    {
        var nodes =
            await _db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    value =>
                        value.FrameworkVersionId ==
                            frameworkVersionId)
                .Select(
                    value =>
                        new NodeIndexItem(
                            value.Id,
                            value.LogicalNodeId,
                            value.ParentNodeId,
                            value.Key,
                            value.CanonicalType,
                            value.DisplayType,
                            value.Code,
                            value.Title,
                            value.SortOrder,
                            value.IsAssessable,
                            value.IsScoreBearing,
                            value.AllowNotApplicable,
                            value.RollupFromChildren,
                            value.InheritanceAllowed,
                            value.IsSupplemental))
                .ToArrayAsync(
                    cancellationToken);

        var ids =
            nodes
                .Select(
                    value =>
                        value.Id)
                .ToHashSet();

        var invalidParent =
            nodes.FirstOrDefault(
                value =>
                    value.ParentNodeId.HasValue &&
                    !ids.Contains(
                        value.ParentNodeId.Value));

        if (invalidParent is not null)
        {
            throw InvalidHierarchy(
                $"Framework node '{invalidParent.Code}' references a parent outside the selected Framework Version.");
        }

        foreach (var node in nodes)
        {
            _ =
                BuildBreadcrumbs(
                    node,
                    nodes.ToDictionary(
                        value =>
                            value.Id));
        }

        return nodes;
    }

    private static
        IReadOnlyDictionary<
            Guid,
            IReadOnlyList<NodeIndexItem>>
        BuildChildrenLookup(
            IReadOnlyList<NodeIndexItem> nodes)
    {
        return
            nodes
                .Where(
                    value =>
                        value.ParentNodeId.HasValue)
                .GroupBy(
                    value =>
                        value.ParentNodeId!.Value)
                .ToDictionary(
                    group =>
                        group.Key,
                    group =>
                        (IReadOnlyList<NodeIndexItem>)
                        group
                            .OrderBy(
                                value =>
                                    value.SortOrder)
                            .ThenBy(
                                value =>
                                    value.Code,
                                StringComparer.OrdinalIgnoreCase)
                            .ThenBy(
                                value =>
                                    value.Id)
                            .ToArray());
    }

    private static FrameworkDrilldownHierarchyItemResponse
        BuildHierarchyItem(
            NodeIndexItem node,
            IReadOnlyDictionary<Guid, NodeIndexItem>
                nodeById,
            IReadOnlyDictionary<
                Guid,
                IReadOnlyList<NodeIndexItem>>
                childrenByParent)
    {
        var descendants =
            CountDescendants(
                node.Id,
                childrenByParent);

        return
            new FrameworkDrilldownHierarchyItemResponse(
                node.Id,
                node.LogicalNodeId,
                node.ParentNodeId,
                node.Key,
                node.CanonicalType,
                node.DisplayType,
                node.Code,
                node.Title,
                node.SortOrder,
                node.IsAssessable,
                node.IsScoreBearing,
                node.AllowNotApplicable,
                node.RollupFromChildren,
                node.InheritanceAllowed,
                node.IsSupplemental,
                ChildCount(
                    node.Id,
                    childrenByParent),
                descendants.Domains,
                descendants.Controls,
                descendants.Objectives,
                BuildBreadcrumbs(
                    node,
                    nodeById));
    }

    private static
        IReadOnlyList<
            FrameworkDrilldownBreadcrumbItemResponse>
        BuildBreadcrumbs(
            NodeIndexItem node,
            IReadOnlyDictionary<Guid, NodeIndexItem>
                nodeById)
    {
        var chain =
            new List<NodeIndexItem>();

        var visited =
            new HashSet<Guid>();

        var current =
            node;

        while (true)
        {
            if (!visited.Add(
                    current.Id))
            {
                throw InvalidHierarchy(
                    $"Framework hierarchy contains a cycle at node '{current.Code}'.");
            }

            chain.Add(
                current);

            if (!current.ParentNodeId.HasValue)
            {
                break;
            }

            if (
                !nodeById.TryGetValue(
                    current.ParentNodeId.Value,
                    out current!))
            {
                throw InvalidHierarchy(
                    $"Framework node '{current.Code}' references a missing parent.");
            }
        }

        chain.Reverse();

        return
            chain
                .Select(
                    value =>
                        new FrameworkDrilldownBreadcrumbItemResponse(
                            value.Id,
                            value.LogicalNodeId,
                            value.Code,
                            value.Title,
                            value.CanonicalType,
                            value.DisplayType))
                .ToArray();
    }

    private static DescendantCounts
        CountDescendants(
            Guid nodeId,
            IReadOnlyDictionary<
                Guid,
                IReadOnlyList<NodeIndexItem>>
                childrenByParent)
    {
        var counts =
            new MutableDescendantCounts();

        var visited =
            new HashSet<Guid>
            {
                nodeId
            };

        Walk(
            nodeId,
            childrenByParent,
            visited,
            counts);

        return
            new DescendantCounts(
                counts.Domains,
                counts.Controls,
                counts.Objectives);
    }

    private static void Walk(
        Guid nodeId,
        IReadOnlyDictionary<
            Guid,
            IReadOnlyList<NodeIndexItem>>
            childrenByParent,
        ISet<Guid> visited,
        MutableDescendantCounts counts)
    {
        if (
            !childrenByParent.TryGetValue(
                nodeId,
                out var children))
        {
            return;
        }

        foreach (var child in children)
        {
            if (!visited.Add(
                    child.Id))
            {
                throw InvalidHierarchy(
                    $"Framework hierarchy contains a cycle at node '{child.Code}'.");
            }

            if (IsDomainType(
                    child.CanonicalType))
            {
                counts.Domains++;
            }
            else if (IsControlType(
                         child.CanonicalType))
            {
                counts.Controls++;
            }
            else if (IsObjectiveType(
                         child.CanonicalType))
            {
                counts.Objectives++;
            }

            Walk(
                child.Id,
                childrenByParent,
                visited,
                counts);
        }
    }

    private static int ChildCount(
        Guid nodeId,
        IReadOnlyDictionary<
            Guid,
            IReadOnlyList<NodeIndexItem>>
            childrenByParent)
    {
        return
            childrenByParent.TryGetValue(
                nodeId,
                out var children)
                ? children.Count
                : 0;
    }

    private static IQueryable<FrameworkNode>
        ApplyCanonicalTypeFilter(
            IQueryable<FrameworkNode> query,
            string? canonicalType)
    {
        if (canonicalType is null)
        {
            return query;
        }

        if (
            string.Equals(
                canonicalType,
                "Domain",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                canonicalType,
                "Family",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                query.Where(
                    value =>
                        value.CanonicalType ==
                            "Domain" ||
                        value.CanonicalType ==
                            "Family");
        }

        if (
            string.Equals(
                canonicalType,
                "Control",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                canonicalType,
                "Requirement",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                query.Where(
                    value =>
                        value.CanonicalType ==
                            "Control" ||
                        value.CanonicalType ==
                            "Requirement");
        }

        if (
            string.Equals(
                canonicalType,
                "Objective",
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                canonicalType,
                "SubObjective",
                StringComparison.OrdinalIgnoreCase))
        {
            return
                query.Where(
                    value =>
                        value.CanonicalType ==
                            "Objective" ||
                        value.CanonicalType ==
                            "SubObjective");
        }

        return
            query.Where(
                value =>
                    value.CanonicalType ==
                        canonicalType);
    }

    private static IOrderedQueryable<FrameworkNode>
        ApplyHierarchySort(
            IQueryable<FrameworkNode> query,
            string sortBy,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        IOrderedQueryable<FrameworkNode> ordered =
            (sortBy, descending)
            switch
            {
                ("code", true) =>
                    query.OrderByDescending(
                        value =>
                            value.Code),

                ("code", false) =>
                    query.OrderBy(
                        value =>
                            value.Code),

                ("title", true) =>
                    query.OrderByDescending(
                        value =>
                            value.Title),

                ("title", false) =>
                    query.OrderBy(
                        value =>
                            value.Title),

                ("type", true) =>
                    query.OrderByDescending(
                        value =>
                            value.CanonicalType),

                ("type", false) =>
                    query.OrderBy(
                        value =>
                            value.CanonicalType),

                ("sortOrder", true) =>
                    query.OrderByDescending(
                        value =>
                            value.SortOrder),

                _ =>
                    query.OrderBy(
                        value =>
                            value.SortOrder)
            };

        return
            ordered
                .ThenBy(
                    value =>
                        value.Code)
                .ThenBy(
                    value =>
                        value.Id);
    }

    private static IOrderedQueryable<Assessment>
        ApplyUsageSort(
            IQueryable<Assessment> query,
            string sortBy,
            string direction)
    {
        var descending =
            direction ==
            "desc";

        IOrderedQueryable<Assessment> ordered =
            (sortBy, descending)
            switch
            {
                ("name", true) =>
                    query.OrderByDescending(
                        value =>
                            value.Name),

                ("name", false) =>
                    query.OrderBy(
                        value =>
                            value.Name),

                ("status", true) =>
                    query.OrderByDescending(
                        value =>
                            value.Status),

                ("status", false) =>
                    query.OrderBy(
                        value =>
                            value.Status),

                ("type", true) =>
                    query.OrderByDescending(
                        value =>
                            value.AssessmentType),

                ("type", false) =>
                    query.OrderBy(
                        value =>
                            value.AssessmentType),

                ("progress", true) =>
                    query.OrderByDescending(
                        value =>
                            value.ProgressPercent),

                ("progress", false) =>
                    query.OrderBy(
                        value =>
                            value.ProgressPercent),

                ("created", false) =>
                    query.OrderBy(
                        value =>
                            value.CreatedAtUtc),

                ("updated", true) =>
                    query.OrderByDescending(
                        value =>
                            value.UpdatedAtUtc ??
                            value.CreatedAtUtc),

                ("updated", false) =>
                    query.OrderBy(
                        value =>
                            value.UpdatedAtUtc ??
                            value.CreatedAtUtc),

                _ =>
                    query.OrderByDescending(
                        value =>
                            value.CreatedAtUtc)
            };

        return
            ordered.ThenBy(
                value =>
                    value.Id);
    }

    private static FrameworkDrilldownVersionResponse
        ToVersion(
            FrameworkDefinition framework,
            FrameworkVersion version)
    {
        return
            new FrameworkDrilldownVersionResponse(
                version.Id,
                version.FrameworkId,
                version.VersionLabel,
                version.Revision,
                version.Level,
                version.Profile,
                version.Status,
                framework.CurrentPublishedVersionId ==
                    version.Id,
                version.ConcurrencyToken,
                version.CreatedAtUtc,
                version.UpdatedAtUtc,
                version.PublishedAtUtc);
    }

    private static
        FrameworkDrilldownRelationshipSummaryResponse
        EmptyRelationships(
            Guid frameworkId)
    {
        return
            new FrameworkDrilldownRelationshipSummaryResponse(
                frameworkId,
                null,
                null,
                false,
                0,
                0,
                0,
                0,
                0,
                0,
                0);
    }

    private static int NormalizePage(
        int? value)
    {
        var page =
            value ??
            1;

        if (page < 1)
        {
            throw Validation(
                "framework.drilldown.page_invalid",
                "Page must be greater than or equal to 1.");
        }

        return page;
    }

    private static int NormalizePageSize(
        int? value)
    {
        var pageSize =
            value ??
            DefaultPageSize;

        if (
            pageSize < 1 ||
            pageSize >
                MaximumPageSize)
        {
            throw Validation(
                "framework.drilldown.page_size_invalid",
                $"Page size must be between 1 and {MaximumPageSize}.");
        }

        return pageSize;
    }

    private static string? NormalizeSearch(
        string? value)
    {
        var normalized =
            NormalizeOptional(
                value);

        if (
            normalized is not null &&
            normalized.Length >
                MaximumSearchLength)
        {
            throw Validation(
                "framework.drilldown.search_too_long",
                $"Search cannot exceed {MaximumSearchLength} characters.");
        }

        return normalized;
    }

    private static string NormalizeHierarchySort(
        string? value)
    {
        var normalized =
            NormalizeOptional(
                value) ??
            "sortOrder";

        if (
            normalized != "sortOrder" &&
            normalized != "code" &&
            normalized != "title" &&
            normalized != "type")
        {
            throw Validation(
                "framework.drilldown.sort_invalid",
                "Hierarchy sort must be sortOrder, code, title, or type.");
        }

        return normalized;
    }

    private static string NormalizeUsageSort(
        string? value)
    {
        var normalized =
            NormalizeOptional(
                value) ??
            "created";

        if (
            normalized != "name" &&
            normalized != "status" &&
            normalized != "type" &&
            normalized != "progress" &&
            normalized != "created" &&
            normalized != "updated")
        {
            throw Validation(
                "framework.drilldown.sort_invalid",
                "Usage sort must be name, status, type, progress, created, or updated.");
        }

        return normalized;
    }

    private static string NormalizeDirection(
        string? value)
    {
        var normalized =
            NormalizeOptional(
                value)?
            .ToLowerInvariant() ??
            "asc";

        if (
            normalized != "asc" &&
            normalized != "desc")
        {
            throw Validation(
                "framework.drilldown.direction_invalid",
                "Sort direction must be asc or desc.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(
        string? value)
    {
        return
            string.IsNullOrWhiteSpace(
                value)
                ? null
                : value.Trim();
    }

    private static void RequireIdentifier(
        Guid value,
        string name)
    {
        if (value == Guid.Empty)
        {
            throw Validation(
                "framework.drilldown.identifier_required",
                $"{name} is required.");
        }
    }

    private static bool IsDomainType(
        string value)
    {
        return
            value ==
                "Domain" ||
            value ==
                "Family";
    }

    private static bool IsControlType(
        string value)
    {
        return
            value ==
                "Control" ||
            value ==
                "Requirement";
    }

    private static bool IsObjectiveType(
        string value)
    {
        return
            value ==
                "Objective" ||
            value ==
                "SubObjective";
    }

    private static FrameworkDrilldownValidationException
        Validation(
            string code,
            string message)
    {
        return
            new FrameworkDrilldownValidationException(
                code,
                message);
    }

    private static FrameworkDrilldownNotFoundException
        NotFound(
            string message)
    {
        return
            new FrameworkDrilldownNotFoundException(
                message);
    }

    private static FrameworkDrilldownValidationException
        InvalidHierarchy(
            string message)
    {
        return
            Validation(
                "framework.drilldown.hierarchy_invalid",
                message);
    }

    private sealed record NodeIndexItem(
        Guid Id,
        Guid LogicalNodeId,
        Guid? ParentNodeId,
        string Key,
        string CanonicalType,
        string DisplayType,
        string Code,
        string Title,
        int SortOrder,
        bool IsAssessable,
        bool IsScoreBearing,
        bool AllowNotApplicable,
        bool RollupFromChildren,
        bool InheritanceAllowed,
        bool IsSupplemental);

    private sealed record DescendantCounts(
        int Domains,
        int Controls,
        int Objectives);

    private sealed class MutableDescendantCounts
    {
        public int Domains { get; set; }

        public int Controls { get; set; }

        public int Objectives { get; set; }
    }
}