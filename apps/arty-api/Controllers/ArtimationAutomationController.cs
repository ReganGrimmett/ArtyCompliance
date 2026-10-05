using Arty.Application.Artimation;
using Arty.Application.Artimation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[NonController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/artimation/automations")]
public sealed class ArtimationAutomationController :
    ControllerBase
{

    private readonly IArtimationAutomationService _service;



    public ArtimationAutomationController(
        IArtimationAutomationService service)
    {
        _service = service;
    }



    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ArtimationAutomationDefinitionReadModel>>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetDefinitionsAsync(
                organizationId,
                cancellationToken));

    }



    [HttpPost]
    public async Task<ActionResult<ArtimationAutomationDefinitionReadModel>> Create(
        Guid organizationId,
        CreateArtimationAutomationRequest request,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.CreateAsync(
                request with
                {
                    OrganizationId =
                        organizationId
                },
                cancellationToken));

    }

}
