namespace Arty.Application.Reporting.Contracts;


public sealed record EvidenceHealthReadModel
{

    public required Guid OrganizationId { get; init; }


    public int TotalEvidenceItems { get; init; }


    public int ApprovedEvidenceItems { get; init; }


    public int MissingEvidenceItems { get; init; }


    public int ExpiringEvidenceItems { get; init; }


    public decimal HealthPercent { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
