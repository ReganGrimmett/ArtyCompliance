using System.Security.Claims;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Security;

public sealed class HttpCurrentSecurityContext : ICurrentSecurityContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpCurrentSecurityContext(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public ActiveSecurityContext? Current
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;

            if (user?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            var userIdValue =
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst("sub")?.Value;

            var organizationIdValue =
                user.FindFirst("organizationId")?.Value;

            if (!Guid.TryParse(userIdValue, out var userId) ||
                !Guid.TryParse(organizationIdValue, out var organizationId))
            {
                return null;
            }

            var permissions = user
                .FindAll("permission")
                .Select(x => x.Value)
                .ToHashSet(StringComparer.Ordinal);

            return new ActiveSecurityContext(
                UserId: userId,
                TargetOrganizationId: organizationId,
                ActorOrganizationId: organizationId,
                AssessmentId: null,
                AccessPath: AccessPath.DirectMember,
                Designation: null,
                AccessGrantId: null,
                Permissions: permissions);
        }
    }
}
