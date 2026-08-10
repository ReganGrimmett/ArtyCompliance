using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class HttpCurrentSecurityContextTests
{
    [Fact]
    public async Task GetCurrentAsync_UsesOnlySelectedOrganizationPermissions()
    {
        await using var db = CreateDb();

        var userId = Guid.NewGuid();
        var organizationAId = Guid.NewGuid();
        var organizationBId = Guid.NewGuid();

        var user = new User
        {
            Id = userId.ToString(),
            UserName = "test-user",
            IsActive = true
        };

        var organizationA = new Organization
        {
            Id = organizationAId,
            Name = "Organization A",
            Slug = "organization-a",
            IsActive = true
        };

        var organizationB = new Organization
        {
            Id = organizationBId,
            Name = "Organization B",
            Slug = "organization-b",
            IsActive = true
        };

        var permissionA = new Permission
        {
            Name = "artifact.view",
            Module = "artifact"
        };

        var permissionB = new Permission
        {
            Name = "organization.manage",
            Module = "organization"
        };

        var roleA = new ArtyRole
        {
            Name = "Role A",
            Scope = "Organization"
        };

        var roleB = new ArtyRole
        {
            Name = "Role B",
            Scope = "Organization"
        };

        roleA.RolePermissions.Add(new RolePermission
        {
            Role = roleA,
            RoleId = roleA.Id,
            Permission = permissionA,
            PermissionId = permissionA.Id
        });

        roleB.RolePermissions.Add(new RolePermission
        {
            Role = roleB,
            RoleId = roleB.Id,
            Permission = permissionB,
            PermissionId = permissionB.Id
        });

        db.AddRange(
            user,
            organizationA,
            organizationB,
            permissionA,
            permissionB,
            roleA,
            roleB);

        db.OrganizationMemberships.AddRange(
            new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organizationA.Id,
                Organization = organizationA,
                RoleId = roleA.Id,
                Role = roleA
            },
            new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId = organizationB.Id,
                Organization = organizationB,
                RoleId = roleB.Id,
                Role = roleB
            });

        await db.SaveChangesAsync();

        var service = new HttpCurrentSecurityContext(
            CreateHttpContextAccessor(
                userId,
                organizationAId),
            db);

        var current = await service.GetCurrentAsync();

        Assert.NotNull(current);
        Assert.Equal(organizationAId, current.TargetOrganizationId);
        Assert.Contains("artifact.view", current.Permissions);
        Assert.DoesNotContain("organization.manage", current.Permissions);
    }

    [Fact]
    public async Task GetCurrentAsync_WhenSelectedMembershipIsRemoved_ReturnsNull()
    {
        await using var db = CreateDb();

        var userId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();

        var user = new User
        {
            Id = userId.ToString(),
            UserName = "test-user",
            IsActive = true
        };

        var organization = new Organization
        {
            Id = organizationId,
            Name = "Organization",
            Slug = "organization",
            IsActive = true
        };

        var role = new ArtyRole
        {
            Name = "Role",
            Scope = "Organization"
        };

        var membership = new OrganizationMembership
        {
            UserId = user.Id,
            User = user,
            OrganizationId = organization.Id,
            Organization = organization,
            RoleId = role.Id,
            Role = role
        };

        db.AddRange(user, organization, role, membership);
        await db.SaveChangesAsync();

        var service = new HttpCurrentSecurityContext(
            CreateHttpContextAccessor(
                userId,
                organizationId),
            db);

        db.OrganizationMemberships.Remove(membership);
        await db.SaveChangesAsync();

        var current = await service.GetCurrentAsync();

        Assert.Null(current);
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }

    private static IHttpContextAccessor CreateHttpContextAccessor(
        Guid userId,
        Guid organizationId)
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    userId.ToString()),
                new Claim(
                    "organizationId",
                    organizationId.ToString())
            },
            "Test");

        return new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            }
        };
    }
}
