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

/*
 * STEP240OBR35BB1_CANONICAL_TASK_WORKSPACE_READ_MODEL
 *
 * Tasks and My Tasks are projections over AssessmentWorkItem.
 * No Compliance Operations Task persistence model is introduced.
 */
public sealed record WorkItemWorkspaceQuery(
    string? Search,
    string? Statuses,
    string? Priorities,
    bool AssignedToMeOnly,
    Guid? AssessmentId,
    bool IncludeArchived,
    int Page,
    int PageSize,
    string? Sort,
    string? Direction);

public sealed record WorkItemWorkspaceSummary(
    int MatchingCount,
    int MyMatchingCount,
    int OverdueCount,
    int DueSoonCount);

public sealed record WorkItemWorkspaceLinkResult(
    Guid LinkId,
    string LinkType,
    Guid TargetId,
    Guid? TargetVersionId,
    string? TargetStableKey);

public sealed record WorkItemWorkspaceItemResult(
    Guid WorkItemId,
    Guid? AssessmentId,
    string WorkItemKey,
    string Title,
    string? Description,
    string Status,
    string Priority,
    Guid? OwnerUserId,
    Guid? OwnerResourceRoleDefinitionId,
    string? OwnerResourceRoleName,
    DateTime? StartAtUtc,
    DateTime? DueAtUtc,
    bool IsArchived,
    bool IsAssignedToCurrentUser,
    int ActiveAssigneeCount,
    string SourceWorkspace,
    Guid? ChangeReviewId,
    string? ChangeReviewReference,
    IReadOnlyList<WorkItemWorkspaceLinkResult> Links,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    Guid ConcurrencyToken);

public sealed record WorkItemWorkspaceListResult(
    IReadOnlyList<WorkItemWorkspaceItemResult> Items,
    WorkItemWorkspaceSummary Summary,
    IReadOnlyList<string> AvailableStatuses,
    IReadOnlyList<string> AvailablePriorities,
    int Page,
    int PageSize,
    int TotalCount,
    string Sort,
    string Direction);

public sealed record WorkItemWorkspaceAssignmentResult(
    Guid AssignmentId,
    Guid AssignedUserId,
    string AssignmentKind,
    DateTime EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    bool IsActive,
    bool IsCurrentUser,
    DateTime AssignedAtUtc,
    DateTime? EndedAtUtc,
    string? ChangeReason,
    Guid ConcurrencyToken);

public sealed record WorkItemWorkspaceHistoryResult(
    Guid HistoryId,
    string Action,
    Guid ActorUserId,
    bool IsCurrentActor,
    Guid? ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    DateTime CreatedAtUtc);

public sealed record WorkItemWorkspaceDetailResult(
    WorkItemWorkspaceItemResult Item,
    IReadOnlyList<WorkItemWorkspaceAssignmentResult> Assignments,
    IReadOnlyList<WorkItemWorkspaceHistoryResult> History);
/*
 * STEP240OBR35BB2BA_TASK_MUTATION_OPTIONS
 *
 * Governed selector options for canonical Task mutations.
 * User options resolve from Arty control-plane identities and
 * Organization memberships. They are never sourced from
 * Compliance Operations discovered-user inventory.
 */
public sealed record WorkManagementTaskWorkspaceOption(
    Guid Id,
    string Kind,
    string Label,
    string? SecondaryLabel,
    Guid? OrganizationId);

public sealed record WorkManagementTaskWorkspaceOptionsResult(
    string Kind,
    string Intent,
    IReadOnlyList<WorkManagementTaskWorkspaceOption> Items);