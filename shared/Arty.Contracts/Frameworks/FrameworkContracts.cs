namespace Arty.Contracts.Frameworks;

public sealed record CreateFrameworkRequest(
    string Code,
    string Name,
    string? Description);

public sealed record ImportFrameworkRequest(
    string Code,
    string Name,
    string? Description,
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    string? TerminologyJson,
    IReadOnlyList<FrameworkNodeInput>? Nodes,
    FrameworkScoringProfileInput? ScoringProfile);

public sealed record UpdateFrameworkRequest(
    Guid ExpectedConcurrencyToken,
    string Name,
    string? Description);

public sealed record ArchiveFrameworkRequest(
    Guid ExpectedConcurrencyToken);

public sealed record UnarchiveFrameworkRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreateFrameworkVersionRequest(
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    Guid? SourceVersionId);

public sealed record ArchiveFrameworkVersionRequest(
    Guid ExpectedConcurrencyToken);

public sealed record FrameworkNodeInput(
    string Key,
    string? ParentKey,
    string CanonicalType,
    string DisplayType,
    string Code,
    string Title,
    string? Description,
    string? Guidance,
    int SortOrder,
    bool IsAssessable,
    bool IsScoreBearing,
    bool InheritanceAllowed,
    bool IsSupplemental,
    Guid? LogicalNodeId = null,
    bool AllowNotApplicable = false,
    bool RollupFromChildren = true);

public sealed record FrameworkScoringRuleInput(
    string NodeKey,
    decimal MetDelta,
    decimal NotMetDelta,
    decimal NeedsEvidenceDelta,
    decimal NotApplicableDelta,
    bool IsRequiredForCompletion);

public sealed record FrameworkScoringProfileInput(
    string Name,
    string Method,
    string? PresetKey,
    decimal InitialScore,
    bool AllowNegativeScores,
    decimal? MinimumScore,
    decimal? MaximumScore,
    IReadOnlyList<FrameworkScoringRuleInput> Rules);

public sealed record ReplaceFrameworkVersionRequest(
    Guid ExpectedConcurrencyToken,
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    string? TerminologyJson,
    IReadOnlyList<FrameworkNodeInput> Nodes,
    FrameworkScoringProfileInput ScoringProfile);

public sealed record PublishFrameworkVersionRequest(
    Guid ExpectedConcurrencyToken);

public sealed record FrameworkNodeDeterminationInput(
    string NodeKey,
    string EvaluationState);

public sealed record FrameworkScorePreviewRequest(
    IReadOnlyList<FrameworkNodeDeterminationInput>
        Determinations);

public sealed record UpdateAssessmentFrameworkNodeRequest(
    Guid ExpectedAssessmentConcurrencyToken,
    string EvaluationState,
    string ResponsibilityType,
    Guid? InheritedFromOrganizationId,
    string? SharedResponsibilityNotes);

public sealed record FrameworkSummaryResponse(
    Guid Id,
    string Code,
    string Name,
    string Layer,
    Guid OriginOrganizationId,
    Guid? CurrentPublishedVersionId,
    bool IsArchived,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record FrameworkVersionSummaryResponse(
    Guid Id,
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    string Status,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc);

public sealed record FrameworkNodeResponse(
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
    int SortOrder,
    bool IsAssessable,
    bool IsScoreBearing,
    bool AllowNotApplicable,
    bool RollupFromChildren,
    bool InheritanceAllowed,
    bool IsSupplemental);

public sealed record FrameworkScoringRuleResponse(
    Guid Id,
    Guid FrameworkNodeId,
    decimal MetDelta,
    decimal NotMetDelta,
    decimal NeedsEvidenceDelta,
    decimal NotApplicableDelta,
    bool IsRequiredForCompletion);

public sealed record FrameworkScoringProfileResponse(
    Guid Id,
    string Name,
    string Method,
    string? PresetKey,
    decimal InitialScore,
    bool AllowNegativeScores,
    decimal? MinimumScore,
    decimal? MaximumScore,
    IReadOnlyList<FrameworkScoringRuleResponse>
        Rules);

public sealed record FrameworkVersionDetailResponse(
    Guid Id,
    Guid FrameworkId,
    string VersionLabel,
    string Revision,
    string? Level,
    string? Profile,
    string Status,
    string? TerminologyJson,
    Guid ConcurrencyToken,
    Guid CreatedByUserId,
    Guid? UpdatedByUserId,
    Guid? PublishedByUserId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DateTime? PublishedAtUtc,
    IReadOnlyList<FrameworkNodeResponse> Nodes,
    FrameworkScoringProfileResponse? ScoringProfile);

public sealed record FrameworkDetailResponse(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    string Layer,
    Guid OriginOrganizationId,
    Guid? CurrentPublishedVersionId,
    bool IsArchived,
    Guid ConcurrencyToken,
    Guid CreatedByUserId,
    Guid? UpdatedByUserId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<FrameworkVersionSummaryResponse>
        Versions);

public sealed record FrameworkValidationResponse(
    bool IsValid,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);

public sealed record FrameworkScorePreviewResponse(
    decimal Score,
    decimal MaximumScore,
    bool IsComplete,
    int RequiredCount,
    int ResolvedRequiredCount);

public sealed record AssessmentFrameworkNodeResponse(
    Guid Id,
    Guid? ParentAssessmentNodeId,
    Guid FrameworkNodeId,
    Guid LogicalNodeId,
    string NodeKey,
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
    string? Determination,
    string WorkflowState,
    string EvaluationState,
    string ResponsibilityType,
    Guid? InheritedFromOrganizationId,
    string? SharedResponsibilityNotes,
    decimal ScoreContribution);

public sealed record AssessmentFrameworkResponse(
    Guid AssessmentId,
    Guid FrameworkVersionId,
    decimal? CurrentScore,
    decimal? MaximumScore,
    bool ScoringComplete,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    Guid AssessmentConcurrencyToken,
    IReadOnlyList<AssessmentFrameworkNodeResponse>
        Nodes);

public sealed record FrameworkAuditEventResponse(
    Guid Id,
    Guid FrameworkId,
    Guid? FrameworkVersionId,
    string EventType,
    Guid UserId,
    Guid TargetOrganizationId,
    Guid? ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    string? DetailsJson,
    DateTime OccurredAtUtc);