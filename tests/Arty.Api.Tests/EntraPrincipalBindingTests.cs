using System.Security.Claims;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Services.Authentication;

namespace Arty.Api.Tests;

public class EntraPrincipalBindingTests
{
    [Fact]
    public void TryBindCanonicalUser_ReplacesExternalNameIdentifier()
    {
        var externalNameIdentifier =
            Guid.NewGuid().ToString();

        var artyUserId =
            Guid.NewGuid().ToString();

        var identity =
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        externalNameIdentifier),

                    new Claim(
                        "sub",
                        "subject-a"),

                    new Claim(
                        "tid",
                        "14d853e3-82a8-4532-b1e9-e2d68e88f0de"),

                    new Claim(
                        "oid",
                        "object-a")
                },
                "EntraBearer");

        var principal =
            new ClaimsPrincipal(identity);

        var user =
            new User
            {
                Id = artyUserId,
                DisplayName = "Test User"
            };

        var result =
            EntraPrincipalBinding.TryBindCanonicalUser(
                principal,
                user);

        Assert.True(result);

        Assert.Equal(
            artyUserId,
            principal.FindFirst(
                ClaimTypes.NameIdentifier)?.Value);

        Assert.DoesNotContain(
            principal.Claims,
            x =>
                x.Type == ClaimTypes.NameIdentifier &&
                x.Value == externalNameIdentifier);
    }

    [Fact]
    public void TryBindCanonicalUser_PreservesMicrosoftIdentityClaims()
    {
        var identity =
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        "sub",
                        "subject-a"),

                    new Claim(
                        "tid",
                        "14d853e3-82a8-4532-b1e9-e2d68e88f0de"),

                    new Claim(
                        "oid",
                        "object-a")
                },
                "EntraBearer");

        var principal =
            new ClaimsPrincipal(identity);

        var user =
            new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Test User"
            };

        var result =
            EntraPrincipalBinding.TryBindCanonicalUser(
                principal,
                user);

        Assert.True(result);

        Assert.Equal(
            "subject-a",
            principal.FindFirst("sub")?.Value);

        Assert.Equal(
            "14d853e3-82a8-4532-b1e9-e2d68e88f0de",
            principal.FindFirst("tid")?.Value);

        Assert.Equal(
            "object-a",
            principal.FindFirst("oid")?.Value);
    }

    [Fact]
    public void TryBindCanonicalUser_UnauthenticatedPrincipalReturnsFalse()
    {
        var principal =
            new ClaimsPrincipal(
                new ClaimsIdentity(
                    new[]
                    {
                        new Claim(
                            "sub",
                            "subject-a")
                    }));

        var user =
            new User
            {
                Id = Guid.NewGuid().ToString(),
                DisplayName = "Test User"
            };

        var result =
            EntraPrincipalBinding.TryBindCanonicalUser(
                principal,
                user);

        Assert.False(result);

        Assert.Null(
            principal.FindFirst(
                ClaimTypes.NameIdentifier));
    }
}
