using Arty.Application.Calendar;
using Arty.Application.Calendar.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/calendar")]
public sealed class CalendarController :
    ControllerBase
{

    private readonly ICalendarReadService _service;



    public CalendarController(
        ICalendarReadService service)
    {
        _service = service;
    }



    private bool HasOrganizationContext()
    {

        return User.HasClaim(
            "organization_id",
            "organization");

    }



    [HttpGet("events")]
    public async Task<ActionResult<IReadOnlyList<CalendarEventReadModel>>> GetEvents(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        if(!HasOrganizationContext())
        {
            return Unauthorized();
        }


        return Ok(
            await _service.GetEventsAsync(
                organizationId,
                cancellationToken));

    }



    [HttpPost("events")]
    public async Task<ActionResult<CalendarEventReadModel>> CreateEvent(
        Guid organizationId,
        CreateCalendarEventRequest request,
        CancellationToken cancellationToken)
    {

        if(!HasOrganizationContext())
        {
            return Unauthorized();
        }


        return Ok(
            await _service.CreateEventAsync(
                request with
                {
                    OrganizationId =
                        organizationId
                },
                cancellationToken));

    }

}
