namespace Arty.Api.Data.Tenant.Readiness;

public sealed class AssessmentReadinessSnapshot
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public long Sequence { get; set; }

    public string PolicyProfile { get; set; } =
        string.Empty;

    public string StatusKey { get; set; } =
        string.Empty;

    public decimal CompletionPercent { get; set; }

    public decimal DeterminationHealthPercent
    {
        get;
        set;
    }

    public decimal FindingHealthPercent { get; set; }

    public decimal PoamHealthPercent { get; set; }

    public decimal OverallPercent { get; set; }

    public int TotalAssessmentNodes { get; set; }

    public int DeterminedAssessmentNodes { get; set; }

    public int MetAssessmentNodes { get; set; }

    public int NotMetAssessmentNodes { get; set; }

    public int NaAssessmentNodes { get; set; }

    public int OpenFindings { get; set; }

    public int UnderReviewFindings { get; set; }

    public int ResolvedFindings { get; set; }

    public int ClosedFindings { get; set; }

    public int ActivePoamItems { get; set; }

    public int OverduePoamItems { get; set; }

    /*
     * Captures the normalized calculation input and
     * policy metadata used for this exact snapshot.
     */
    public string CalculationSnapshotJson { get; set; } =
        "{}";

    public Guid CalculatedByUserId { get; set; }

    public DateTime CalculatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentReadinessHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid ReadinessSnapshotId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string SnapshotJson { get; set; } =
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