using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public sealed class FindingReportingReadService :
    IFindingReportingReadService
{


    public Task<FindingRiskPortfolioReadModel> GetRiskPortfolioAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new FindingRiskPortfolioReadModel
            {

                OrganizationId =
                    organizationId,


                TotalFindings =
                    0,


                CriticalCount =
                    0,


                HighCount =
                    0,


                MediumCount =
                    0,


                LowCount =
                    0,


                OpenCount =
                    0,


                ClosedCount =
                    0,


                ClosureRatePercent =
                    0,


                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<RemediationAgingReadModel> GetRemediationAgingAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new RemediationAgingReadModel
            {

                OrganizationId =
                    organizationId,


                DueWithinThirtyDays =
                    0,


                OverdueThirtyDays =
                    0,


                OverdueSixtyDays =
                    0,


                OverdueNinetyDays =
                    0,


                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
