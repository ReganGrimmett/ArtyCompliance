namespace Arty.Application.Reporting.Contracts;


public sealed record ReportExportResult
{

    public required Guid ExportId { get; init; }


    public required string ReportType { get; init; }


    public required string Format { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }


    public required string Status { get; init; }

}
