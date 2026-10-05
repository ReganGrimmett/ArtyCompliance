using Arty.Application.Artimation;
using Arty.Application.Artimation.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[NonController]
[Authorize]
[Route("api/artimation")]
public sealed class ArtimationWorkspaceController :
    ControllerBase
{

    private readonly IArtimationWorkspaceReadService _service;



    public ArtimationWorkspaceController(
        IArtimationWorkspaceReadService service)
    {
        _service = service;
    }



    [HttpGet("runners")]
    public async Task<ActionResult<IReadOnlyList<ArtimationRunnerReadModel>>> GetRunners(
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetRunnersAsync(
                cancellationToken));

    }



    [HttpGet("assessments/{assessmentId:guid}/executions")]
    public async Task<ActionResult<IReadOnlyList<ArtimationExecutionReadModel>>> GetExecutions(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetExecutionsAsync(
                assessmentId,
                cancellationToken));

    }



    [HttpGet("executions/{executionId:guid}/capture")]
    public async Task<ActionResult<ArtimationCaptureActivityReadModel>> GetCapture(
        Guid executionId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetCaptureActivityAsync(
                executionId,
                cancellationToken));

    }

}
