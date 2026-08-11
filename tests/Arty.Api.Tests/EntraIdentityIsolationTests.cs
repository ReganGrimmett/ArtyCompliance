using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Arty.Api.Services.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Security;

public sealed class EntraIdentityIsolationTests
{
    private const string TenantA =
        "14d853e3-82a8-4532-b1e9-e2d68e88f0de";

    private const string TenantB =
        "11111111-1111-1111-1111-111111111111";

    [Fact]
    public async Task TenantA_CannotDiscoverOrSelectTenantBOrganization()
    {
        await using var db = CreateDb();

        var user = CreateUser(true);

        var organizationA =
            CreateOrganization(
                "Organization A",
                "organization-a",
                true);

        var organizationB =
            CreateOrganization(
                "Organization B",
                "organization-b",
                true);

        var roleA = CreateRole("Role A");
        var roleB = CreateRole("Role B");

        db.AddRange(
            user,
            organizationA,
            organizationB,
            roleA,
            roleB);

        AddProvider(
            db,
            organizationA,
            TenantA,
            true);

        AddProvider(
            db,
            organizationB,
            TenantB,
            true);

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

        var organizationResolver =
            new EntraOrganizationResolver(db);

        var organizations =
            await organizationResolver.GetOrganizationsAsync(
                user.Id,
                TenantA);

        var discovered =
            Assert.Single(organizations);

        Assert.Equal(
            organizationA.Id,
            discovered.Id);

        Assert.DoesNotContain(
            organizations,
            x => x.Id == organizationB.Id);

        var jwt =
            new TestJwtTokenService();

        var selectionService =
            new SecurityContextSelectionService(
                db,
                jwt);

        var crossTenantSelection =
            await selectionService.SelectEntraOrganizationAsync(
                user.Id,
                TenantA,
                organizationB.Id);

        Assert.Null(
            crossTenantSelection);

        Assert.Equal(
            0,
            jwt.GenerateTokenCallCount);
    }

    [Fact]
    public async Task InactiveUser_CannotDiscoverOrSelectOrganization()
    {
        await using var db = CreateDb();

        var user = CreateUser(false);

        var organization =
            CreateOrganization(
                "Organization",
                "organization",
                true);

        var role =
            CreateRole("Role");

        db.AddRange(
            user,
            organization,
            role);

        AddProvider(
            db,
            organization,
            TenantA,
            true);

        AddMembership(
            db,
            user,
            organization,
            role);

        await db.SaveChangesAsync();

        var organizationResolver =
            new EntraOrganizationResolver(db);

        var organizations =
            await organizationResolver.GetOrganizationsAsync(
                user.Id,
                TenantA);

        Assert.Empty(
            organizations);

        var jwt =
            new TestJwtTokenService();

        var selectionService =
            new SecurityContextSelectionService(
                db,
                jwt);

        var selected =
            await selectionService.SelectEntraOrganizationAsync(
                user.Id,
                TenantA,
                organization.Id);

        Assert.Null(
            selected);

        Assert.Equal(
            0,
            jwt.GenerateTokenCallCount);
    }

    [Fact]
    public async Task DisabledOrganization_CannotBeDiscoveredOrSelected()
    {
        await using var db = CreateDb();

        var user = CreateUser(true);

        var organization =
            CreateOrganization(
                "Disabled Organization",
                "disabled-organization",
                false);

        var role =
            CreateRole("Role");

        db.AddRange(
            user,
            organization,
            role);

        AddProvider(
            db,
            organization,
            TenantA,
            true);

        AddMembership(
            db,
            user,
            organization,
            role);

        await db.SaveChangesAsync();

        var organizationResolver =
            new EntraOrganizationResolver(db);

        var organizations =
            await organizationResolver.GetOrganizationsAsync(
                user.Id,
                TenantA);

        Assert.Empty(
            organizations);

        var jwt =
            new TestJwtTokenService();

        var selectionService =
            new SecurityContextSelectionService(
                db,
                jwt);

        var selected =
            await selectionService.SelectEntraOrganizationAsync(
                user.Id,
                TenantA,
                organization.Id);

        Assert.Null(
            selected);

        Assert.Equal(
            0,
            jwt.GenerateTokenCallCount);
    }

    [Fact]
    public async Task MalformedTenantId_FailsClosed()
    {
        await using var db = CreateDb();

        var organizationResolver =
            new EntraOrganizationResolver(db);

        var organizations =
            await organizationResolver.GetOrganizationsAsync(
                Guid.NewGuid().ToString(),
                "not-a-valid-tenant-id");

        Assert.Empty(
            organizations);

        var jwt =
            new TestJwtTokenService();

        var selectionService =
            new SecurityContextSelectionService(
                db,
                jwt);

        var selected =
            await selectionService.SelectEntraOrganizationAsync(
                Guid.NewGuid().ToString(),
                "not-a-valid-tenant-id",
                Guid.NewGuid());

        Assert.Null(
            selected);

        Assert.Equal(
            0,
            jwt.GenerateTokenCallCount);
    }

    private static User CreateUser(
        bool isActive)
    {
        return new User
        {
            Id = Guid.NewGuid().ToString(),
            DisplayName = "Test User",
            IsActive = isActive
        };
    }

    private static Organization CreateOrganization(
        string name,
        string slug,
        bool isActive)
    {
        return new Organization
        {
            Name = name,
            Slug = slug,
            IsActive = isActive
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
        db.OrganizationMemberships.Add(
            new OrganizationMembership
            {
                UserId =
                    user.Id,

                User =
                    user,

                OrganizationId =
                    organization.Id,

                Organization =
                    organization,

                RoleId =
                    role.Id,

                Role =
                    role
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

    private sealed class TestJwtTokenService
        : IJwtTokenService
    {
        public int GenerateTokenCallCount
        {
            get;
            private set;
        }

        public string GenerateToken(
            User user,
            Guid? organizationId)
        {
            GenerateTokenCallCount++;

            return "test-token";
        }

        public string GenerateToken(
            User user,
            Arty.Api.Services.Authentication.JwtSecurityContext securityContext)
        {
            return GenerateToken(
                user,
                securityContext.TargetOrganizationId);
        }
    }
}
