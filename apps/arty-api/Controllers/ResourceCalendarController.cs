using Arty.Application.Calendar;
using Arty.Application.Calendar.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/calendar/resources")]
public sealed class ResourceCalendarController :
    ControllerBase
{

    private readonly ICalendarReadService _service;



    public ResourceCalendarController(
        ICalendarReadService service)
    {
        _service = service;
    }



    [HttpGet("{resourceId:guid}/schedule")]
    public async Task<ActionResult<ResourceScheduleReadModel>> GetSchedule(
        Guid resourceId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetResourceScheduleAsync(
                resourceId,
                cancellationToken));

    }

}
