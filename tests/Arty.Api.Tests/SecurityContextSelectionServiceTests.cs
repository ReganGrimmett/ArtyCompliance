using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class SecurityContextSelectionServiceTests
{
    [Fact]
    public async Task SelectOrganizationAsync_WhenUserIsNotMember_ReturnsNull()
    {
        await using var db = CreateDb();

        var jwt = new TestJwtTokenService();
        var service = new SecurityContextSelectionService(db, jwt);

        var result = await service.SelectOrganizationAsync(
            Guid.NewGuid().ToString(),
            Guid.NewGuid());

        Assert.Null(result);
        Assert.Equal(0, jwt.GenerateTokenCallCount);
    }

    [Fact]
    public async Task SelectOrganizationAsync_ReturnsOnlySelectedOrganizationPermissions()
    {
        await using var db = CreateDb();

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "test-user",
            IsActive = true
        };

        var organizationA = new Organization
        {
            Name = "Organization A",
            Slug = "organization-a",
            IsActive = true
        };

        var organizationB = new Organization
        {
            Name = "Organization B",
            Slug = "organization-b",
            IsActive = true
        };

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
            Permission = artifactView,
            PermissionId = artifactView.Id
        });

        roleB.RolePermissions.Add(new RolePermission
        {
            Role = roleB,
            RoleId = roleB.Id,
            Permission = organizationManage,
            PermissionId = organizationManage.Id
        });

        db.AddRange(
            user,
            organizationA,
            organizationB,
            artifactView,
            organizationManage,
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

        var jwt = new TestJwtTokenService();
        var service = new SecurityContextSelectionService(db, jwt);

        var result = await service.SelectOrganizationAsync(
            user.Id,
            organizationA.Id);

        Assert.NotNull(result);
        Assert.Equal(organizationA.Id, result.OrganizationId);
        Assert.Equal("Role A", result.Role);

        Assert.Contains(
            "artifact.view",
            result.Permissions);

        Assert.DoesNotContain(
            "organization.manage",
            result.Permissions);

        Assert.Equal(1, jwt.GenerateTokenCallCount);
        Assert.Equal(
            organizationA.Id,
            jwt.LastOrganizationId);
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }

    private sealed class TestJwtTokenService : IJwtTokenService
    {
        public int GenerateTokenCallCount { get; private set; }

        public Guid? LastOrganizationId { get; private set; }

        public string GenerateToken(
            User user,
            Guid? organizationId)
        {
            GenerateTokenCallCount++;
            LastOrganizationId = organizationId;

            return "test-token";
        }
    }
}
