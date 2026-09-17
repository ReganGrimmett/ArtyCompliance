using Arty.Application.Findings;

namespace Arty.Api.Data.Tenant.Findings;

public sealed class AssessmentFinding
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid? AssessmentId { get; set; }

    /*
     * Optional because assessment-wide findings
     * are valid. When present, this points to the
     * materialized assessment framework node,
     * never directly to an unpinned framework
     * definition.
     */
    public Guid? AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public string ReferenceCode { get; set; } =
        string.Empty;

    public string FindingTypeKey { get; set; } =
        FindingTypeKeys.Gap;

    public string Title { get; set; } =
        string.Empty;

    public string Statement { get; set; } =
        string.Empty;

    public string? Impact { get; set; }

    public string? Recommendation { get; set; }

    /*
     * Configurable classification key. Arty does
     * not force a universal severity taxonomy
     * across every framework.
     */
    public string? SeverityKey { get; set; }

    public string LifecycleState { get; set; } =
        FindingLifecycleStates.Open;

    /*
     * Historical context only. The authoritative
     * assessment determination remains on the
     * AssessmentFrameworkNode.
     */
    public string? DeterminationSnapshot
    {
        get;
        set;
    }

    public string SourceType { get; set; } =
        "Manual";

    public string? SourceReference { get; set; }

    /*
     * Compliance Operations responsibility provenance.
     * Configuration does not grant authorization. Live effective
     * target authority remains mandatory when notifications/actions
     * are later materialized.
     */
    public string? AssignedPrincipalKind { get; set; }
    public Guid? AssignedPrincipalOrganizationId { get; set; }
    public Guid? AssignedPrincipalId { get; set; }
    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid? ResolvedByUserId { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    public Guid? ClosedByUserId { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public bool IsArchived { get; set; }

    public Guid? ArchivedByUserId { get; set; }

    public DateTime? ArchivedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentFindingLink
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FindingId { get; set; }

    public string LinkType { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    /*
     * Used where the linked domain supports an
     * immutable version identity.
     */
    public Guid? TargetVersionId { get; set; }

    public string? TargetStableKey { get; set; }

    public string RelationshipType { get; set; } =
        FindingRelationshipTypes.RelatesTo;

    public string? Notes { get; set; }

    public int SortOrder { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentFindingHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid FindingId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string? FromState { get; set; }

    public string? ToState { get; set; }

    public string SnapshotJson { get; set; } =
        "{}";

    public string? DetailJson { get; set; }

    public Guid? ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}