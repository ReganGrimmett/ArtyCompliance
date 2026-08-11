using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Arty.Api.Data.Identity.Entities;
using Arty.Domain.Security;
using Microsoft.IdentityModel.Tokens;

namespace Arty.Api.Services.Authentication;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;

    public JwtTokenService(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(
        User user,
        Guid? organizationId)
    {
        if (!organizationId.HasValue)
        {
            return GenerateTokenInternal(
                user,
                securityContext: null);
        }

        return GenerateToken(
            user,
            new JwtSecurityContext(
                TargetOrganizationId: organizationId.Value,
                ActorOrganizationId: organizationId.Value,
                AccessPath: AccessPath.DirectMember,
                Designation: null,
                AccessGrantId: null));
    }

    public string GenerateToken(
        User user,
        JwtSecurityContext securityContext)
    {
        return GenerateTokenInternal(
            user,
            securityContext);
    }

    private string GenerateTokenInternal(
        User user,
        JwtSecurityContext? securityContext)
    {
        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                user.Id),

            new(
                JwtRegisteredClaimNames.Email,
                user.Email ?? string.Empty),

            new(
                "displayName",
                user.DisplayName)
        };

        if (securityContext is not null)
        {
            var targetOrganizationId =
                securityContext.TargetOrganizationId.ToString();

            // Retained for backward-compatible tenant routing.
            claims.Add(
                new Claim(
                    "organizationId",
                    targetOrganizationId));

            claims.Add(
                new Claim(
                    "targetOrganizationId",
                    targetOrganizationId));

            claims.Add(
                new Claim(
                    "accessPath",
                    securityContext.AccessPath.ToString()));

            if (securityContext.ActorOrganizationId.HasValue)
            {
                claims.Add(
                    new Claim(
                        "actorOrganizationId",
                        securityContext.ActorOrganizationId.Value.ToString()));
            }

            if (securityContext.Designation.HasValue)
            {
                claims.Add(
                    new Claim(
                        "designation",
                        securityContext.Designation.Value.ToString()));
            }

            if (securityContext.AccessGrantId.HasValue)
            {
                claims.Add(
                    new Claim(
                        "accessGrantId",
                        securityContext.AccessGrantId.Value.ToString()));
            }
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(
                _configuration["Jwt:Key"]!));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(
                double.Parse(
                    _configuration["Jwt:ExpirationMinutes"] ?? "60")),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }
}