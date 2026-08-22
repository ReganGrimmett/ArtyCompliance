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
     * V2 provenance. Nullable preserves exact V1 rows.
     */
    public Guid? FrameworkVersionIdSnapshot
    {
        get;
        set;
    }

    public int? AssessmentVersionNumberSnapshot
    {
        get;
        set;
    }

    public Guid? AssessmentConcurrencyTokenSnapshot
    {
        get;
        set;
    }

    public bool? AssessmentFinalizedAtCalculation
    {
        get;
        set;
    }

    public decimal? EvidenceHealthPercent { get; set; }

    public decimal? DocumentHealthPercent { get; set; }

    public decimal? SspHealthPercent { get; set; }

    public int? RequiredArtifactRequirements { get; set; }

    public int? SatisfiedArtifactRequirements { get; set; }

    public int? StaleArtifactRequirements { get; set; }

    public int? ExpiredArtifactRequirements { get; set; }

    public int? ManagedDocumentCount { get; set; }

    public int? FinalizedManagedDocumentCount { get; set; }

    public int? SystemSecurityPlanCount { get; set; }

    public int? FinalizedSystemSecurityPlanCount
    {
        get;
        set;
    }

    /*
     * SHA-256 of normalized canonical readiness inputs.
     * It contains no credentials, object bytes, Provider
     * recipe logic, selectors, or reusable mapping content.
     */
    public string? InputFingerprint { get; set; }

    public string? IssuesJson { get; set; }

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