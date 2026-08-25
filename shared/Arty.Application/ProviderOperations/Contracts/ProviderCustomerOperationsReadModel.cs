namespace Arty.Application.ProviderOperations.Contracts;


public sealed record ProviderCustomerOperationsReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int CustomerCount { get; init; }


    public int AssessmentsInProgress { get; init; }


    public int AssessmentsCompleted { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
