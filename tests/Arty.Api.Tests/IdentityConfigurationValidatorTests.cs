using Arty.Api.Services.Authentication;
using Microsoft.Extensions.Configuration;

namespace Arty.Api.Tests.Authentication;

public sealed class IdentityConfigurationValidatorTests
{
    [Fact]
    public void ValidDevelopmentConfiguration_Succeeds()
    {
        var configuration =
            CreateConfiguration(
                jwtKey:
                    "CHANGE_THIS_DEVELOPMENT_KEY_TO_A_LONG_RANDOM_SECRET_VALUE");

        IdentityConfigurationValidator.Validate(
            configuration,
            isDevelopment: true);
    }

    [Fact]
    public void MissingEntraConfiguration_FailsClosed()
    {
        var configuration =
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Jwt:Key"] =
                            new string('x', 64),

                        ["Jwt:Issuer"] =
                            "ArtyCompliance",

                        ["Jwt:Audience"] =
                            "ArtyUsers",

                        ["Jwt:ExpirationMinutes"] =
                            "60"
                    })
                .Build();

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    IdentityConfigurationValidator.Validate(
                        configuration,
                        isDevelopment: false));

        Assert.Contains(
            "Entra:",
            exception.Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ProductionConfiguration_RejectsDevelopmentJwtPlaceholder()
    {
        var configuration =
            CreateConfiguration(
                jwtKey:
                    "CHANGE_THIS_DEVELOPMENT_KEY_TO_A_LONG_RANDOM_SECRET_VALUE");

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    IdentityConfigurationValidator.Validate(
                        configuration,
                        isDevelopment: false));

        Assert.Contains(
            "placeholder",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProductionConfiguration_WithStrongSecret_Succeeds()
    {
        var configuration =
            CreateConfiguration(
                jwtKey:
                    new string('k', 64));

        IdentityConfigurationValidator.Validate(
            configuration,
            isDevelopment: false);
    }

    [Fact]
    public void MultitenantConfiguration_RejectsUnexpectedTenantAuthority()
    {
        var configuration =
            CreateConfiguration(
                jwtKey:
                    new string('k', 64),
                tenantId:
                    Guid.NewGuid().ToString());

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    IdentityConfigurationValidator.Validate(
                        configuration,
                        isDevelopment: false));

        Assert.Contains(
            "organizations",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WeakContextSigningKey_IsRejected()
    {
        var configuration =
            CreateConfiguration(
                jwtKey:
                    "short-key");

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    IdentityConfigurationValidator.Validate(
                        configuration,
                        isDevelopment: true));

        Assert.Contains(
            "32 bytes",
            exception.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProductionConfiguration_RequiresAuthenticationContext()
    {
        var configuration =
            CreateConfiguration(
                jwtKey:
                    new string('k', 64),
                requiredAuthenticationContext:
                    null);

        var exception =
            Assert.Throws<InvalidOperationException>(
                () =>
                    IdentityConfigurationValidator.Validate(
                        configuration,
                        isDevelopment: false));

        Assert.Contains(
            "RequiredAuthenticationContext",
            exception.Message,
            StringComparison.Ordinal);
    }

    private static IConfiguration CreateConfiguration(
        string jwtKey,
        string tenantId = "organizations",
        string? requiredAuthenticationContext = "c1")
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Entra:Instance"] =
                        "https://login.microsoftonline.com/",

                    ["Entra:TenantId"] =
                        tenantId,

                    ["Entra:ClientId"] =
                        "249ba476-14d8-46cd-8610-395974a7d64e",

                    ["Entra:Audience"] =
                        "249ba476-14d8-46cd-8610-395974a7d64e",

                    ["Entra:RequiredAuthenticationContext"] =
                        requiredAuthenticationContext,

                    ["Jwt:Key"] =
                        jwtKey,

                    ["Jwt:Issuer"] =
                        "ArtyCompliance",

                    ["Jwt:Audience"] =
                        "ArtyUsers",

                    ["Jwt:ExpirationMinutes"] =
                        "60"
                })
            .Build();
    }
}
