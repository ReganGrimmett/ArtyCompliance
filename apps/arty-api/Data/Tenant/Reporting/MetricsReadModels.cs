namespace Arty.Api.Data.Tenant.Reporting;

public sealed class ProviderMetricsReadModel
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int ActiveAssessments { get; set; }

    public int ClosedAssessments { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}


public sealed class OrganizationMetricsReadModel
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public decimal ComplianceScore { get; set; }

    public int OpenFindings { get; set; }

    public DateTime UpdatedAtUtc { get; set; } =
        DateTime.UtcNow;
}
