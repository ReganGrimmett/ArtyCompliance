namespace Arty.Application.Findings.Contracts;


public sealed record FindingWorkspaceReadModel
{

    public required Guid OrganizationId { get; init; }

    public int TotalFindings { get; init; }

    public int OpenFindings { get; init; }

    public int CriticalFindings { get; init; }

    public int HighRiskFindings { get; init; }

    public int OverdueRemediations { get; init; }

    public int AcceptedRiskItems { get; init; }

    public required DateTime GeneratedAtUtc { get; init; }

}
