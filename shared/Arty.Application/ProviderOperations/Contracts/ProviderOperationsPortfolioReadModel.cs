namespace Arty.Application.ProviderOperations.Contracts;


public sealed record ProviderOperationsPortfolioReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int ManagedOrganizations { get; init; }


    public int ActiveAssessments { get; init; }


    public int CompletedAssessments { get; init; }


    public int OpenFindings { get; init; }


    public decimal AverageDeliveryProgress { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
