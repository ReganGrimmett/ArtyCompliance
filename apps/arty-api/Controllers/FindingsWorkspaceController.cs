using Arty.Application.Findings;
using Arty.Application.Findings.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/findings/workspace")]
public sealed class FindingsWorkspaceController :
    ControllerBase
{

    private readonly IFindingWorkspaceReadService _service;


    public FindingsWorkspaceController(
        IFindingWorkspaceReadService service)
    {
        _service = service;
    }



    [HttpGet]
    public async Task<ActionResult<FindingWorkspaceReadModel>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        var actor =
            User.FindFirst("organization_id")?.Value;


        if(
            actor is null ||
            !Guid.TryParse(
                actor,
                out var actorOrganizationId))
        {
            return Unauthorized();
        }



        var result =
            await _service.GetAsync(
                new GetFindingWorkspaceRequest
                {

                    ActorOrganizationId =
                        actorOrganizationId,

                    TargetOrganizationId =
                        organizationId,

                    IsProviderAccess =
                        User.Claims.Any(
                            c =>
                                c.Type ==
                                "provider_access")

                },
                cancellationToken);



        return Ok(result);

    }

}
