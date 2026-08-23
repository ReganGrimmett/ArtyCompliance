namespace Arty.Api.Data.Tenant.Assessments;

public sealed record AssessmentWorkspaceResult(
    Guid AssessmentId,
    AssessmentWorkspaceAssessmentSummary Assessment,
    AssessmentWorkspaceWorkflowSummary Workflow,
    AssessmentWorkspaceExecutionSummary Execution,
    AssessmentWorkspaceEvidenceSummary Evidence,
    AssessmentWorkspaceDocumentSummary Documents,
    AssessmentWorkspaceFindingSummary Findings,
    AssessmentWorkspaceTaskSummary Tasks,
    AssessmentWorkspaceAssuranceSummary Assurance);

public sealed record AssessmentWorkspaceAssessmentSummary(
    string Name,
    string Framework,
    string Level,
    string Revision,
    string Status,
    string WorkflowState,
    bool IsFinalized,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    decimal? CurrentScore,
    decimal? MaximumScore);

public sealed record AssessmentWorkspaceWorkflowSummary(
    string CurrentState,
    int SequenceNumber,
    DateTime? ChangedAtUtc,
    IReadOnlyList<string> AvailableTransitions);

public sealed record AssessmentWorkspaceExecutionSummary(
    int TotalNodes,
    int DeterminedNodes,
    int NeedsEvidenceNodes,
    int NotMetNodes);

public sealed record AssessmentWorkspaceEvidenceSummary(
    int RequiredArtifacts,
    int CollectedArtifacts);

public sealed record AssessmentWorkspaceDocumentSummary(
    int TotalDocuments,
    int CurrentVersions);

public sealed record AssessmentWorkspaceFindingSummary(
    int OpenFindings,
    int ClosedFindings);

public sealed record AssessmentWorkspaceTaskSummary(
    int OpenTasks,
    int CompletedTasks);

public sealed record AssessmentWorkspaceAssuranceSummary(
    int ActiveReviews,
    int OpenObservations);
