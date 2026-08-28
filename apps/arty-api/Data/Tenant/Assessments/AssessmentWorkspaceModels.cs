namespace Arty.Api.Data.Tenant.Assessments;

public sealed record AssessmentWorkspaceResult(
    Guid AssessmentId,
    AssessmentWorkspaceAssessmentSummary Assessment,
    AssessmentWorkspaceWorkflowSummary Workflow,
    AssessmentWorkspaceRequirementSummary Requirements,
    AssessmentWorkspaceExecutionSummary Execution,
    AssessmentWorkspaceEvidenceSummary Evidence,
    AssessmentWorkspaceDocumentSummary Documents,
    AssessmentWorkspaceFindingSummary Findings,
    AssessmentWorkspaceTaskSummary Tasks,
    AssessmentWorkspaceAssuranceSummary Assurance,
    IReadOnlyList<AssessmentWorkspacePrimaryResourceSummary> PrimaryResources,
    DateTime GeneratedAtUtc)
{
    public AssessmentWorkspaceActionSummary Actions { get; init; } =
        new(
            false,
            false,
            false);
}

public sealed record AssessmentWorkspaceAssessmentSummary(
    string Name,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    string WorkflowState,
    bool IsFinalized,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    decimal? CurrentScore,
    decimal? MaximumScore,
    bool ScoringComplete,
    DateTime? AssessmentDate,
    string? Outcome,
    string? Determination,
    int VersionNumber,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record AssessmentWorkspaceWorkflowSummary(
    string CurrentState,
    int SequenceNumber,
    DateTime? ChangedAtUtc,
    IReadOnlyList<string> AvailableTransitions);

public sealed record AssessmentWorkspaceRequirementSummary(
    int TotalDomains,
    int CompletedDomains,
    int TotalRequirements,
    int CompletedRequirements,
    int TotalObjectives,
    int CompletedObjectives,
    int TotalAssessableNodes,
    int DeterminedAssessableNodes);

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

public sealed record AssessmentWorkspacePrimaryResourceSummary(
    Guid AssignmentId,
    Guid ResourceRoleDefinitionId,
    string RoleKey,
    string RoleName,
    Guid AssignedUserId,
    DateTime EffectiveFromUtc,
    DateTime AssignedAtUtc);

public sealed record AssessmentWorkspaceActionSummary(
    bool CanStartAssessment,
    bool CanSendToQa,
    bool CanCloseAssessment);
