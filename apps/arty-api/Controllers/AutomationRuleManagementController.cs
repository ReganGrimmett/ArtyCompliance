using Arty.Application.Notifications;
using Arty.Application.Notifications.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/automation-rules")]
public sealed class AutomationRuleManagementController :
    ControllerBase
{

    private readonly IAutomationRuleService _service;



    public AutomationRuleManagementController(
        IAutomationRuleService service)
    {
        _service = service;
    }



    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AutomationRuleReadModel>>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {

        return Ok(
            await _service.GetRulesAsync(
                organizationId,
                cancellationToken));

    }



    [HttpPost]
    public async Task<ActionResult<AutomationRuleReadModel>> Create(
        Guid organizationId,
        CreateAutomationRuleRequest request,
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
