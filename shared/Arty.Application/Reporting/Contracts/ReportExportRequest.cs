namespace Arty.Application.Reporting.Contracts;


public sealed record ReportExportRequest
{

    public required Guid OrganizationId { get; init; }


    public required string ReportType { get; init; }


    public required string Format { get; init; }


    public required Guid RequestedByOrganizationId { get; init; }

}
