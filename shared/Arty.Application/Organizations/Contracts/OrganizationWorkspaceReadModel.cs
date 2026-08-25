namespace Arty.Application.Organizations.Contracts;

public sealed record OrganizationWorkspaceReadModel
{
    public required Guid OrganizationId { get; init; }

    public required string OrganizationName { get; init; }

    public int ActiveAssessments { get; init; }

    public decimal ReadinessPercent { get; init; }

    public int OpenFindings { get; init; }

    public int EvidenceItems { get; init; }

    public required DateTime GeneratedAtUtc { get; init; }
}
