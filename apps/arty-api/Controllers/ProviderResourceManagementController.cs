using Arty.Application.ProviderOperations;
using Arty.Application.ProviderOperations.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/providers/{providerOrganizationId:guid}/resources")]
public sealed class ProviderResourceManagementController :
    ControllerBase
{

    private readonly IProviderResourceManagementService _service;



    public ProviderResourceManagementController(
        IProviderResourceManagementService service)
    {
        _service = service;
    }



    private bool IsProviderContext()
    {

        return User.HasClaim(
            "workspace_type",
            "provider");

    }



    [HttpPost("assign")]
    public async Task<ActionResult<ProviderResourceAssignmentReadModel>> Assign(
        Guid providerOrganizationId,
        CreateProviderAssignmentRequest request,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.AssignAsync(
                request with
                {
                    ProviderOrganizationId =
                        providerOrganizationId
                },
                cancellationToken));

    }



    [HttpGet("workload")]
    public async Task<ActionResult<ProviderWorkloadReadModel>> Workload(
        Guid providerOrganizationId,
        CancellationToken cancellationToken)
    {

        if(!IsProviderContext())
        {
            return Forbid();
        }


        return Ok(
            await _service.GetWorkloadAsync(
                providerOrganizationId,
                cancellationToken));

    }

}
