namespace Arty.Api.Data.Tenant.Reporting;

public sealed class AssessmentPortfolioReadModel
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public Guid OrganizationId { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal Score { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class EvidenceHealthReadModel
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public int TotalArtifacts { get; set; }

    public int MissingArtifacts { get; set; }

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
