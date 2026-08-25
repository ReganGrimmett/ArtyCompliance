namespace Arty.Application.ProviderOperations.Contracts;


public sealed record CustomerEngagementStatusReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string EngagementStatus { get; init; }


    public int ActiveAssessments { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
