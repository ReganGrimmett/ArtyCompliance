using Arty.Application.Artimation;
using Arty.Application.Artimation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[NonController]
[Authorize]
[Route("api/assessments/{assessmentId:guid}/artimation")]
public sealed class AssessmentArtimationController :
    ControllerBase
{

    private readonly IAssessmentArtimationService _service;



    public AssessmentArtimationController(
        IAssessmentArtimationService service)
    {
        _service = service;
    }



    [HttpGet]
    public async Task<ActionResult<AssessmentArtimationSummaryReadModel>> Get(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetSummaryAsync(
                assessmentId,
                cancellationToken));

    }

}
