using Arty.Application.ProviderOperations.Contracts;


namespace Arty.Application.ProviderOperations;


public sealed class ProviderAgreementOperationsReadService :
    IProviderAgreementOperationsReadService
{


    public Task<ProviderAgreementOperationsReadModel> GetAgreementsAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderAgreementOperationsReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                ActiveAgreements =
                    0,

                ExpiringAgreements =
                    0,

                CoveredOrganizations =
                    0,

                CoveredAssessments =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<IReadOnlyList<CustomerEngagementStatusReadModel>> GetCustomerEngagementsAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        IReadOnlyList<CustomerEngagementStatusReadModel> result =
        Array.Empty<CustomerEngagementStatusReadModel>();


        return Task.FromResult(result);

    }

}
