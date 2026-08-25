using Arty.Application.Organizations;
using Arty.Application.Organizations.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/workspace")]
public sealed class OrganizationWorkspaceController :
    ControllerBase
{

    private readonly IOrganizationWorkspaceReadService _service;


    public OrganizationWorkspaceController(
        IOrganizationWorkspaceReadService service)
    {
        _service = service;
    }


    [HttpGet]
    public async Task<ActionResult<OrganizationWorkspaceReadModel>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var actorOrganizationId =
            ResolveActorOrganizationId();


        var providerAccess =
            User.Claims.Any(
                claim =>
                    claim.Type ==
                    "provider_access");


        var request =
            new GetOrganizationWorkspaceRequest
            {
                ActorOrganizationId =
                    actorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                IsProviderAccess =
                    providerAccess
            };


        var result =
            await _service.GetAsync(
                request,
                cancellationToken);


        return Ok(result);
    }


    private Guid ResolveActorOrganizationId()
    {
        var claim =
            User.FindFirst(
                "organization_id");


        if(
            claim is null ||
            !Guid.TryParse(
                claim.Value,
                out var organizationId))
        {
            throw new UnauthorizedAccessException(
                "Missing organization security context.");
        }


        return organizationId;
    }
}
