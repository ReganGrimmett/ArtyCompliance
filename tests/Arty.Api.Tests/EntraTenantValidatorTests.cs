using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public class EntraTenantValidatorTests
{
    private const string TenantId =
        "14d853e3-82a8-4532-b1e9-e2d68e88f0de";

    private const string Issuer =
        "https://login.microsoftonline.com/14d853e3-82a8-4532-b1e9-e2d68e88f0de/v2.0";

    [Fact]
    public async Task IsAllowedAsync_EnabledEnrolledTenantReturnsTrue()
    {
        await using var db = CreateDb();

        var organization = CreateOrganization(
            "Organization A",
            "organization-a");

        db.AddRange(
            organization,
            CreateProvider(
                organization,
                isEnabled: true));

        await db.SaveChangesAsync();

        var validator =
            new EntraTenantValidator(db);

        var allowed =
            await validator.IsAllowedAsync(
                TenantId,
                Issuer);

        Assert.True(allowed);
    }

    [Fact]
    public async Task IsAllowedAsync_DisabledProviderReturnsFalse()
    {
        await using var db = CreateDb();

        var organization = CreateOrganization(
            "Organization A",
            "organization-a");

        db.AddRange(
            organization,
            CreateProvider(
                organization,
                isEnabled: false));

        await db.SaveChangesAsync();

        var validator =
            new EntraTenantValidator(db);

        var allowed =
            await validator.IsAllowedAsync(
                TenantId,
                Issuer);

        Assert.False(allowed);
    }

    [Fact]
    public async Task IsAllowedAsync_DisabledOrganizationReturnsFalse()
    {
        await using var db = CreateDb();

        var organization = CreateOrganization(
            "Organization A",
            "organization-a");

        organization.IsActive = false;

        db.AddRange(
            organization,
            CreateProvider(
                organization,
                isEnabled: true));

        await db.SaveChangesAsync();

        var validator =
            new EntraTenantValidator(db);

        var allowed =
            await validator.IsAllowedAsync(
                TenantId,
                Issuer);

        Assert.False(allowed);
    }
    [Fact]
    public async Task IsAllowedAsync_MismatchedIssuerReturnsFalse()
    {
        await using var db = CreateDb();

        var organization = CreateOrganization(
            "Organization A",
            "organization-a");

        db.AddRange(
            organization,
            CreateProvider(
                organization,
                isEnabled: true));

        await db.SaveChangesAsync();

        var validator =
            new EntraTenantValidator(db);

        var allowed =
            await validator.IsAllowedAsync(
                TenantId,
                "https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/v2.0");

        Assert.False(allowed);
    }

    [Fact]
    public async Task IsAllowedAsync_UnknownTenantReturnsFalse()
    {
        await using var db = CreateDb();

        var organization = CreateOrganization(
            "Organization A",
            "organization-a");

        db.AddRange(
            organization,
            CreateProvider(
                organization,
                isEnabled: true));

        await db.SaveChangesAsync();

        var validator =
            new EntraTenantValidator(db);

        var unknownTenantId =
            "11111111-1111-1111-1111-111111111111";

        var unknownIssuer =
            $"https://login.microsoftonline.com/{unknownTenantId}/v2.0";

        var allowed =
            await validator.IsAllowedAsync(
                unknownTenantId,
                unknownIssuer);

        Assert.False(allowed);
    }

    [Fact]
    public async Task IsAllowedAsync_SameTenantAcrossOrganizationsReturnsTrue()
    {
        await using var db = CreateDb();

        var organizationA = CreateOrganization(
            "Organization A",
            "organization-a");

        var organizationB = CreateOrganization(
            "Organization B",
            "organization-b");

        db.AddRange(
            organizationA,
            organizationB,
            CreateProvider(
                organizationA,
                isEnabled: true),
            CreateProvider(
                organizationB,
                isEnabled: true));

        await db.SaveChangesAsync();

        var validator =
            new EntraTenantValidator(db);

        var allowed =
            await validator.IsAllowedAsync(
                TenantId,
                Issuer);

        Assert.True(allowed);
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

    private static OrganizationIdentityProvider CreateProvider(
        Organization organization,
        bool isEnabled)
    {
        return new OrganizationIdentityProvider
        {
            OrganizationId = organization.Id,
            Organization = organization,
            ProviderType =
                IdentityProviderType.MicrosoftEntra,
            Issuer = Issuer,
            ExternalTenantId = TenantId,
            IsEnabled = isEnabled,
            RequireSso = true
        };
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
