using Arty.Application.ProviderOperations.Contracts;


namespace Arty.Application.ProviderOperations;


public interface IProviderOperationsReadService
{

    Task<ProviderOperationsPortfolioReadModel> GetPortfolioAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);



    Task<ProviderResourceOperationsReadModel> GetResourcesAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);



    Task<ProviderCustomerOperationsReadModel> GetCustomersAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);

}
