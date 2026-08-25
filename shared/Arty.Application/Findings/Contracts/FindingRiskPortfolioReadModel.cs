namespace Arty.Application.Findings.Contracts;


public sealed record FindingRiskPortfolioReadModel
{

    public required Guid OrganizationId { get; init; }


    public int TotalFindings { get; init; }


    public int CriticalCount { get; init; }


    public int HighCount { get; init; }


    public int MediumCount { get; init; }


    public int LowCount { get; init; }


    public int OpenCount { get; init; }


    public int ClosedCount { get; init; }


    public decimal ClosureRatePercent { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
