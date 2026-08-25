using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public interface IFindingReportingReadService
{

    Task<FindingRiskPortfolioReadModel> GetRiskPortfolioAsync(
        Guid organizationId,
        CancellationToken cancellationToken);


    Task<RemediationAgingReadModel> GetRemediationAgingAsync(
        Guid organizationId,
        CancellationToken cancellationToken);

}
