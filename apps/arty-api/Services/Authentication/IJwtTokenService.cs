using Arty.Api.Data.Identity.Entities;

namespace Arty.Api.Services.Authentication;

public interface IJwtTokenService
{
    string GenerateToken(
        User user,
        Guid? organizationId);

    string GenerateToken(
        User user,
        JwtSecurityContext securityContext);
}