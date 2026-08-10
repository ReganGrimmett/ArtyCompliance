using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public class EntraOrganizationResolverTests
{
    private const string TenantId =
        "14d853e3-82a8-4532-b1e9-e2d68e88f0de";

    [Fact]
    public async Task GetOrganizationsAsync_ReturnsMatchingMembership()
    {
        await using var db = CreateDb();

        var user = CreateUser();
        var organization = CreateOrganization(
            "Organization A",
            "organization-a");
        var role = CreateRole("Administrator");

        AddProvider(
            db,
            organization,
            TenantId,
            true);

        AddMembership(
            db,
            user,
            organization,
            role);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var results =
            await resolver.GetOrganizationsAsync(
                user.Id,
                TenantId);

        var result = Assert.Single(results);

        Assert.Equal(organization.Id, result.Id);
        Assert.Equal("Administrator", result.Role);
    }

    [Fact]
    public async Task GetOrganizationsAsync_DoesNotReturnDifferentTenant()
    {
        await using var db = CreateDb();

        var user = CreateUser();
        var organization = CreateOrganization(
            "Organization A",
            "organization-a");
        var role = CreateRole("Administrator");

        AddProvider(
            db,
            organization,
            "11111111-1111-1111-1111-111111111111",
            true);

        AddMembership(
            db,
            user,
            organization,
            role);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var results =
            await resolver.GetOrganizationsAsync(
                user.Id,
                TenantId);

        Assert.Empty(results);
    }

    [Fact]
    public async Task GetOrganizationsAsync_DoesNotReturnOrganizationWithoutMembership()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var organization = CreateOrganization(
            "Organization A",
            "organization-a");

        db.Add(user);

        AddProvider(
            db,
            organization,
            TenantId,
            true);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var results =
            await resolver.GetOrganizationsAsync(
                user.Id,
                TenantId);

        Assert.Empty(results);
    }

    [Fact]
    public async Task GetOrganizationsAsync_DisabledProviderReturnsNothing()
    {
        await using var db = CreateDb();

        var user = CreateUser();
        var organization = CreateOrganization(
            "Organization A",
            "organization-a");
        var role = CreateRole("Administrator");

        AddProvider(
            db,
            organization,
            TenantId,
            false);

        AddMembership(
            db,
            user,
            organization,
            role);

        await db.SaveChangesAsync();

        var resolver =
            new EntraOrganizationResolver(db);

        var results =
            await resolver.GetOrganizationsAsync(
                user.Id,
                TenantId);

        Assert.Empty(results);
    }

    [Fact]
    public async Task GetOrganizationsAsync_AllowsMultipleEligibleOrganizations()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var organizationA = CreateOrganization(
            "Organization A",
            "organization-a");

        var organizationB = CreateOrganization(
            "Organization B",
            "organization-b");

        var roleA = CreateRole("Administrator");
        var roleB = CreateRole("Viewer");

        AddProvider(db, organizationA, TenantId, true);
        AddProvider(db, organizationB, TenantId, true);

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

        var resolver =
            new EntraOrganizationResolver(db);

        var results =
            await resolver.GetOrganizationsAsync(
                user.Id,
                TenantId);

        Assert.Equal(2, results.Count);

        Assert.Contains(
            results,
            x => x.Id == organizationA.Id);

        Assert.Contains(
            results,
            x => x.Id == organizationB.Id);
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

    private static void AddProvider(
        ArtyDbContext db,
        Organization organization,
        string tenantId,
        bool isEnabled)
    {
        db.Add(
            new OrganizationIdentityProvider
            {
                OrganizationId =
                    organization.Id,
                Organization =
                    organization,
                ProviderType =
                    IdentityProviderType.MicrosoftEntra,
                Issuer =
                    $"https://login.microsoftonline.com/{tenantId}/v2.0",
                ExternalTenantId =
                    tenantId,
                IsEnabled =
                    isEnabled,
                RequireSso =
                    true
            });
    }

    private static void AddMembership(
        ArtyDbContext db,
        User user,
        Organization organization,
        ArtyRole role)
    {
        db.Add(
            new OrganizationMembership
            {
                UserId = user.Id,
                User = user,
                OrganizationId =
                    organization.Id,
                Organization =
                    organization,
                RoleId = role.Id,
                Role = role
            });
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
