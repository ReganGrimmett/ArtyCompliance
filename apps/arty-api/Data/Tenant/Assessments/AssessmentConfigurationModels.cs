namespace Arty.Api.Data.Tenant.Assessments;

public sealed record UpdateAssessmentConfigurationRequest(
    Guid ExpectedConcurrencyToken,
    DateTime? AssessmentDate,
    DateTime? TenantReviewDueDate,
    DateTime? ReadinessReviewDueDate,
    DateTime? ArtifactDueDate,
    Guid? C3PaoOrganizationId);

public sealed record AssessmentAssessorSelection(
    Guid UserId,
    bool IsLead);

public sealed record ReplaceAssessmentAssessorsRequest(
    Guid ExpectedConcurrencyToken,
    IReadOnlyList<AssessmentAssessorSelection> Assessors);

public sealed record AssessmentDirectoryUserResult(
    Guid UserId,
    string DisplayName,
    string? Email,
    string Source,
    bool IsActive);

public sealed record AssessmentC3PaoOptionResult(
    Guid OrganizationId,
    string Name);

public sealed record AssessmentAssessorResult(
    Guid AssignmentId,
    Guid UserId,
    string DisplayName,
    string? Email,
    bool IsLead,
    DateTime AssignedAtUtc,
    Guid ConcurrencyToken);

public sealed record AssessmentResourceAssignmentResult(
    Guid AssignmentId,
    Guid ResourceRoleDefinitionId,
    string RoleKey,
    string RoleName,
    Guid UserId,
    string DisplayName,
    string? Email,
    bool IsPrimary,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    string? AssignmentReason,
    DateTime AssignedAtUtc,
    Guid ConcurrencyToken);

public sealed record AssessmentConfigurationResult(
    Guid AssessmentId,
    Guid OrganizationId,
    string OrganizationName,
    string AssessmentName,
    string? Description,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    DateTime? AssessmentDate,
    DateTime? TenantReviewDueDate,
    DateTime? ReadinessReviewDueDate,
    DateTime? ArtifactDueDate,
    Guid? C3PaoOrganizationId,
    string? C3PaoOrganizationName,
    IReadOnlyList<AssessmentAssessorResult> Assessors,
    IReadOnlyList<AssessmentResourceAssignmentResult> Resources,
    int VersionNumber,
    Guid ConcurrencyToken);

internal sealed record AssessmentConfigurationTenantAssessor(
    Guid AssignmentId,
    Guid UserId,
    bool IsLead,
    DateTime AssignedAtUtc,
    Guid ConcurrencyToken);

internal sealed record AssessmentConfigurationTenantResource(
    Guid AssignmentId,
    Guid ResourceRoleDefinitionId,
    string RoleKey,
    string RoleName,
    Guid UserId,
    bool IsPrimary,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    string? AssignmentReason,
    DateTime AssignedAtUtc,
    Guid ConcurrencyToken);

internal sealed record AssessmentConfigurationTenantSnapshot(
    Guid AssessmentId,
    string AssessmentName,
    string? Description,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    DateTime? AssessmentDate,
    DateTime? TenantReviewDueDate,
    DateTime? ReadinessReviewDueDate,
    DateTime? ArtifactDueDate,
    Guid? C3PaoOrganizationId,
    IReadOnlyList<AssessmentConfigurationTenantAssessor> Assessors,
    IReadOnlyList<AssessmentConfigurationTenantResource> Resources,
    int VersionNumber,
    Guid ConcurrencyToken);