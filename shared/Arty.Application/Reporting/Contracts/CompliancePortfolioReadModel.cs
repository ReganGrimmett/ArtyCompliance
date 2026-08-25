namespace Arty.Application.Reporting.Contracts;


public sealed record CompliancePortfolioReadModel
{

    public required Guid OrganizationId { get; init; }


    public int ActiveAssessments { get; init; }


    public decimal AverageReadinessPercent { get; init; }


    public int FrameworkCoverageCount { get; init; }


    public decimal EvidenceHealthPercent { get; init; }


    public int OpenFindings { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
