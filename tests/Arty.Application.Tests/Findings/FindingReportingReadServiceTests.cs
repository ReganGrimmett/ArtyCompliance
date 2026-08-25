using Arty.Application.Findings;
using Xunit;


namespace Arty.Application.Tests.Findings;


public sealed class FindingReportingReadServiceTests
{

    [Fact]
    public async Task Returns_risk_portfolio_for_organization()
    {

        var service =
            new FindingReportingReadService();


        var organizationId =
            Guid.NewGuid();


        var result =
            await service.GetRiskPortfolioAsync(
                organizationId,
                CancellationToken.None);



        Assert.Equal(
            organizationId,
            result.OrganizationId);

    }



    [Fact]
    public async Task Returns_remediation_aging_for_organization()
    {

        var service =
            new FindingReportingReadService();


        var result =
            await service.GetRemediationAgingAsync(
                Guid.NewGuid(),
                CancellationToken.None);



        Assert.NotEqual(
            default,
            result.GeneratedAtUtc);

    }

}
