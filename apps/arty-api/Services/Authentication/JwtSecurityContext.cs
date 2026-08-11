using Arty.Domain.Security;

namespace Arty.Api.Services.Authentication;

public sealed record JwtSecurityContext(
    Guid TargetOrganizationId,
    Guid? ActorOrganizationId,
    AccessPath AccessPath,
    AccessDesignation? Designation,
    Guid? AccessGrantId);