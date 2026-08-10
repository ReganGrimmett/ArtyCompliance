using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Arty.Api.Tests.Security;

public sealed class SecurityContextIntegrationTests
{
    [Fact]
    public async Task SelectedOrganizationToken_ResolvesOnlySelectedOrganizationPermissions()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var organizationA = CreateOrganization(
            "Organization A",
            "organization-a");

        var organizationB = CreateOrganization(
            "Organization B",
            "organization-b");

        var artifactView = new Permission
        {
            Name = "artifact.view",
            Module = "artifact"
        };

        var organizationManage = new Permission
        {
            Name = "organization.manage",
            Module = "organization"
        };

        var roleA = CreateRole("Role A");
        var roleB = CreateRole("Role B");

        AddPermission(roleA, artifactView);
        AddPermission(roleB, organizationManage);

        db.AddRange(
            user,
            organizationA,
            organizationB,
            artifactView,
            organizationManage,
            roleA,
            roleB);

        AddMembership(
            db,
            user,
            organizationA,
            roleA);

        AddMembership(
            db,
            user,
            organizationB,
            roleB);

        await db.SaveChangesAsync();

        var jwtService =
            new JwtTokenService(
                CreateConfiguration());

        var selector =
            new SecurityContextSelectionService(
                db,
                jwtService);

        var selected =
            await selector.SelectOrganizationAsync(
                user.Id,
                organizationA.Id);

        Assert.NotNull(selected);

        var principal =
            ValidateToken(selected.Token);

        var securityContext =
            new HttpCurrentSecurityContext(
                CreateAccessor(principal),
                db);

        var current =
            await securityContext.GetCurrentAsync();

        Assert.NotNull(current);

        Assert.Equal(
            Guid.Parse(user.Id),
            current.UserId);

        Assert.Equal(
            organizationA.Id,
            current.TargetOrganizationId);

        Assert.Equal(
            organizationA.Id,
            current.ActorOrganizationId);

        Assert.Contains(
            "artifact.view",
            current.Permissions);

        Assert.DoesNotContain(
            "organization.manage",
            current.Permissions);
    }

    [Fact]
    public async Task ContextToken_UsesLivePermissionsAfterRoleChanges()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var organization = CreateOrganization(
            "Organization",
            "organization");

        var oldPermission = new Permission
        {
            Name = "artifact.view",
            Module = "artifact"
        };

        var newPermission = new Permission
        {
            Name = "organization.manage",
            Module = "organization"
        };

        var oldRole = CreateRole(
            "Old Role");

        var newRole = CreateRole(
            "New Role");

        AddPermission(
            oldRole,
            oldPermission);

        AddPermission(
            newRole,
            newPermission);

        db.AddRange(
            user,
            organization,
            oldPermission,
            newPermission,
            oldRole,
            newRole);

        var membership =
            AddMembership(
                db,
                user,
                organization,
                oldRole);

        await db.SaveChangesAsync();

        var jwtService =
            new JwtTokenService(
                CreateConfiguration());

        var selector =
            new SecurityContextSelectionService(
                db,
                jwtService);

        var selected =
            await selector.SelectOrganizationAsync(
                user.Id,
                organization.Id);

        Assert.NotNull(selected);

        var principal =
            ValidateToken(selected.Token);

        // Change authorization state after the token was issued.
        membership.RoleId =
            newRole.Id;

        membership.Role =
            newRole;

        await db.SaveChangesAsync();

        var securityContext =
            new HttpCurrentSecurityContext(
                CreateAccessor(principal),
                db);

        var current =
            await securityContext.GetCurrentAsync();

        Assert.NotNull(current);

        Assert.DoesNotContain(
            "artifact.view",
            current.Permissions);

        Assert.Contains(
            "organization.manage",
            current.Permissions);
    }
    [Fact]
    public async Task ContextToken_BecomesInvalidWhenMembershipIsRemoved()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var organization = CreateOrganization(
            "Organization",
            "organization");

        var role = CreateRole("Role");

        db.AddRange(
            user,
            organization,
            role);

        var membership =
            AddMembership(
                db,
                user,
                organization,
                role);

        await db.SaveChangesAsync();

        var jwtService =
            new JwtTokenService(
                CreateConfiguration());

        var selector =
            new SecurityContextSelectionService(
                db,
                jwtService);

        var selected =
            await selector.SelectOrganizationAsync(
                user.Id,
                organization.Id);

        Assert.NotNull(selected);

        var principal =
            ValidateToken(selected.Token);

        db.OrganizationMemberships.Remove(
            membership);

        await db.SaveChangesAsync();

        var securityContext =
            new HttpCurrentSecurityContext(
                CreateAccessor(principal),
                db);

        var current =
            await securityContext.GetCurrentAsync();

        Assert.Null(current);
    }

    private static IConfiguration CreateConfiguration()
    {
        var values =
            new Dictionary<string, string?>
            {
                ["Jwt:Key"] =
                    "ARTY_TEST_ONLY_KEY_0123456789_ABCDEFGHIJKLMNOPQRSTUVWXYZ",

                ["Jwt:Issuer"] =
                    "ArtyCompliance",

                ["Jwt:Audience"] =
                    "ArtyUsers",

                ["Jwt:ExpirationMinutes"] =
                    "60"
            };

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    private static ClaimsPrincipal ValidateToken(
        string token)
    {
        var key =
            new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    "ARTY_TEST_ONLY_KEY_0123456789_ABCDEFGHIJKLMNOPQRSTUVWXYZ"));

        var parameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "ArtyCompliance",

                ValidateAudience = true,
                ValidAudience = "ArtyUsers",

                ValidateLifetime = true,

                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,

                ClockSkew = TimeSpan.Zero
            };

        return new JwtSecurityTokenHandler()
            .ValidateToken(
                token,
                parameters,
                out _);
    }

    private static IHttpContextAccessor CreateAccessor(
        ClaimsPrincipal principal)
    {
        return new HttpContextAccessor
        {
            HttpContext =
                new DefaultHttpContext
                {
                    User = principal
                }
        };
    }

    private static User CreateUser()
    {
        return new User
        {
            Id = Guid.NewGuid().ToString(),
            DisplayName = "Test User",
            IsActive = true
        };
    }

    private static Organization CreateOrganization(
        string name,
        string slug)
    {
        return new Organization
        {
            Name = name,
            Slug = slug,
            IsActive = true
        };
    }

    private static ArtyRole CreateRole(
        string name)
    {
        return new ArtyRole
        {
            Name = name,
            Scope = "Organization"
        };
    }

    private static RolePermission AddPermission(
        ArtyRole role,
        Permission permission)
    {
        var rolePermission =
            new RolePermission
            {
                Role = role,
                RoleId = role.Id,
                Permission = permission,
                PermissionId = permission.Id
            };

        role.RolePermissions.Add(
            rolePermission);

        return rolePermission;
    }

    private static OrganizationMembership AddMembership(
        ArtyDbContext db,
        User user,
        Organization organization,
        ArtyRole role)
    {
        var membership =
            new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organization.Id,
                Organization = organization,
                RoleId = role.Id,
                Role = role
            };

        db.OrganizationMemberships.Add(
            membership);

        return membership;
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }
}
