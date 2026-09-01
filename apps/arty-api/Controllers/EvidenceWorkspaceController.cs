using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Evidence;
using Arty.Application.Evidence.Contracts;
using Arty.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Arty.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/organizations/{organizationId:guid}/evidence/workspace")]
public sealed class EvidenceWorkspaceController :
    ControllerBase
{
    private readonly IEvidenceWorkspaceReadService _service;
    private readonly ICurrentSecurityContext _securityContext;

    public EvidenceWorkspaceController(
        IEvidenceWorkspaceReadService service,
        ICurrentSecurityContext securityContext)
    {
        _service =
            service ??
            throw new ArgumentNullException(
                nameof(service));

        _securityContext =
            securityContext ??
            throw new ArgumentNullException(
                nameof(securityContext));
    }

    [HttpGet]
    public async Task<ActionResult<EvidenceWorkspaceReadModel>>
        Get(
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await _securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Unauthorized();
        }

        /*
         * The route Organization is never treated as
         * authority. Reuse Arty's canonical actor/target
         * security-context factory so provider, managed
         * organization, and external-access boundaries
         * remain fail closed.
         */
        if (
            !DefinitionSchemaActorContextFactory.TryCreate(
                current,
                organizationId,
                out var actor)
        )
        {
            return NotFound();
        }

        if (
            !actor.ActorOrganizationId.HasValue ||
            actor.ActorOrganizationId.Value ==
                Guid.Empty
        )
        {
            return Unauthorized();
        }

        var actorOrganizationId =
            actor.ActorOrganizationId.Value;

        var request =
            new GetEvidenceWorkspaceRequest
            {
                ActorOrganizationId =
                    actorOrganizationId,

                TargetOrganizationId =
                    organizationId,

                IsProviderAccess =
                    actorOrganizationId !=
                    organizationId
            };

        var result =
            await _service.GetAsync(
                request,
                cancellationToken);

        return Ok(
            result);
    }
}