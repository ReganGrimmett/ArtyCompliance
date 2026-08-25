using Arty.Application.Calendar;
using Arty.Application.Calendar.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/assessments/{assessmentId:guid}/timeline")]
public sealed class AssessmentTimelineController :
    ControllerBase
{

    private readonly IAssessmentTimelineService _service;



    public AssessmentTimelineController(
        IAssessmentTimelineService service)
    {
        _service = service;
    }



    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AssessmentTimelineEventReadModel>>> Get(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetTimelineAsync(
                assessmentId,
                cancellationToken));

    }

}
