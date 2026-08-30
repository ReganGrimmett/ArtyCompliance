namespace Arty.Api.Data.Tenant.Execution;

/*
 * Canonical active Objective state introduced by
 * Step 234D.1S.
 *
 * Legacy AssessmentExecutionNodeState fields remain persisted
 * during migration for historical/backward compatibility, but
 * the redesigned Objective workspace will transition to this
 * purpose-built state instead of treating WorkflowStatus,
 * EvaluationState, AssessmentMethods, AssignedAssessor or
 * Objective DueDate as active Objective state.
 *
 * Final Determination intentionally does not live here.
 * AssessmentFrameworkNode.Determination remains authoritative.
 */
public sealed class AssessmentObjectiveOperationalState
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public string? TrendingDetermination
    {
        get;
        set;
    }

    public string? ImplementationStatement
    {
        get;
        set;
    }
    public int? ImplementationStatementSchemaVersion { get; set; }

    public string? ImplementationStatementJson { get; set; }

    /*
     * Governed rich-text payloads are reserved here as
     * structured content. Step 234D.1S rich-text integration
     * must validate and sanitize these server-side before
     * exposing writes.
     */
    public string? SummaryNotesJson
    {
        get;
        set;
    }

    public int? SummaryNotesSchemaVersion
    {
        get;
        set;
    }

    public string? C3PaoAssessmentNotesJson
    {
        get;
        set;
    }

    public int? C3PaoAssessmentNotesSchemaVersion
    {
        get;
        set;
    }

    public Guid? UpdatedByUserId
    {
        get;
        set;
    }

    public DateTime? UpdatedAtUtc
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public ICollection<
        AssessmentObjectivePreparationStatus>
        PreparationStatuses { get; set; } =
        new List<
            AssessmentObjectivePreparationStatus>();

    public ICollection<
        AssessmentObjectiveC3PaoEvidenceStatus>
        C3PaoEvidenceStatuses { get; set; } =
        new List<
            AssessmentObjectiveC3PaoEvidenceStatus>();

    public ICollection<
        AssessmentObjectiveOperationalRevision>
        Revisions { get; set; } =
        new List<
            AssessmentObjectiveOperationalRevision>();
}

public sealed class
    AssessmentObjectivePreparationStatus
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ObjectiveOperationalStateId
    {
        get;
        set;
    }

    public string Status { get; set; } =
        string.Empty;

    public Guid CreatedByUserId
    {
        get;
        set;
    }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public AssessmentObjectiveOperationalState
        ObjectiveOperationalState { get; set; } =
        null!;
}

public sealed class
    AssessmentObjectiveC3PaoEvidenceStatus
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ObjectiveOperationalStateId
    {
        get;
        set;
    }

    public string Status { get; set; } =
        string.Empty;

    public Guid CreatedByUserId
    {
        get;
        set;
    }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public AssessmentObjectiveOperationalState
        ObjectiveOperationalState { get; set; } =
        null!;
}

public sealed class
    AssessmentObjectiveOperationalRevision
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ObjectiveOperationalStateId
    {
        get;
        set;
    }

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public string EventType { get; set; } =
        string.Empty;

    public string? BeforeJson { get; set; }

    public string? AfterJson { get; set; }

    public Guid ChangedByUserId
    {
        get;
        set;
    }

    public Guid TargetOrganizationId
    {
        get;
        set;
    }

    public Guid? ActorOrganizationId
    {
        get;
        set;
    }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId
    {
        get;
        set;
    }

    public DateTime OccurredAtUtc { get; set; } =
        DateTime.UtcNow;

    public AssessmentObjectiveOperationalState
        ObjectiveOperationalState { get; set; } =
        null!;
}