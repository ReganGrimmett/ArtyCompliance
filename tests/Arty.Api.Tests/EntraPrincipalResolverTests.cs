using System.Security.Claims;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public class EntraPrincipalResolverTests
{
    private const string TenantId =
        "14d853e3-82a8-4532-b1e9-e2d68e88f0de";

    private const string Issuer =
        "https://login.microsoftonline.com/14d853e3-82a8-4532-b1e9-e2d68e88f0de/v2.0";

    [Fact]
    public async Task ResolveUserAsync_MappedSubjectReturnsCanonicalUser()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var externalIdentity =
            CreateExternalIdentity(
                user,
                "subject-a");

        db.AddRange(user, externalIdentity);
        await db.SaveChangesAsync();

        var resolver = CreateResolver(db);

        var principal =
            CreatePrincipal(
                "subject-a");

        var resolved =
            await resolver.ResolveUserAsync(
                principal,
                Issuer);

        Assert.NotNull(resolved);
        Assert.Equal(user.Id, resolved.Id);
    }

    [Fact]
    public async Task ResolveUserAsync_DoesNotUseExternalNameIdentifierAsArtyUserId()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var externalIdentity =
            CreateExternalIdentity(
                user,
                "subject-a");

        db.AddRange(user, externalIdentity);
        await db.SaveChangesAsync();

        var resolver = CreateResolver(db);

        var externalNameIdentifier =
            Guid.NewGuid().ToString();

        var principal =
            CreatePrincipal(
                "subject-a",
                externalNameIdentifier);

        var resolved =
            await resolver.ResolveUserAsync(
                principal,
                Issuer);

        Assert.NotNull(resolved);
        Assert.Equal(user.Id, resolved.Id);
        Assert.NotEqual(
            externalNameIdentifier,
            resolved.Id);
    }

    [Fact]
    public async Task ResolveUserAsync_MissingSubjectReturnsNull()
    {
        await using var db = CreateDb();

        var resolver = CreateResolver(db);

        var identity =
            new ClaimsIdentity(
                new[]
                {
                    new Claim("tid", TenantId),
                    new Claim(
                        "oid",
                        Guid.NewGuid().ToString())
                },
                "EntraBearer");

        var principal =
            new ClaimsPrincipal(identity);

        var resolved =
            await resolver.ResolveUserAsync(
                principal,
                Issuer);

        Assert.Null(resolved);
    }

    [Fact]
    public async Task ResolveUserAsync_UnknownSubjectReturnsNull()
    {
        await using var db = CreateDb();

        var user = CreateUser();

        var externalIdentity =
            CreateExternalIdentity(
                user,
                "subject-a");

        db.AddRange(user, externalIdentity);
        await db.SaveChangesAsync();

        var resolver = CreateResolver(db);

        var principal =
            CreatePrincipal(
                "subject-b");

        var resolved =
            await resolver.ResolveUserAsync(
                principal,
                Issuer);

        Assert.Null(resolved);
    }

    private static EntraPrincipalResolver CreateResolver(
        ArtyDbContext db)
    {
        return new EntraPrincipalResolver(
            new ExternalIdentityResolver(db));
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

    private static UserExternalIdentity CreateExternalIdentity(
        User user,
        string subject)
    {
        return new UserExternalIdentity
        {
            UserId = user.Id,
            User = user,
            ProviderType =
                IdentityProviderType.MicrosoftEntra,
            Issuer = Issuer,
            Subject = subject,
            ExternalTenantId = TenantId,
            ExternalObjectId =
                Guid.NewGuid().ToString()
        };
    }

    private static ClaimsPrincipal CreatePrincipal(
        string subject,
        string? externalNameIdentifier = null)
    {
        var claims =
            new List<Claim>
            {
                new("sub", subject),
                new("tid", TenantId),
                new(
                    "oid",
                    Guid.NewGuid().ToString())
            };

        if (!string.IsNullOrWhiteSpace(
                externalNameIdentifier))
        {
            claims.Add(
                new Claim(
                    ClaimTypes.NameIdentifier,
                    externalNameIdentifier));
        }

        return new ClaimsPrincipal(
            new ClaimsIdentity(
                claims,
                "EntraBearer"));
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
