using Arty.Application.Calendar;
using Arty.Application.Calendar.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/calendar/reminders")]
public sealed class ReminderController :
    ControllerBase
{

    private readonly IReminderService _service;



    public ReminderController(
        IReminderService service)
    {
        _service = service;
    }



    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CalendarReminderReadModel>>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetUpcomingRemindersAsync(
                organizationId,
                cancellationToken));

    }



    [HttpGet("preferences")]
    public async Task<ActionResult<ReminderPreferenceReadModel>> Preferences(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetPreferencesAsync(
                organizationId,
                cancellationToken));

    }

}
