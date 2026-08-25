using Arty.Application.Dashboard;
using Arty.Application.Dashboard.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arty.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardReadService _dashboardReadService;


    public DashboardController(
        IDashboardReadService dashboardReadService)
    {
        _dashboardReadService =
            dashboardReadService;
    }


    [HttpGet]
    public async Task<ActionResult<DashboardReadModel>> Get(
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var actorOrganizationId =
            ResolveOrganizationId();


        var isProviderAccess =
            User.Claims.Any(
                claim =>
                    claim.Type ==
                    "provider_access");


        var request =
            new GetDashboardRequest(
                new DashboardSecurityContext
                {
                    ActorOrganizationId =
                        actorOrganizationId,

                    TargetOrganizationId =
                        organizationId,

                    IsProviderAccess =
                        isProviderAccess
                });


        var result =
            await _dashboardReadService.GetDashboardAsync(
                request,
                cancellationToken);


        return Ok(result);
    }


    private Guid ResolveOrganizationId()
    {
        var claim =
            User.FindFirst(
                "organization_id");


        if(
            claim is null ||
            !Guid.TryParse(
                claim.Value,
                out var organizationId))
        {
            throw new UnauthorizedAccessException(
                "Missing organization security context.");
        }


        return organizationId;
    }
}
