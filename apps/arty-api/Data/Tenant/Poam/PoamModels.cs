using Arty.Application.Poam;

namespace Arty.Api.Data.Tenant.Poam;

public sealed class AssessmentPoamPlan
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string PlanKey { get; set; } =
        string.Empty;

    public string PurposeKey { get; set; } =
        PoamPurposeKeys.Remediation;

    public string Title { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        PoamPlanStates.Draft;

    public string? ComplianceLevelKey { get; set; }

    public string? AssessmentTrackKey { get; set; }

    public string? PolicyProfile { get; set; }

    /*
     * Snapshot of the policy used when eligibility
     * was evaluated. Historical plans never depend
     * on whatever policy happens to be current later.
     */
    public string? PolicySnapshotJson { get; set; }

    public DateTime? ConditionalStatusDateUtc
    {
        get;
        set;
    }

    public DateTime? CloseoutDueAtUtc { get; set; }

    public DateTime? ClosedAtUtc { get; set; }

    public Guid? ClosedByUserId { get; set; }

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

public sealed class AssessmentPoamItem
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid PlanId { get; set; }

    public Guid? FindingId { get; set; }

    public Guid? AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public string? RequirementStableKey { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string Deficiency { get; set; } =
        string.Empty;

    public string RemediationPlan { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        PoamItemStates.Open;

    public string EligibilityState { get; set; } =
        PoamEligibilityStates.NotEvaluated;

    public string? EligibilityReasonCode { get; set; }

    public string? EligibilitySnapshotJson { get; set; }

    public Guid? ResponsibleUserId { get; set; }

    public string? ResponsibleParty { get; set; }

    public DateTime? TargetCompletionDateUtc
    {
        get;
        set;
    }

    public DateTime? ActualCompletionDateUtc
    {
        get;
        set;
    }

    public int SortOrder { get; set; }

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

public sealed class AssessmentPoamMilestone
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid PoamItemId { get; set; }

    public int Sequence { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } =
        PoamMilestoneStates.Planned;

    public DateTime? DueAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid? CompletedByUserId { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentPoamHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid PlanId { get; set; }

    public string EntityType { get; set; } =
        string.Empty;

    public Guid EntityId { get; set; }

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
public sealed class AssessmentPoamEvidenceLink
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid PlanId { get; set; }

    public Guid? PoamItemId { get; set; }

    public Guid? MilestoneId { get; set; }

    public string LinkType { get; set; } =
        string.Empty;

    /*
     * TargetId identifies the durable logical object.
     * TargetVersionId pins the exact immutable version
     * when the target is versioned evidence.
     */
    public Guid TargetId { get; set; }

    public Guid? TargetVersionId { get; set; }

    public string? TargetStableKey { get; set; }

    public string? Notes { get; set; }

    public bool IsRevoked { get; set; }

    public Guid? RevokedByUserId { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? RevocationReason { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentPoamCloseoutAssessment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid PlanId { get; set; }

    public int AttemptNumber { get; set; }

    public string AssessmentTrackKey { get; set; } =
        string.Empty;

    public string AuthorityKind { get; set; } =
        string.Empty;

    public string Outcome { get; set; } =
        string.Empty;

    public DateTime PerformedAtUtc { get; set; }

    public DateTime RecordedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid RecordedByUserId { get; set; }

    public Guid? AuthorityOrganizationId { get; set; }

    public string? Notes { get; set; }

    /*
     * Immutable snapshot of the plan, authority rule,
     * current requirement determinations, and closeout
     * decision at the time this attempt was recorded.
     */
    public string SnapshotJson { get; set; } =
        "{}";
}

public sealed class AssessmentPoamCloseoutItemResult
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid CloseoutAssessmentId { get; set; }

    public Guid PoamItemId { get; set; }

    public Guid AssessmentFrameworkNodeId { get; set; }

    public string? RequirementStableKeySnapshot
    {
        get;
        set;
    }

    public string DeterminationSnapshot { get; set; } =
        string.Empty;

    public bool IsRemediated { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}