namespace Arty.Api.Data.Tenant.Execution;

public sealed class AssessmentExecutionNodeState
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public string? ImplementationStatement
    {
        get;
        set;
    }

    /*
     * Legacy narrative notes retained for compatibility with
     * the existing execution API. New Objective UI uses
     * explicitly scoped note fields.
     */
    public string? AssessmentNotes { get; set; }

    public string? DeterminationRationale
    {
        get;
        set;
    }

    public string? AssessmentMethodsJson
    {
        get;
        set;
    }

    /*
     * Operational assessment trend is separate from the
     * authoritative final determination.
     */
    public string? TrendingDetermination
    {
        get;
        set;
    }

    public Guid? AssignedAssessorUserId
    {
        get;
        set;
    }

    public DateTime? DueDateUtc
    {
        get;
        set;
    }

    public string? AssessorNotes
    {
        get;
        set;
    }

    public string? OrganizationFacingNotes
    {
        get;
        set;
    }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>
    /// Governed assessment-specific qualifier used by framework policies
    /// whose scoring cannot be derived from the ordinary determination alone.
    /// </summary>
    [System.ComponentModel.DataAnnotations.MaxLength(100)]
    public string? SpecialScoringState { get; set; }
}

public sealed class AssessmentExecutionNodeHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public Guid? ExecutionNodeStateId
    {
        get;
        set;
    }

    public string Action { get; set; } =
        string.Empty;

    public string? BeforeJson { get; set; }

    public string AfterJson { get; set; } =
        "{}";

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId
    {
        get;
        set;
    }

    public Guid TargetOrganizationId
    {
        get;
        set;
    }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Assessor note content receives a dedicated revision stream.
 * Shared Objective history records only redacted change metadata.
 */
public sealed class
    AssessmentExecutionAssessorNoteHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid AssessmentFrameworkNodeId
    {
        get;
        set;
    }

    public string? Notes { get; set; }

    public Guid ActorUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

/*
 * Provider Internal Notes are stored in the Provider actor's
 * tenant database. Target identifiers are stable external
 * references and intentionally have no cross-database FK.
 */
public sealed class
    AssessmentExecutionProviderInternalNote
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId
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

    public Guid ProviderOrganizationId
    {
        get;
        set;
    }

    public string? Notes { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();

    public Guid? UpdatedByUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class
    AssessmentExecutionProviderInternalNoteHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid TargetOrganizationId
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

    public Guid ProviderOrganizationId
    {
        get;
        set;
    }

    public string? Notes { get; set; }

    public Guid ActorUserId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}