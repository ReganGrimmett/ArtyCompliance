namespace Arty.Contracts.Frameworks;

public sealed record FrameworkDrilldownVersionResponse(
    Guid Id,
    Guid FrameworkId,
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    string Status,
    bool IsCurrentPublished,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DateTime? PublishedAtUtc);

public sealed record FrameworkDrilldownScoringSummaryResponse(
    string Name,
    string Method,
    string? PresetKey,
    decimal InitialScore,
    bool AllowNegativeScores,
    decimal? MinimumScore,
    decimal? MaximumScore,
    int RuleCount,
    int ScoreBearingNodeCount);

public sealed record FrameworkDrilldownRelationshipSummaryResponse(
    Guid FrameworkId,
    Guid? FrameworkVersionId,
    Guid? LogicalNodeId,
    bool IsNodeScoped,
    int AssessmentCount,
    int AssessmentNodeCount,
    int ArtifactDefinitionMappingCount,
    int OrganizationArtifactMappingCount,
    int EvidenceBindingCount,
    int SourceDocumentLinkCount,
    int VersionSemanticBridgeCount);

public sealed record FrameworkDrilldownOverviewResponse(
    Guid FrameworkId,
    string Code,
    string Name,
    string? Description,
    string Layer,
    Guid OriginOrganizationId,
    Guid? CurrentPublishedVersionId,
    bool IsArchived,
    FrameworkDrilldownVersionResponse? Version,
    int NodeCount,
    int DomainCount,
    int ControlCount,
    int ObjectiveCount,
    int OtherNodeCount,
    FrameworkDrilldownScoringSummaryResponse? Scoring,
    FrameworkDrilldownRelationshipSummaryResponse Relationships);

public sealed record FrameworkDrilldownBreadcrumbItemResponse(
    Guid Id,
    Guid LogicalNodeId,
    string Code,
    string Title,
    string CanonicalType,
    string DisplayType);

public sealed record FrameworkDrilldownHierarchyItemResponse(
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
    bool IsSupplemental,
    int ChildCount,
    int DescendantDomainCount,
    int DescendantControlCount,
    int DescendantObjectiveCount,
    IReadOnlyList<FrameworkDrilldownBreadcrumbItemResponse>
        Breadcrumbs);

public sealed record FrameworkDrilldownHierarchyResponse(
    Guid FrameworkId,
    Guid FrameworkVersionId,
    Guid? ParentNodeId,
    bool SearchAll,
    string? Search,
    string? CanonicalType,
    string SortBy,
    string SortDirection,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<FrameworkDrilldownHierarchyItemResponse>
        Items);

public sealed record FrameworkDrilldownScoringRuleResponse(
    Guid Id,
    decimal MetDelta,
    decimal NotMetDelta,
    decimal NeedsEvidenceDelta,
    decimal NotApplicableDelta,
    bool IsRequiredForCompletion);

public sealed record FrameworkDrilldownNodeDetailResponse(
    Guid FrameworkId,
    string FrameworkCode,
    string FrameworkName,
    Guid FrameworkVersionId,
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    Guid Id,
    Guid LogicalNodeId,
    Guid? ParentNodeId,
    string Key,
    string CanonicalType,
    string DisplayType,
    string Code,
    string Title,
    string? Description,
    string? Guidance,
    string? Discussion,
    string? FurtherDiscussion,
    string? SourceDocument,
    string? SourceVersion,
    string? SourcePublication,
    string? SourceUrl,
    string? SourceSha256,
    string? SourceReference,
    int? SourcePageStart,
    int? SourcePageEnd,
    int? ObjectiveSourcePage,
    int? DiscussionSourcePage,
    int? FurtherDiscussionSourcePageStart,
    int? FurtherDiscussionSourcePageEnd,
    int SortOrder,
    bool IsAssessable,
    bool IsScoreBearing,
    bool AllowNotApplicable,
    bool RollupFromChildren,
    bool InheritanceAllowed,
    bool IsSupplemental,
    int ChildCount,
    int DescendantDomainCount,
    int DescendantControlCount,
    int DescendantObjectiveCount,
    IReadOnlyList<FrameworkDrilldownBreadcrumbItemResponse>
        Breadcrumbs,
    FrameworkDrilldownScoringRuleResponse? ScoringRule);

public sealed record FrameworkDrilldownAssessmentUsageResponse(
    Guid AssessmentId,
    string Name,
    string AssessmentType,
    string Status,
    bool IsFinalized,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record FrameworkDrilldownUsageResponse(
    Guid FrameworkId,
    Guid FrameworkVersionId,
    Guid? LogicalNodeId,
    string? Search,
    string? Status,
    string? AssessmentType,
    string SortBy,
    string SortDirection,
    int TotalCount,
    int Page,
    int PageSize,
    IReadOnlyList<FrameworkDrilldownAssessmentUsageResponse>
        Items);