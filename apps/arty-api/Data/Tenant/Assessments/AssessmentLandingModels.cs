namespace Arty.Api.Data.Tenant.Assessments;

public sealed record AssessmentLandingQuery(
    string? Search,
    IReadOnlyList<string> Statuses,
    IReadOnlyList<Guid> FrameworkIds,
    IReadOnlyList<Guid> ServiceAgreementIds,
    IReadOnlyList<Guid> TechnologyIds,
    DateOnly? AssessmentDateFrom,
    DateOnly? AssessmentDateTo,
    bool ActiveOnly,
    string Sort,
    string Direction,
    int Page,
    int PageSize);

public sealed record AssessmentLandingSummary(
    int Total,
    int Active,
    int Scheduled,
    int InProgress,
    int Completed);

public sealed record AssessmentLandingReadinessCounts(
    int Completed,
    int Total);

public sealed record AssessmentLandingAssignedResource(
    Guid AssignmentId,
    Guid ResourceRoleDefinitionId,
    string RoleKey,
    string RoleName,
    Guid AssignedUserId,
    string? DisplayName,
    DateTime EffectiveFromUtc,
    DateTime AssignedAtUtc);

public sealed record AssessmentLandingItem(
    Guid Id,
    string Name,
    string? Description,
    Guid? FrameworkId,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    DateTime? AssessmentDate,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    decimal? CurrentScore,
    decimal? MaximumScore,
    bool ScoringComplete,
    bool IsFinalized,
    AssessmentLandingReadinessCounts DomainReadiness,
    AssessmentLandingReadinessCounts ControlReadiness,
    AssessmentLandingReadinessCounts ObjectiveReadiness,
    IReadOnlyList<AssessmentLandingAssignedResource>
        PrimaryAssignedResources,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record AssessmentLandingResult(
    IReadOnlyList<AssessmentLandingItem> Items,
    int TotalCount,
    int Page,
    int PageSize,
    AssessmentLandingSummary Summary);

public sealed record AssessmentLandingFilterOption(
    Guid Id,
    string Name);

public sealed record AssessmentLandingFilterOptions(
    IReadOnlyList<string> Statuses,
    IReadOnlyList<AssessmentLandingFilterOption> Frameworks,
    IReadOnlyList<AssessmentLandingFilterOption> ServiceAgreements,
    IReadOnlyList<AssessmentLandingFilterOption> Technologies);