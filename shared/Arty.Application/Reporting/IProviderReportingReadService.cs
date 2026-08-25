using Arty.Application.Reporting.Contracts;


namespace Arty.Application.Reporting;


public interface IProviderReportingReadService
{

    Task<ProviderPortfolioReadModel> GetPortfolioAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);



    Task<ProviderDeliveryMetricsReadModel> GetDeliveryMetricsAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken);

}
