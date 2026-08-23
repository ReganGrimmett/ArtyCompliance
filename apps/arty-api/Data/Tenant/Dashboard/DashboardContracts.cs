namespace Arty.Api.Data.Tenant.Dashboard;

public sealed record OrganizationDashboardDto(
    int ActiveAssessments,
    int CompletedAssessments,
    decimal AverageProgressPercent,
    decimal AverageReadinessPercent,
    int TotalEvidence,
    int TotalArtifacts,
    int OpenFindings,
    int OpenPoamItems);

public sealed record AssessmentDashboardDto(
    Guid AssessmentId,
    string Name,
    string WorkflowState,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    decimal? CurrentScore,
    decimal? MaximumScore,
    bool IsFinalized,
    int ArtifactCount,
    int EvidenceCount,
    int OpenFindings,
    int OpenPoamItems);

public sealed record ProviderDashboardDto(
    int ActiveAssessments,
    int CompletedAssessments,
    decimal AverageProgressPercent);
