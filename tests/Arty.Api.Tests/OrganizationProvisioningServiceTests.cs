using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services;
using Arty.Contracts.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class OrganizationProvisioningServiceTests
{
    private static readonly Guid OwnerRoleId =
        Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task CreateAsync_WhenUserHasNoMembership_CreatesOwnerMembership()
    {
        await using var db = CreateDb();

        var ownerRole = new ArtyRole
        {
            Id = OwnerRoleId,
            Name = "Owner",
            Scope = "Organization"
        };

        db.ArtyRoles.Add(ownerRole);
        await db.SaveChangesAsync();

        var userId = Guid.NewGuid().ToString();

        var service =
            new OrganizationProvisioningService(db);

        var result = await service.CreateAsync(
            userId,
            new CreateOrganizationRequest
            {
                Name = "Test Organization",
                Slug = "test-organization"
            });

        Assert.Equal("Test Organization", result.Name);
        Assert.Equal("test-organization", result.Slug);
        Assert.Equal("Owner", result.Role);

        var membership =
            await db.OrganizationMemberships
                .SingleAsync(x => x.UserId == userId);

        Assert.Equal(result.Id, membership.OrganizationId);
        Assert.Equal(OwnerRoleId, membership.RoleId);
    }

    [Fact]
    public async Task CreateAsync_WhenUserAlreadyHasMembership_RejectsSecondBootstrap()
    {
        await using var db = CreateDb();

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "test-user",
            IsActive = true
        };

        var organization = new Organization
        {
            Name = "Existing Organization",
            Slug = "existing-organization",
            IsActive = true
        };

        var ownerRole = new ArtyRole
        {
            Id = OwnerRoleId,
            Name = "Owner",
            Scope = "Organization"
        };

        var membership = new OrganizationMembership
        {
            UserId = user.Id,
            User = user,
            OrganizationId = organization.Id,
            Organization = organization,
            RoleId = ownerRole.Id,
            Role = ownerRole
        };

        db.AddRange(
            user,
            organization,
            ownerRole,
            membership);

        await db.SaveChangesAsync();

        var service =
            new OrganizationProvisioningService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(
                user.Id,
                new CreateOrganizationRequest
                {
                    Name = "Second Organization",
                    Slug = "second-organization"
                }));

        Assert.Equal(
            1,
            await db.Organizations.CountAsync());
    }

    private static ArtyDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<ArtyDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

        return new ArtyDbContext(options);
    }
}
