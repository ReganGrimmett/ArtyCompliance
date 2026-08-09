using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Arty.Api.Data.Identity.Entities;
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
        Guid? organizationId,
        IEnumerable<string> permissions)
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


        if (organizationId.HasValue)
        {
            claims.Add(
                new Claim(
                    "organizationId",
                    organizationId.Value.ToString()));
        }


        foreach (var permission in permissions)
        {
            claims.Add(
                new Claim(
                    "permission",
                    permission));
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