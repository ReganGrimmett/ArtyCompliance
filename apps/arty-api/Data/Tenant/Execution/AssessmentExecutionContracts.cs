namespace Arty.Api.Data.Tenant.Execution;

public sealed record
    UpdateAssessmentExecutionNarrativeRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedExecutionConcurrencyToken,
        string? ImplementationStatement,
        string? AssessmentNotes);

public sealed record
    UpdateAssessmentExecutionDeterminationRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedExecutionConcurrencyToken,
        string EvaluationState,
        string ResponsibilityType,
        Guid? InheritedFromOrganizationId,
        string? SharedResponsibilityNotes,
        string? DeterminationRationale);

public sealed record AssessmentExecutionNodeResult(
    Guid AssessmentFrameworkNodeId,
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
    decimal ScoreContribution,
    string? ImplementationStatement,
    string? AssessmentNotes,
    string? DeterminationRationale,
    Guid? ExecutionConcurrencyToken,
    int FindingCount,
    int WorkItemCount,
    int EvidenceRequirementCount,
    int CollectedEvidenceCount);

public sealed record AssessmentExecutionWorkspaceResult(
    Guid AssessmentId,
    string AssessmentName,
    Guid? FrameworkId,
    Guid? FrameworkVersionId,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    string? Outcome,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    decimal? CurrentScore,
    decimal? MaximumScore,
    bool ScoringComplete,
    bool IsFinalized,
    int VersionNumber,
    Guid AssessmentConcurrencyToken,
    IReadOnlyList<
        AssessmentExecutionNodeResult> Nodes);

public sealed record
    AssessmentExecutionMutationResult(
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        string? Determination,
        string WorkflowState,
        string EvaluationState,
        string ResponsibilityType,
        Guid? InheritedFromOrganizationId,
        string? SharedResponsibilityNotes,
        string? ImplementationStatement,
        string? AssessmentNotes,
        string? DeterminationRationale,
        decimal ScoreContribution,
        decimal AssessmentProgressPercent,
        decimal? AssessmentReadinessPercent,
        decimal? CurrentScore,
        decimal? MaximumScore,
        bool ScoringComplete,
        int AssessmentVersionNumber,
        Guid AssessmentConcurrencyToken,
        Guid ExecutionConcurrencyToken);