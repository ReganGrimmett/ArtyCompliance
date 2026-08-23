namespace Arty.Api.Data.Tenant.Closure;

public sealed class AssessmentClosureSnapshot
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string Outcome { get; set; } = string.Empty;

    public decimal FinalScore { get; set; }

    public string RequirementStateSnapshot { get; set; } = string.Empty;

    public string EvidenceReferenceSnapshot { get; set; } = string.Empty;

    public string ConfigurationSnapshot { get; set; } = string.Empty;

    public string AssessorNotes { get; set; } = string.Empty;

    public string ProviderNotes { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public string SnapshotHash { get; set; } = string.Empty;
}
