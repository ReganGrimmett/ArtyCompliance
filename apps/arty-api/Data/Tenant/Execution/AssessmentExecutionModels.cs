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

    public string? AssessmentNotes { get; set; }

    public string? DeterminationRationale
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

    public Guid? ExecutionNodeStateId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string? BeforeJson { get; set; }

    public string AfterJson { get; set; } =
        "{}";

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