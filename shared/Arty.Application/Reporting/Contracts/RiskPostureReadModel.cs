namespace Arty.Application.Reporting.Contracts;


public sealed record RiskPostureReadModel
{

    public required Guid OrganizationId { get; init; }


    public int CriticalFindings { get; init; }


    public int HighFindings { get; init; }


    public int AcceptedRisks { get; init; }


    public int OverdueRemediations { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
