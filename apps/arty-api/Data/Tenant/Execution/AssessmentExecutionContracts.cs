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

public sealed record
    UpdateAssessmentObjectiveWorkspaceRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedExecutionConcurrencyToken,
        IReadOnlyList<string>? AssessmentMethods,
        string? TrendingDetermination,
        Guid? AssignedAssessorUserId,
        DateTime? DueDateUtc,
        string? ImplementationStatement,
        string? OrganizationFacingNotes);

public sealed record
    UpdateAssessmentObjectiveAssessorNotesRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedExecutionConcurrencyToken,
        string? AssessorNotes);

public sealed record
    UpdateAssessmentObjectiveProviderInternalNotesRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedProviderNoteConcurrencyToken,
        string? Notes);

public sealed record
    UpdateAssessmentExecutionSpecialScoringStateRequest(
        Guid ExpectedAssessmentConcurrencyToken,
        Guid? ExpectedExecutionConcurrencyToken,
        string? SpecialScoringState);

public sealed record
    AssessmentExecutionSpecialScoringStateMutationResult(
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        string? SpecialScoringState,
        decimal ScoreContribution,
        decimal? CurrentScore,
        decimal? MaximumScore,
        bool ScoringComplete,
        int AssessmentVersionNumber,
        Guid AssessmentConcurrencyToken,
        Guid ExecutionConcurrencyToken);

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
    int CollectedEvidenceCount)
{
    public IReadOnlyList<string>
        AssessmentMethods { get; init; } =
            Array.Empty<string>();

    public IReadOnlyList<string>
        PreparationStatuses { get; init; } =
            Array.Empty<string>();
    public string? TrendingDetermination
    {
        get;
        init;
    }

    public Guid? AssignedAssessorUserId
    {
        get;
        init;
    }

    public DateTime? DueDateUtc
    {
        get;
        init;
    }

    public Guid? UpdatedByUserId
    {
        get;
        init;
    }

    public DateTime? UpdatedAtUtc
    {
        get;
        init;
    }

    public string? SpecialScoringState { get; init; }

    // Direct, distinct, nonarchived AssessmentNode links on this exact pinned node.
    // Null means the actor cannot read task lifecycle data; zero is a known empty count.
    public int? OpenWorkItemCount { get; init; }
}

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
        AssessmentExecutionNodeResult> Nodes)
{
    public bool CanViewOpenWorkItems { get; init; }

    // Advertise the canonical permission rather than duplicating its string in the portal.
    public string OpenWorkItemViewPermission { get; init; } =
        Arty.Application.Security.ArtyPermissions.Work.View;
}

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

public sealed record
    AssessmentObjectiveWorkspaceResult(
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        Guid FrameworkNodeId,
        Guid LogicalNodeId,
        Guid? ParentAssessmentNodeId,
        string ObjectiveId,
        string ObjectiveTitle,
        string? ObjectiveStatement,
        string? ControlId,
        string? ControlTitle,
        string? ControlStatement,
        string? AssessmentProcedureGuidance,
        Guid? FrameworkVersionId,
        string FrameworkSource,
        string FrameworkLevel,
        string FrameworkVersion,
        IReadOnlyList<string> AssessmentMethods,
        string WorkflowStatus,
        string EvaluationState,
        string? TrendingDetermination,
        string? FinalDetermination,
        Guid? AssignedAssessorUserId,
        DateTime? DueDateUtc,
        string? ImplementationStatement,
        string? OrganizationFacingNotes,
        Guid? UpdatedByUserId,
        DateTime? UpdatedAtUtc,
        int FindingCount,
        int WorkItemCount,
        int EvidenceRequirementCount,
        int CollectedEvidenceCount,
        int AssessmentVersionNumber,
        Guid AssessmentConcurrencyToken,
        Guid? ExecutionConcurrencyToken);

public sealed record
    AssessmentObjectiveAssessorNotesResult(
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        string? AssessorNotes,
        Guid? UpdatedByUserId,
        DateTime? UpdatedAtUtc,
        int AssessmentVersionNumber,
        Guid AssessmentConcurrencyToken,
        Guid? ExecutionConcurrencyToken);

public sealed record
    AssessmentObjectiveProviderInternalNotesResult(
        Guid TargetOrganizationId,
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        Guid ProviderOrganizationId,
        string? Notes,
        Guid? UpdatedByUserId,
        DateTime? UpdatedAtUtc,
        int AssessmentVersionNumber,
        Guid AssessmentConcurrencyToken,
        Guid? ProviderNoteConcurrencyToken);

public sealed record
    AssessmentObjectivePrivateNoteRevisionResult(
        Guid RevisionId,
        string? Notes,
        Guid ActorUserId,
        DateTime CreatedAtUtc);
