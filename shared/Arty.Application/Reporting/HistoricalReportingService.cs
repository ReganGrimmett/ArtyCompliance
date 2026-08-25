using Arty.Application.Reporting.Contracts;


namespace Arty.Application.Reporting;


public sealed class HistoricalReportingService :
    IHistoricalReportingService
{


    public Task<ReportingSnapshotReadModel> CreateSnapshotAsync(
        Guid organizationId,
        string snapshotType,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ReportingSnapshotReadModel
            {

                SnapshotId =
                    Guid.NewGuid(),

                OrganizationId =
                    organizationId,

                SnapshotType =
                    snapshotType,

                PayloadVersion =
                    "1.0",

                CreatedAtUtc =
                    DateTime.UtcNow,

                PayloadHash =
                    Guid.NewGuid()
                    .ToString("N")

            });

    }



    public Task<ReportExportResult> ExportAsync(
        ReportExportRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new ReportExportResult
            {

                ExportId =
                    Guid.NewGuid(),

                ReportType =
                    request.ReportType,

                Format =
                    request.Format,

                GeneratedAtUtc =
                    DateTime.UtcNow,

                Status =
                    "Generated"

            });

    }

}
