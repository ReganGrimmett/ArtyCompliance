namespace Arty.Application.Evidence.Contracts;


public sealed record EvidenceWorkspaceReadModel
{

    public required Guid OrganizationId { get; init; }


    public int TotalEvidenceItems { get; init; }


    public int ApprovedEvidenceItems { get; init; }


    public int PendingReviewItems { get; init; }


    public int MissingEvidenceItems { get; init; }


    public decimal EvidenceHealthPercent { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
