using System.Security.Claims;

namespace Arty.Api.Services.Tenant;

public class OrganizationContext : IOrganizationContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;


    public OrganizationContext(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }


    public Guid? OrganizationId
    {
        get
        {
            var value =
                _httpContextAccessor
                    .HttpContext?
                    .User
                    .FindFirst("organizationId")
                    ?.Value;

            return Guid.TryParse(
                value,
                out var id)
                ? id
                : null;
        }
    }


    public string? UserId =>
        _httpContextAccessor
            .HttpContext?
            .User
            .FindFirst(
                ClaimTypes.NameIdentifier)
            ?.Value;


    public IReadOnlyCollection<string> Permissions =>
        _httpContextAccessor
            .HttpContext?
            .User
            .FindAll("permission")
            .Select(x => x.Value)
            .ToList()
        ?? new List<string>();
}