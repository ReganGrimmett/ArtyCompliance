namespace Arty.Application.Dashboard.Contracts;

public sealed record DashboardReadModel
{
    public required Guid OrganizationId { get; init; }

    public int ActiveAssessments { get; init; }

    public decimal ReadinessPercent { get; init; }

    public decimal EvidenceHealthPercent { get; init; }

    public int OpenFindings { get; init; }

    public required DateTime GeneratedAtUtc { get; init; }
}
