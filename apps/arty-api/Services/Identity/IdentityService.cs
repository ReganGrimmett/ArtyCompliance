using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Contracts.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly ArtyDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;


    public IdentityService(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        ArtyDbContext context,
        IJwtTokenService jwtTokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _jwtTokenService = jwtTokenService;
    }


    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request)
    {
        var existingUser =
            await _userManager.FindByEmailAsync(request.Email);


        if (existingUser != null)
        {
            throw new Exception("User already exists.");
        }


        var user = new User
        {
            UserName = request.Email,
            Email = request.Email,
            DisplayName = request.DisplayName,
            EmailConfirmed = false,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };


        var result =
            await _userManager.CreateAsync(
                user,
                request.Password);


        if (!result.Succeeded)
        {
            throw new Exception(
                string.Join(
                    ", ",
                    result.Errors.Select(
                        x => x.Description)));
        }


        var token =
            _jwtTokenService.GenerateToken(
                user,
                user.OrganizationMemberships
                    .Select(x => x.OrganizationId)
                    .FirstOrDefault(),

                user.OrganizationMemberships
                    .SelectMany(x => x.Role.RolePermissions)
                    .Select(x => x.Permission.Name)
                    .Distinct()
                    .ToList());


        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            Token = token
        };
    }



    public async Task<AuthResponse?> LoginAsync(
        LoginRequest request)
    {
        var user =
            await _context.Users
                .Include(x => x.OrganizationMemberships)
                    .ThenInclude(x => x.Organization)
                .Include(x => x.OrganizationMemberships)
                    .ThenInclude(x => x.Role)
                        .ThenInclude(x => x.RolePermissions)
                            .ThenInclude(x => x.Permission)
                .FirstOrDefaultAsync(
                    x => x.Email == request.Email);


        if (user == null)
        {
            return null;
        }


        var result =
            await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                false);


        if (!result.Succeeded)
        {
            return null;
        }


        var permissions =
            user.OrganizationMemberships
                .SelectMany(x => x.Role.RolePermissions)
                .Select(x => x.Permission.Name)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

        var token =
            _jwtTokenService.GenerateToken(
                user,
                user.OrganizationMemberships
                    .Select(x => x.OrganizationId)
                    .FirstOrDefault(),
                permissions);


        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            Token = token,

            Organizations = user.OrganizationMemberships
                .Select(x => new UserOrganizationResponse
                {
                    OrganizationId = x.OrganizationId,
                    Name = x.Organization.Name,
                    Slug = x.Organization.Slug,
                    Role = x.Role.Name
                })
                .ToList(),

            Permissions = user.OrganizationMemberships
                .SelectMany(x => x.Role.RolePermissions)
                .Select(x => x.Permission.Name)
                .Distinct()
                .OrderBy(x => x)
                .ToList()
        };
    }
}