namespace Arty.Api.Data.Tenant.WorkManagement;

public sealed record CreateResourceRoleRequest(
    string RoleKey,
    string Name,
    string? Description);

public sealed record UpdateResourceRoleRequest(
    Guid ExpectedConcurrencyToken,
    string Name,
    string? Description);

public sealed record ArchiveResourceRoleRequest(
    Guid ExpectedConcurrencyToken);

public sealed record AssignAssessmentResourceRequest(
    Guid ResourceRoleDefinitionId,
    Guid AssignedUserId,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    string? AssignmentReason,
    bool AllowScheduleConflictOverride = false,
    string? ScheduleConflictOverrideReason = null,
    bool IsPrimary = false);
public sealed record SetAssessmentResourcePrimaryRequest(
    Guid ExpectedConcurrencyToken,
    bool IsPrimary);

public sealed record EndAssessmentResourceAssignmentRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason = null);

public sealed record CreateWorkItemRequest(
    Guid? AssessmentId,
    string? WorkItemKey,
    string Title,
    string? Description,
    string Priority,
    Guid? OwnerUserId,
    Guid? OwnerResourceRoleDefinitionId,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc);

public sealed record UpdateWorkItemRequest(
    Guid ExpectedConcurrencyToken,
    string Title,
    string? Description,
    string Priority,
    Guid? OwnerUserId,
    Guid? OwnerResourceRoleDefinitionId,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc);

public sealed record TransitionWorkItemRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record ArchiveWorkItemRequest(
    Guid ExpectedConcurrencyToken);

public sealed record AssignWorkItemRequest(
    Guid ExpectedWorkItemConcurrencyToken,
    Guid AssignedUserId,
    string AssignmentKind,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    string? ChangeReason);

public sealed record EndWorkItemAssignmentRequest(
    Guid ExpectedWorkItemConcurrencyToken,
    Guid ExpectedAssignmentConcurrencyToken,
    string? Reason = null);

public sealed record CreateWorkItemLinkRequest(
    Guid ExpectedWorkItemConcurrencyToken,
    string LinkType,
    Guid TargetId,
    Guid? TargetVersionId,
    string? TargetStableKey);

public sealed record RevokeWorkItemLinkRequest(
    Guid ExpectedWorkItemConcurrencyToken);

public sealed record WorkItemResult(
    Guid WorkItemId,
    Guid? AssessmentId,
    string WorkItemKey,
    string Title,
    string Status,
    string Priority,
    Guid? OwnerUserId,
    Guid? OwnerResourceRoleDefinitionId,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc,
    bool IsArchived,
    Guid ConcurrencyToken);
