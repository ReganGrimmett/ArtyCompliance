using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public class ExternalIdentityResolverTests
{
    [Fact]
    public async Task ResolveUserAsync_ReturnsMappedActiveUser()
    {
        await using var db = CreateDb();

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            Email = "user@example.com",
            DisplayName = "User",
            IsActive = true
        };

        var identity = new UserExternalIdentity
        {
            UserId = user.Id,
            User = user,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/tenant-a",
            Subject = "subject-a",
            ExternalTenantId = "tenant-a",
            ExternalObjectId = "object-a"
        };

        db.AddRange(user, identity);
        await db.SaveChangesAsync();

        var resolver = new ExternalIdentityResolver(db);

        var resolved = await resolver.ResolveUserAsync(
            IdentityProviderType.MicrosoftEntra,
            "https://issuer.example/tenant-a",
            "subject-a");

        Assert.NotNull(resolved);
        Assert.Equal(user.Id, resolved.Id);
    }

    [Fact]
    public async Task ResolveUserAsync_WrongIssuerReturnsNull()
    {
        await using var db = CreateDb();

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            DisplayName = "User",
            IsActive = true
        };

        var identity = new UserExternalIdentity
        {
            UserId = user.Id,
            User = user,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/tenant-a",
            Subject = "subject-a"
        };

        db.AddRange(user, identity);
        await db.SaveChangesAsync();

        var resolver = new ExternalIdentityResolver(db);

        var resolved = await resolver.ResolveUserAsync(
            IdentityProviderType.MicrosoftEntra,
            "https://issuer.example/tenant-b",
            "subject-a");

        Assert.Null(resolved);
    }

    [Fact]
    public async Task ResolveUserAsync_WrongSubjectReturnsNull()
    {
        await using var db = CreateDb();

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            DisplayName = "User",
            IsActive = true
        };

        var identity = new UserExternalIdentity
        {
            UserId = user.Id,
            User = user,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/tenant-a",
            Subject = "subject-a"
        };

        db.AddRange(user, identity);
        await db.SaveChangesAsync();

        var resolver = new ExternalIdentityResolver(db);

        var resolved = await resolver.ResolveUserAsync(
            IdentityProviderType.MicrosoftEntra,
            "https://issuer.example/tenant-a",
            "subject-b");

        Assert.Null(resolved);
    }

    [Fact]
    public async Task ResolveUserAsync_InactiveUserReturnsNull()
    {
        await using var db = CreateDb();

        var user = new User
        {
            Id = Guid.NewGuid().ToString(),
            DisplayName = "Inactive User",
            IsActive = false
        };

        var identity = new UserExternalIdentity
        {
            UserId = user.Id,
            User = user,
            ProviderType = IdentityProviderType.MicrosoftEntra,
            Issuer = "https://issuer.example/tenant-a",
            Subject = "subject-a"
        };

        db.AddRange(user, identity);
        await db.SaveChangesAsync();

        var resolver = new ExternalIdentityResolver(db);

        var resolved = await resolver.ResolveUserAsync(
            IdentityProviderType.MicrosoftEntra,
            "https://issuer.example/tenant-a",
            "subject-a");

        Assert.Null(resolved);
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
