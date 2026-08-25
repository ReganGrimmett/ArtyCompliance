using Arty.Application.Reporting.Contracts;


namespace Arty.Application.Reporting;


public interface IReportingReadService
{

    Task<CompliancePortfolioReadModel> GetPortfolioAsync(
        Guid organizationId,
        CancellationToken cancellationToken);


    Task<EvidenceHealthReadModel> GetEvidenceHealthAsync(
        Guid organizationId,
        CancellationToken cancellationToken);


    Task<RiskPostureReadModel> GetRiskPostureAsync(
        Guid organizationId,
        CancellationToken cancellationToken);

}
