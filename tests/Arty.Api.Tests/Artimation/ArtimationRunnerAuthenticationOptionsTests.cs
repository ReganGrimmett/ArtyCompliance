using Arty.Api.Services.Authentication;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerAuthenticationOptionsTests
{
    private static readonly Guid Tenant = Guid.Parse("abcdef01-2345-6789-abcd-ef0123456789");
    private static string Issuer => $"https://login.example.test/{Tenant:D}/v2.0";
    private static ArtimationRunnerAuthenticationOptions Valid() => new()
    {
        Enabled = true, AuthorityProfileKey = "trusted_runner.profile-1", Authority = "https://login.example.test/common/v2.0",
        Audience = "api://arty-synthetic-runner", RequiredApplicationRole = "Artimation.Runner", TrustedIssuers = [Issuer]
    };

    [Fact]
    public void Disabled_defaults_allow_human_startup_but_never_admit_a_workload_issuer()
    {
        var options = new ArtimationRunnerAuthenticationOptions();
        Assert.True(options.IsValid());
        Assert.False(options.AllowsIssuer(Issuer, Tenant));
        options.Authority = "http://untrusted.example";
        options.TrustedIssuers = [Issuer];
        Assert.True(options.IsValid());
        Assert.False(options.AllowsIssuer(Issuer, Tenant));
    }

    [Fact]
    public void Enabled_profile_requires_exact_configured_issuer_and_its_same_tenant()
    {
        var options = Valid();
        Assert.True(options.IsValid());
        Assert.True(options.AllowsIssuer(Issuer, Tenant));
        Assert.False(options.AllowsIssuer(Issuer, Guid.Empty));
        Assert.False(options.AllowsIssuer(Issuer, Guid.NewGuid()));
        Assert.False(options.AllowsIssuer(Issuer.Replace("login.example.test", "LOGIN.example.test", StringComparison.Ordinal), Tenant));
        Assert.False(options.AllowsIssuer(Issuer + "/", Tenant));
        Assert.False(options.AllowsIssuer($"https://login.example.test/{Guid.NewGuid():D}/v2.0", Tenant));
    }

    [Fact]
    public void Bounded_valid_server_profile_supports_an_explicit_same_host_custom_https_port()
    {
        var options = Valid();
        options.AuthorityProfileKey = new string('a', 100);
        options.Audience = new string('a', 500);
        options.RequiredApplicationRole = new string('a', 200);
        options.Authority = "https://login.example.test:8443/organizations/v2.0";
        options.TrustedIssuers = Enumerable.Range(1, 100).Select(value =>
            $"https://login.example.test:8443/{value:x8}-1234-5678-abcd-ef0123456789/v2.0").ToArray();
        Assert.True(options.IsValid());
        var tenant = Guid.Parse("00000001-1234-5678-abcd-ef0123456789");
        Assert.True(options.AllowsIssuer(options.TrustedIssuers[0], tenant));
        Assert.False(options.AllowsIssuer(options.TrustedIssuers[0].Replace(":8443", ":443", StringComparison.Ordinal), tenant));
    }

    [Theory]
    [InlineData("authority_http")]
    [InlineData("authority_credentials")]
    [InlineData("authority_query")]
    [InlineData("authority_fragment")]
    [InlineData("issuer_http")]
    [InlineData("issuer_credentials")]
    [InlineData("issuer_query")]
    [InlineData("issuer_fragment")]
    [InlineData("issuer_host")]
    [InlineData("issuer_port")]
    [InlineData("tenant_uppercase")]
    [InlineData("tenant_empty")]
    [InlineData("tenant_alias")]
    [InlineData("tenant_extra_path")]
    [InlineData("tenant_trailing_slash")]
    [InlineData("tenant_escaped")]
    [InlineData("tenant_dot_segment")]
    [InlineData("issuer_duplicate")]
    [InlineData("issuer_missing")]
    [InlineData("issuer_limit")]
    [InlineData("profile_empty")]
    [InlineData("profile_unsafe")]
    [InlineData("profile_limit")]
    [InlineData("role_empty")]
    [InlineData("role_limit")]
    [InlineData("audience_empty")]
    [InlineData("audience_limit")]
    public void Invalid_enabled_server_profile_fails_closed_for_every_workload_issuer(string change)
    {
        var options = Valid();
        switch (change)
        {
            case "authority_http": options.Authority = "http://login.example.test/common/v2.0"; break;
            case "authority_credentials": options.Authority = "https://user:password@login.example.test/common/v2.0"; break;
            case "authority_query": options.Authority += "?metadata=untrusted"; break;
            case "authority_fragment": options.Authority += "#untrusted"; break;
            case "issuer_http": options.TrustedIssuers = [Issuer.Replace("https://", "http://", StringComparison.Ordinal)]; break;
            case "issuer_credentials": options.TrustedIssuers = [Issuer.Replace("https://", "https://user:password@", StringComparison.Ordinal)]; break;
            case "issuer_query": options.TrustedIssuers = [Issuer + "?untrusted=value"]; break;
            case "issuer_fragment": options.TrustedIssuers = [Issuer + "#untrusted"]; break;
            case "issuer_host": options.TrustedIssuers = [Issuer.Replace("login.example.test", "attacker.example.test", StringComparison.Ordinal)]; break;
            case "issuer_port": options.TrustedIssuers = [Issuer.Replace("login.example.test", "login.example.test:8443", StringComparison.Ordinal)]; break;
            case "tenant_uppercase": options.TrustedIssuers = [$"https://login.example.test/{Tenant.ToString("D").ToUpperInvariant()}/v2.0"]; break;
            case "tenant_empty": options.TrustedIssuers = [$"https://login.example.test/{Guid.Empty:D}/v2.0"]; break;
            case "tenant_alias": options.TrustedIssuers = ["https://login.example.test/organizations/v2.0"]; break;
            case "tenant_extra_path": options.TrustedIssuers = [$"https://login.example.test/{Tenant:D}/extra/v2.0"]; break;
            case "tenant_trailing_slash": options.TrustedIssuers = [Issuer + "/"]; break;
            case "tenant_escaped": options.TrustedIssuers = [Issuer.Replace("abcdef01", "%61bcdef01", StringComparison.Ordinal)]; break;
            case "tenant_dot_segment": options.TrustedIssuers = [$"https://login.example.test/untrusted/../{Tenant:D}/v2.0"]; break;
            case "issuer_duplicate": options.TrustedIssuers = [Issuer, Issuer]; break;
            case "issuer_missing": options.TrustedIssuers = []; break;
            case "issuer_limit": options.TrustedIssuers = Enumerable.Range(1, 101).Select(value => $"https://login.example.test/{value:x8}-1234-5678-abcd-ef0123456789/v2.0").ToArray(); break;
            case "profile_empty": options.AuthorityProfileKey = " "; break;
            case "profile_unsafe": options.AuthorityProfileKey = "trusted/profile"; break;
            case "profile_limit": options.AuthorityProfileKey = new string('a', 101); break;
            case "role_empty": options.RequiredApplicationRole = " "; break;
            case "role_limit": options.RequiredApplicationRole = new string('a', 201); break;
            case "audience_empty": options.Audience = " "; break;
            case "audience_limit": options.Audience = new string('a', 501); break;
            default: throw new InvalidOperationException("Unknown synthetic configuration case.");
        }
        Assert.False(options.IsValid());
        Assert.False(options.AllowsIssuer(Issuer, Tenant));
        Assert.False(options.AllowsIssuer(options.TrustedIssuers.FirstOrDefault() ?? Issuer, Tenant));
    }

}
