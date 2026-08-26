using Arty.Application.WorkManagement;

namespace Arty.Api.Data.Tenant.WorkManagement;

public sealed class ResourceRoleDefinition
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public string RoleKey { get; set; } =
        string.Empty;

    public string Name { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public bool IsSystemDefined { get; set; }

    public bool IsArchived { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentResourceAssignment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ResourceRoleDefinitionId { get; set; }

    public Guid AssignedUserId { get; set; }

    public DateTime EffectiveFromUtc { get; set; }

    public DateTime? EffectiveToUtc { get; set; }

    public bool IsActive { get; set; } =
        true;

    /*
     * Primary is independent from the dynamic resource role.
     *
     * Multiple resources may hold the same role, while the
     * Primary designation identifies the person surfaced as
     * the principal resource for that role in the Assessment
     * experience.
     */
    public bool IsPrimary { get; set; }

    public string? AssignmentReason { get; set; }

    public Guid AssignedByUserId { get; set; }

    public DateTime AssignedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? EndedByUserId { get; set; }

    public DateTime? EndedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentWorkItem
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid? AssessmentId { get; set; }

    public string WorkItemKey { get; set; } =
        string.Empty;

    public string Title { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } =
        WorkItemStatuses.Backlog;

    public string Priority { get; set; } =
        WorkItemPriorities.Normal;

    public Guid? OwnerUserId { get; set; }

    public Guid? OwnerResourceRoleDefinitionId
    {
        get;
        set;
    }

    public DateTime? StartAtUtc { get; set; }

    public DateTime? DueAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid? CompletedByUserId { get; set; }

    public bool IsArchived { get; set; }

    public Guid? ArchivedByUserId { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentWorkItemAssignment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid WorkItemId { get; set; }

    public Guid AssignedUserId { get; set; }

    public string AssignmentKind { get; set; } =
        WorkAssignmentKinds.Contributor;

    public DateTime EffectiveFromUtc { get; set; }

    public DateTime? EffectiveToUtc { get; set; }

    public bool IsActive { get; set; } =
        true;

    public Guid AssignedByUserId { get; set; }

    public DateTime AssignedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? EndedByUserId { get; set; }

    public DateTime? EndedAtUtc { get; set; }

    public string? ChangeReason { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentWorkItemLink
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid WorkItemId { get; set; }

    public string LinkType { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    public Guid? TargetVersionId { get; set; }

    public string? TargetStableKey { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid CreatedByUserId { get; set; }

    public bool IsRevoked { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public Guid? RevokedByUserId { get; set; }
}

public sealed class AssessmentWorkItemHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid WorkItemId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string SnapshotJson { get; set; } =
        "{}";

    public string? DetailJson { get; set; }

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}