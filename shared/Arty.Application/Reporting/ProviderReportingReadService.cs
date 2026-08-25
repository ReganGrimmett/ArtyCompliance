using Arty.Application.Reporting.Contracts;


namespace Arty.Application.Reporting;


public sealed class ProviderReportingReadService :
    IProviderReportingReadService
{


    public Task<ProviderPortfolioReadModel> GetPortfolioAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderPortfolioReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                ManagedOrganizations =
                    0,

                ActiveAssessments =
                    0,

                CompletedAssessments =
                    0,

                AverageAssessmentProgress =
                    0,

                OpenFindings =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<ProviderDeliveryMetricsReadModel> GetDeliveryMetricsAsync(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ProviderDeliveryMetricsReadModel
            {

                ProviderOrganizationId =
                    providerOrganizationId,

                AssessmentsStarted =
                    0,

                AssessmentsCompleted =
                    0,

                AssessmentsInProgress =
                    0,

                AverageDaysToCompletion =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
