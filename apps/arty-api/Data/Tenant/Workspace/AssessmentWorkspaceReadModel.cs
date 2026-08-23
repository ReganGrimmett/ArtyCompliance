namespace Arty.Api.Data.Tenant.Workspace;

public sealed class AssessmentWorkspaceReadModel
{
    public Guid AssessmentId { get; set; }

    public string LifecycleStatus { get; set; } =
        string.Empty;

    public string QaStatus { get; set; } =
        string.Empty;

    public decimal Progress { get; set; }

    public decimal Score { get; set; }

    public int EvidenceCount { get; set; }

    public int MissingEvidenceCount { get; set; }

    public int OpenFindings { get; set; }

    public int OpenTasks { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
