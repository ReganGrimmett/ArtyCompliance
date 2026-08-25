using Arty.Application.ProviderOperations;
using Arty.Application.ProviderOperations.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/providers/{providerOrganizationId:guid}/agreements")]
public sealed class ProviderAgreementOperationsController :
    ControllerBase
{

    private readonly IProviderAgreementOperationsReadService _service;



    public ProviderAgreementOperationsController(
        IProviderAgreementOperationsReadService service)
    {
        _service = service;
    }



    private bool IsProviderContext()
    {

        return User.HasClaim(
            "workspace_type",
            "provider");

    }



    [HttpGet]
    public async Task<ActionResult<ProviderAgreementOperationsReadModel>> GetAgreements(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetAgreementsAsync(
                providerOrganizationId,
                cancellationToken));

    }



    [HttpGet("customers")]
    public async Task<ActionResult<IReadOnlyList<CustomerEngagementStatusReadModel>>> GetCustomers(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetCustomerEngagementsAsync(
                providerOrganizationId,
                cancellationToken));

    }

}
