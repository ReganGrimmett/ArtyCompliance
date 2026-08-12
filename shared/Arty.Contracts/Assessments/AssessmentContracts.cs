namespace Arty.Contracts.Assessments;

public sealed record AssessmentTeamMemberRequest(
    Guid UserId,
    string Role);

public sealed record AssessmentCustomFieldRequest(
    string Key,
    string Label,
    string ValueType,
    string? Value,
    int SortOrder);

public sealed record PreviousAssessmentImportOptions(
    string ReconciliationMode,
    bool CopyTeam = false,
    bool CopyCustomFields = false,
    bool CopyQaOverride = false,
    bool CarryForwardOpenPoam = false,
    string? Notes = null);

public sealed record CreateAssessmentRequest(
    string Name,
    string? Description,
    Guid FrameworkId,
    Guid FrameworkVersionId,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string? Status,
    DateTime? AssessmentDate,
    bool? RequireArtifactQaApproval,
    string CreationMode,
    Guid? SourceTemplateId,
    Guid? SourceTemplateVersionId,
    Guid? SourceAssessmentId,
    PreviousAssessmentImportOptions? PreviousAssessment,
    IReadOnlyList<AssessmentTeamMemberRequest>? TeamMembers,
    IReadOnlyList<AssessmentCustomFieldRequest>? CustomFields);

public sealed record UpdateAssessmentRequest(
    Guid ExpectedConcurrencyToken,
    string Name,
    string? Description,
    string AssessmentType,
    string Status,
    string? Outcome,
    string? Determination,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    DateTime? AssessmentDate,
    bool? RequireArtifactQaApproval,
    IReadOnlyList<AssessmentTeamMemberRequest>? TeamMembers,
    IReadOnlyList<AssessmentCustomFieldRequest>? CustomFields);

public sealed record FinalizeAssessmentRequest(
    Guid ExpectedConcurrencyToken,
    string? Outcome,
    string? Determination,
    string? Reason);

public sealed record ReopenAssessmentRequest(
    Guid ExpectedConcurrencyToken,
    string Reason);

public sealed record AssessmentImportPreviewRequest(
    Guid SourceAssessmentId,
    Guid TargetFrameworkId,
    Guid TargetFrameworkVersionId,
    string ReconciliationMode,
    bool CopyTeam,
    bool CopyCustomFields,
    bool CopyQaOverride,
    bool CarryForwardOpenPoam);

public sealed record AssessmentImportPreviewResponse(
    Guid SourceAssessmentId,
    string SourceAssessmentName,
    Guid? SourceFrameworkId,
    Guid? SourceFrameworkVersionId,
    Guid TargetFrameworkId,
    Guid TargetFrameworkVersionId,
    string Compatibility,
    string ReconciliationMode,
    bool SourceFinalized,
    int TeamMemberCount,
    int CustomFieldCount,
    bool CopyTeam,
    bool CopyCustomFields,
    bool CopyQaOverride,
    bool CarryForwardOpenPoam,
    IReadOnlyList<string> Warnings);

public sealed record AssessmentSummaryResponse(
    Guid Id,
    string Name,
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
    bool IsFinalized,
    int VersionNumber,
    Guid ConcurrencyToken,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record AssessmentTeamMemberResponse(
    Guid Id,
    Guid UserId,
    string Role,
    bool IsActive);

public sealed record AssessmentCustomFieldResponse(
    Guid Id,
    string Key,
    string Label,
    string ValueType,
    string? Value,
    int SortOrder);

public sealed record AssessmentLineageResponse(
    Guid Id,
    Guid SourceAssessmentId,
    Guid? SourceFrameworkId,
    Guid? SourceFrameworkVersionId,
    string CreationMode,
    string ReconciliationMode,
    bool CopiedTeam,
    bool CopiedCustomFields,
    bool CopiedQaOverride,
    bool CarryForwardOpenPoam,
    string? Notes,
    Guid CreatedByUserId,
    DateTime CreatedAtUtc);

public sealed record AssessmentDetailResponse(
    Guid Id,
    string Name,
    string? Description,
    Guid? FrameworkId,
    Guid? FrameworkVersionId,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    string? Outcome,
    string? Determination,
    decimal ProgressPercent,
    decimal? ReadinessPercent,
    bool? RequireArtifactQaApproval,
    string CreationMode,
    Guid? SourceTemplateId,
    Guid? SourceTemplateVersionId,
    Guid? SourceAssessmentId,
    DateTime? AssessmentDate,
    bool IsFinalized,
    DateTime? FinalizedAtUtc,
    Guid? FinalizedByUserId,
    DateTime? ReopenedAtUtc,
    Guid? ReopenedByUserId,
    int VersionNumber,
    Guid ConcurrencyToken,
    Guid? CreatedByUserId,
    Guid? UpdatedByUserId,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<AssessmentTeamMemberResponse> TeamMembers,
    IReadOnlyList<AssessmentCustomFieldResponse> CustomFields,
    IReadOnlyList<AssessmentLineageResponse> Lineage);

public sealed record AssessmentRevisionResponse(
    Guid Id,
    int VersionNumber,
    string EventType,
    string SnapshotJson,
    string? Reason,
    Guid ChangedByUserId,
    Guid TargetOrganizationId,
    Guid? ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    DateTime OccurredAtUtc);