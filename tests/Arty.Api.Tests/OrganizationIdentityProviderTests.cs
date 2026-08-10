using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public class OrganizationIdentityProviderTests
{
    [Fact]
    public async Task IdentityProvider_PersistsForCorrectOrganization()
    {
        await using var db = CreateDb();

        var organization = new Organization
        {
            Name = "Organization A",
            Slug = "organization-a"
        };

        var provider = new OrganizationIdentityProvider
        {
            OrganizationId = organization.Id,
            Organization = organization,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/tenant-a",
            ExternalTenantId = "tenant-a"
        };

        db.AddRange(organization, provider);
        await db.SaveChangesAsync();

        var storedOrganization = await db.Organizations
            .Include(x => x.IdentityProviders)
            .SingleAsync(x => x.Id == organization.Id);

        var storedProvider = Assert.Single(
            storedOrganization.IdentityProviders);

        Assert.Equal(
            organization.Id,
            storedProvider.OrganizationId);

        Assert.Equal(
            IdentityProviderType.MicrosoftEntra,
            storedProvider.ProviderType);

        Assert.Equal(
            "tenant-a",
            storedProvider.ExternalTenantId);
    }

    [Fact]
    public async Task IdentityProviders_RemainIsolatedByOrganization()
    {
        await using var db = CreateDb();

        var organizationA = new Organization
        {
            Name = "Organization A",
            Slug = "organization-a"
        };

        var organizationB = new Organization
        {
            Name = "Organization B",
            Slug = "organization-b"
        };

        var providerA = new OrganizationIdentityProvider
        {
            OrganizationId = organizationA.Id,
            Organization = organizationA,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/shared",
            ExternalTenantId = "shared-tenant"
        };

        var providerB = new OrganizationIdentityProvider
        {
            OrganizationId = organizationB.Id,
            Organization = organizationB,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/shared",
            ExternalTenantId = "shared-tenant"
        };

        db.AddRange(
            organizationA,
            organizationB,
            providerA,
            providerB);

        await db.SaveChangesAsync();

        var storedA = await db.Organizations
            .Include(x => x.IdentityProviders)
            .SingleAsync(x => x.Id == organizationA.Id);

        var storedB = await db.Organizations
            .Include(x => x.IdentityProviders)
            .SingleAsync(x => x.Id == organizationB.Id);

        var storedProviderA = Assert.Single(
            storedA.IdentityProviders);

        var storedProviderB = Assert.Single(
            storedB.IdentityProviders);

        Assert.Equal(
            organizationA.Id,
            storedProviderA.OrganizationId);

        Assert.Equal(
            organizationB.Id,
            storedProviderB.OrganizationId);

        Assert.NotEqual(
            storedProviderA.Id,
            storedProviderB.Id);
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
