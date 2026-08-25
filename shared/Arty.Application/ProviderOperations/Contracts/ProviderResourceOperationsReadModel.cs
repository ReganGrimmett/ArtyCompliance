namespace Arty.Application.ProviderOperations.Contracts;


public sealed record ProviderResourceOperationsReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int TotalResources { get; init; }


    public int AssignedAssessments { get; init; }


    public int AvailableCapacity { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
