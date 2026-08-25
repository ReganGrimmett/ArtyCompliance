using Arty.Application.ProviderOperations;
using Arty.Application.ProviderOperations.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/providers/{providerOrganizationId:guid}/operations")]
public sealed class ProviderOperationsController :
    ControllerBase
{

    private readonly IProviderOperationsReadService _service;



    public ProviderOperationsController(
        IProviderOperationsReadService service)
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
    public async Task<ActionResult<ProviderOperationsPortfolioReadModel>> GetPortfolio(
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



    [HttpGet("resources")]
    public async Task<ActionResult<ProviderResourceOperationsReadModel>> GetResources(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetResourcesAsync(
                providerOrganizationId,
                cancellationToken));

    }



    [HttpGet("customers")]
    public async Task<ActionResult<ProviderCustomerOperationsReadModel>> GetCustomers(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetCustomersAsync(
                providerOrganizationId,
                cancellationToken));

    }

}
