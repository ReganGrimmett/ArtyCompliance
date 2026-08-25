using Arty.Application.Reporting;
using Arty.Application.Reporting.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportExportController :
    ControllerBase
{

    private readonly IHistoricalReportingService _service;



    public ReportExportController(
        IHistoricalReportingService service)
    {
        _service = service;
    }



    [HttpPost("export")]
    public async Task<ActionResult<ReportExportResult>> Export(
        ReportExportRequest request,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.ExportAsync(
                request,
                cancellationToken));

    }



    [HttpPost("{organizationId:guid}/snapshot")]
    public async Task<ActionResult<ReportingSnapshotReadModel>> Snapshot(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.CreateSnapshotAsync(
                organizationId,
                "CompliancePortfolio",
                cancellationToken));

    }

}
