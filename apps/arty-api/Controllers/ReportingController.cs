using Arty.Application.Reporting;
using Arty.Application.Reporting.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/reports")]
public sealed class ReportingController :
    ControllerBase
{

    private readonly IReportingReadService _service;



    public ReportingController(
        IReportingReadService service)
    {
        _service = service;
    }



    private bool TryGetActorOrganization(
        out Guid actorOrganizationId)
    {

        var value =
            User.FindFirst(
                "organization_id")
            ?.Value;


        return Guid.TryParse(
            value,
            out actorOrganizationId);

    }



    [HttpGet("portfolio")]
    public async Task<ActionResult<CompliancePortfolioReadModel>> GetPortfolio(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        if(!TryGetActorOrganization(
            out _))
        {
            return Unauthorized();
        }


        var result =
            await _service.GetPortfolioAsync(
                organizationId,
                cancellationToken);


        return Ok(result);

    }



    [HttpGet("evidence-health")]
    public async Task<ActionResult<EvidenceHealthReadModel>> GetEvidenceHealth(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        if(!TryGetActorOrganization(
            out _))
        {
            return Unauthorized();
        }


        var result =
            await _service.GetEvidenceHealthAsync(
                organizationId,
                cancellationToken);


        return Ok(result);

    }



    [HttpGet("risk-posture")]
    public async Task<ActionResult<RiskPostureReadModel>> GetRiskPosture(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        if(!TryGetActorOrganization(
            out _))
        {
            return Unauthorized();
        }


        var result =
            await _service.GetRiskPostureAsync(
                organizationId,
                cancellationToken);


        return Ok(result);

    }

}
