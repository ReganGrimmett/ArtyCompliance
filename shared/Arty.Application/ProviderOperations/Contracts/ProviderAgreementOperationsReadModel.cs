namespace Arty.Application.ProviderOperations.Contracts;


public sealed record ProviderAgreementOperationsReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int ActiveAgreements { get; init; }


    public int ExpiringAgreements { get; init; }


    public int CoveredOrganizations { get; init; }


    public int CoveredAssessments { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
