using Arty.Application.ProviderOperations.Contracts;


namespace Arty.Application.ProviderOperations;


public sealed class ProviderOperationsReadService :
    IProviderOperationsReadService
{


    public Task<ProviderOperationsPortfolioReadModel> GetPortfolioAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderOperationsPortfolioReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                ManagedOrganizations =
                    0,

                ActiveAssessments =
                    0,

                CompletedAssessments =
                    0,

                OpenFindings =
                    0,

                AverageDeliveryProgress =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<ProviderResourceOperationsReadModel> GetResourcesAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderResourceOperationsReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                TotalResources =
                    0,

                AssignedAssessments =
                    0,

                AvailableCapacity =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<ProviderCustomerOperationsReadModel> GetCustomersAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderCustomerOperationsReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                CustomerCount =
                    0,

                AssessmentsInProgress =
                    0,

                AssessmentsCompleted =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
