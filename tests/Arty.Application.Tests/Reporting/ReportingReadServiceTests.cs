using Arty.Application.Reporting;
using Xunit;


namespace Arty.Application.Tests.Reporting;


public sealed class ReportingReadServiceTests
{

    [Fact]
    public async Task Generates_compliance_portfolio_report()
    {

        var service =
            new ReportingReadService();


        var organizationId =
            Guid.NewGuid();


        var result =
            await service.GetPortfolioAsync(
                organizationId,
                CancellationToken.None);


        Assert.Equal(
            organizationId,
            result.OrganizationId);

    }



    [Fact]
    public async Task Generates_evidence_health_report()
    {

        var service =
            new ReportingReadService();


        var result =
            await service.GetEvidenceHealthAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }



    [Fact]
    public async Task Generates_risk_posture_report()
    {

        var service =
            new ReportingReadService();


        var result =
            await service.GetRiskPostureAsync(
                Guid.NewGuid(),
                CancellationToken.None);


        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }

}
