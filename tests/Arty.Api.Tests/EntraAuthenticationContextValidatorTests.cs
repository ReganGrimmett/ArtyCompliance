using System.Security.Claims;
using Arty.Api.Services.Authentication;

namespace Arty.Api.Tests.Authentication;

public sealed class EntraAuthenticationContextValidatorTests
{
    [Fact]
    public void RequiredContext_WithMatchingClaim_Succeeds()
    {
        var principal =
            CreatePrincipal(
                new Claim(
                    "acrs",
                    "c1"));

        Assert.True(
            EntraAuthenticationContextValidator.IsSatisfied(
                principal,
                "c1"));
    }

    [Fact]
    public void RequiredContext_WithMissingClaim_FailsClosed()
    {
        var principal =
            CreatePrincipal();

        Assert.False(
            EntraAuthenticationContextValidator.IsSatisfied(
                principal,
                "c1"));
    }

    [Fact]
    public void RequiredContext_WithDifferentClaim_FailsClosed()
    {
        var principal =
            CreatePrincipal(
                new Claim(
                    "acrs",
                    "c2"));

        Assert.False(
            EntraAuthenticationContextValidator.IsSatisfied(
                principal,
                "c1"));
    }

    [Fact]
    public void JsonArrayAuthenticationContexts_AreSupported()
    {
        var principal =
            CreatePrincipal(
                new Claim(
                    "acrs",
                    """["c1","c2"]"""));

        Assert.True(
            EntraAuthenticationContextValidator.IsSatisfied(
                principal,
                "c2"));
    }

    private static ClaimsPrincipal CreatePrincipal(
        params Claim[] claims)
    {
        var identity =
            new ClaimsIdentity(
                claims,
                authenticationType:
                    "EntraTest");

        return new ClaimsPrincipal(
            identity);
    }
}
