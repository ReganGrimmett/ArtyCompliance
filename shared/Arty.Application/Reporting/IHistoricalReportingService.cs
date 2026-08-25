using Arty.Application.Reporting.Contracts;


namespace Arty.Application.Reporting;


public interface IHistoricalReportingService
{

    Task<ReportingSnapshotReadModel> CreateSnapshotAsync(
        Guid organizationId,
        string snapshotType,
        CancellationToken cancellationToken);


    Task<ReportExportResult> ExportAsync(
        ReportExportRequest request,
        CancellationToken cancellationToken);

}
