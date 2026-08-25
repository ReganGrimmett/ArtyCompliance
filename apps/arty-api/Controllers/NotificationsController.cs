using Arty.Application.Notifications;
using Arty.Application.Notifications.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/notifications")]
public sealed class NotificationsController :
    ControllerBase
{

    private readonly INotificationReadService _service;



    public NotificationsController(
        INotificationReadService service)
    {
        _service = service;
    }



    private bool HasOrganizationContext()
    {

        return User.HasClaim(
            "organization_id",
            "organization");

    }



    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationReadModel>>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        if(!HasOrganizationContext())
        {
            return Unauthorized();
        }


        return Ok(
            await _service.GetNotificationsAsync(
                organizationId,
                cancellationToken));

    }



    [HttpPost]
    public async Task<ActionResult<NotificationReadModel>> Create(
        Guid organizationId,
        CreateNotificationRequest request,
        CancellationToken cancellationToken)
    {

        if(!HasOrganizationContext())
        {
            return Unauthorized();
        }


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
