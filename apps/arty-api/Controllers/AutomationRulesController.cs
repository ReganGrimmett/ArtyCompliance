using Arty.Application.Notifications.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Arty.Api.Controllers;


[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/automation")]
public sealed class AutomationRulesController :
    ControllerBase
{


    [HttpGet("rules")]
    public ActionResult<IReadOnlyList<AutomationRuleReadModel>> GetRules(
        Guid organizationId)
    {

        var rules =
            Array.Empty<AutomationRuleReadModel>();


        return Ok(rules);

    }

}
