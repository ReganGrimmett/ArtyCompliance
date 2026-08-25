using Arty.Application.Reporting;
using Arty.Application.Reporting.Contracts;
using Xunit;


namespace Arty.Application.Tests.Reporting;


public sealed class HistoricalReportingServiceTests
{

    [Fact]
    public async Task Creates_immutable_reporting_snapshot()
    {

        var service =
            new HistoricalReportingService();


        var result =
            await service.CreateSnapshotAsync(
                Guid.NewGuid(),
                "CompliancePortfolio",
                CancellationToken.None);



        Assert.NotEqual(
            Guid.Empty,
            result.SnapshotId);


        Assert.NotEmpty(
            result.PayloadHash);

    }



    [Fact]
    public async Task Creates_report_export_result()
    {

        var service =
            new HistoricalReportingService();


        var result =
            await service.ExportAsync(
                new ReportExportRequest
                {

                    OrganizationId =
                        Guid.NewGuid(),

                    ReportType =
                        "CompliancePortfolio",

                    Format =
                        "PDF",

                    RequestedByOrganizationId =
                        Guid.NewGuid()

                },
                CancellationToken.None);



        Assert.Equal(
            "Generated",
            result.Status);

    }

}
