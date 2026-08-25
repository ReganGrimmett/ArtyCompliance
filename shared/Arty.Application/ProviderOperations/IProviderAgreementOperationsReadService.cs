using Arty.Application.ProviderOperations.Contracts;


namespace Arty.Application.ProviderOperations;


public interface IProviderAgreementOperationsReadService
{

    Task<ProviderAgreementOperationsReadModel> GetAgreementsAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);



    Task<IReadOnlyList<CustomerEngagementStatusReadModel>> GetCustomerEngagementsAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);

}
