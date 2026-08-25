using Arty.Application.Reporting;
using Arty.Application.Reporting.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/providers/{providerOrganizationId:guid}/reports")]
public sealed class ProviderReportingController :
    ControllerBase
{

    private readonly IProviderReportingReadService _service;



    public ProviderReportingController(
        IProviderReportingReadService service)
    {
        _service = service;
    }



    private bool IsProviderContext()
    {

        return User.HasClaim(
            "workspace_type",
            "provider");

    }



    [HttpGet("portfolio")]
    public async Task<ActionResult<ProviderPortfolioReadModel>> GetPortfolio(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetPortfolioAsync(
                providerOrganizationId,
                cancellationToken));

    }



    [HttpGet("delivery")]
    public async Task<ActionResult<ProviderDeliveryMetricsReadModel>> GetDelivery(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetDeliveryMetricsAsync(
                providerOrganizationId,
                cancellationToken));

    }

}
