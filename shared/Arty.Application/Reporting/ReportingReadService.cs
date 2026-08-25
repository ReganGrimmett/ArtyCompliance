using Arty.Application.Reporting.Contracts;


namespace Arty.Application.Reporting;


public sealed class ReportingReadService :
    IReportingReadService
{

    public Task<CompliancePortfolioReadModel> GetPortfolioAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new CompliancePortfolioReadModel
            {

                OrganizationId =
                    organizationId,

                ActiveAssessments =
                    0,

                AverageReadinessPercent =
                    0,

                FrameworkCoverageCount =
                    0,

                EvidenceHealthPercent =
                    0,

                OpenFindings =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<EvidenceHealthReadModel> GetEvidenceHealthAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new EvidenceHealthReadModel
            {

                OrganizationId =
                    organizationId,

                TotalEvidenceItems =
                    0,

                ApprovedEvidenceItems =
                    0,

                MissingEvidenceItems =
                    0,

                ExpiringEvidenceItems =
                    0,

                HealthPercent =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }



    public Task<RiskPostureReadModel> GetRiskPostureAsync(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new RiskPostureReadModel
            {

                OrganizationId =
                    organizationId,

                CriticalFindings =
                    0,

                HighFindings =
                    0,

                AcceptedRisks =
                    0,

                OverdueRemediations =
                    0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
