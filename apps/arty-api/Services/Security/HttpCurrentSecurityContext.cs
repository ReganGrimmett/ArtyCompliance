using System.Security.Claims;
using Arty.Api.Data;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Security;

public sealed class HttpCurrentSecurityContext : ICurrentSecurityContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ArtyDbContext _dbContext;

    public HttpCurrentSecurityContext(
        IHttpContextAccessor httpContextAccessor,
        ArtyDbContext dbContext)
    {
        _httpContextAccessor = httpContextAccessor;
        _dbContext = dbContext;
    }

    public async Task<ActiveSecurityContext?> GetCurrentAsync(
        CancellationToken cancellationToken = default)
    {
        var principal = _httpContextAccessor.HttpContext?.User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var userIdValue =
            principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;

        var organizationIdValue =
            principal.FindFirst("organizationId")?.Value;

        if (string.IsNullOrWhiteSpace(userIdValue) ||
            !Guid.TryParse(userIdValue, out var userId) ||
            !Guid.TryParse(organizationIdValue, out var organizationId))
        {
            return null;
        }

        var membership = await _dbContext.OrganizationMemberships
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Organization)
            .Include(x => x.Role)
                .ThenInclude(x => x.RolePermissions)
                    .ThenInclude(x => x.Permission)
            .SingleOrDefaultAsync(
                x =>
                    x.UserId == userIdValue &&
                    x.OrganizationId == organizationId,
                cancellationToken);

        if (membership is null ||
            !membership.User.IsActive ||
            !membership.Organization.IsActive)
        {
            return null;
        }

        var permissions = membership.Role.RolePermissions
            .Select(x => x.Permission.Name)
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
