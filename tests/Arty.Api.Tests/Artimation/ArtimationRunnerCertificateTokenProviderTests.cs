using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Api.Tests.Artimation;

/// <summary>Ephemeral test-owned RSA certificates; no certificate is installed and no Entra call/IAM is performed.</summary>
public sealed class ArtimationRunnerCertificateTokenProviderTests
{
    [Theory]
    [InlineData("client")]
    [InlineData("tenant")]
    [InlineData("common")]
    [InlineData("http")]
    [InlineData("foreign_host")]
    [InlineData("resource_credentials")]
    [InlineData("resource_query")]
    [InlineData("resource_fragment")]
    [InlineData("default_scope")]
    [InlineData("thumbprint")]
    [InlineData("certificate_hash")]
    [InlineData("store")]
    public void Certificate_configuration_cannot_choose_delegated_or_untrusted_authority(string change)
    {
        var options = Options();
        options = change switch
        {
            "client" => options with { ClientId = Guid.Empty }, "tenant" => options with { TenantId = Guid.Empty },
            "common" => options with { AuthorityHost = "login.microsoftonline.com/common" },
            "http" => options with { AuthorityHost = "http://login.microsoftonline.com" },
            "foreign_host" => options with { AuthorityHost = "attacker.example.test" },
            "resource_credentials" => options with { ApiResourceId = "https://user:secret@api.example.test" },
            "resource_query" => options with { ApiResourceId = "https://api.example.test?secret=private" },
            "resource_fragment" => options with { ApiResourceId = "https://api.example.test#private" },
            "default_scope" => options with { ApiResourceId = "api://" + Guid.NewGuid().ToString("D") + "/.default" },
            "thumbprint" => options with { CertificateThumbprint = "private" },
            "certificate_hash" => options with { CertificateSha256 = new string('A', 64) },
            "store" => options with { StoreLocation = "Other" }, _ => throw new InvalidOperationException()
        };
        Assert.Equal("artimation.runner.host.certificate_configuration_invalid",
            Assert.Throws<ArtimationRunnerHostException>(() => options.Validate()).Code);
    }
    [Theory]
    [InlineData("login.microsoftonline.com")]
    [InlineData("login.microsoftonline.us")]
    public void Authority_and_scope_are_exact_tenant_application_resources(string host)
    {
        var options = Options() with { AuthorityHost = host };
        options.Validate();
        Assert.Equal("https://" + host + "/" + options.TenantId.ToString("D"), options.Authority);
        Assert.Equal(options.ApiResourceId + "/.default", options.Scope);
    }
    [Theory]
    [InlineData("missing")]
    [InlineData("public_only")]
    [InlineData("wrong_hash")]
    [InlineData("expired")]
    [InlineData("not_yet_valid")]
    [InlineData("weak_rsa")]
    public async Task Invalid_local_certificate_never_invokes_token_acquisition(string change)
    {
        using var fixture = new Certificates(change);
        var source = new Source(fixture.Certificate) { Missing = change == "missing" };
        var options = fixture.Options;
        if (change == "wrong_hash") options = options with { CertificateSha256 = new string('b', 64) };
        var calls = 0;
        using var provider = new ArtimationRunnerCertificateTokenProvider(options, source, TimeProvider.System,
            (_, _) => { calls++; return new Tokens(); });
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => provider.GetAsync());
        Assert.Equal("artimation.runner.host.certificate_unavailable", error.Code);
        Assert.Equal(0, calls); Assert.DoesNotContain("private", error.ToString());
    }
    [Fact]
    public async Task Valid_private_certificate_uses_one_cache_and_exact_approved_configuration_only()
    {
        using var fixture = new Certificates(); var source = new Source(fixture.Certificate); var tokens = new Tokens(); var clients = 0;
        using var provider = new ArtimationRunnerCertificateTokenProvider(fixture.Options, source, TimeProvider.System,
            (options, certificate) =>
            {
                clients++; Assert.Equal(fixture.Options, options); Assert.True(certificate.HasPrivateKey);
                Assert.Equal(fixture.Certificate.Thumbprint, certificate.Thumbprint); return tokens;
            });
        Assert.Equal("synthetic-cached-token", (await provider.GetAsync()).Value);
        Assert.Equal("synthetic-cached-token", (await provider.GetAsync()).Value);
        Assert.Equal(1, clients); Assert.Equal(2, tokens.Calls); Assert.Equal(4, source.Calls);
    }
    [Fact]
    public async Task Removed_certificate_denies_even_when_an_application_token_is_cached()
    {
        using var fixture = new Certificates(); var source = new Source(fixture.Certificate); var tokens = new Tokens();
        using var provider = new ArtimationRunnerCertificateTokenProvider(fixture.Options, source, TimeProvider.System, (_, _) => tokens);
        await provider.GetAsync(); source.Missing = true;
        Assert.Equal("artimation.runner.host.certificate_unavailable",
            (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => provider.GetAsync())).Code);
        Assert.Equal(1, tokens.Calls);
    }
    [Fact]
    public async Task Certificate_removed_during_token_await_cannot_escape_the_final_store_check()
    {
        using var fixture = new Certificates(); var source = new Source(fixture.Certificate); var tokens = new Tokens { Block = true };
        using var provider = new ArtimationRunnerCertificateTokenProvider(fixture.Options, source, TimeProvider.System, (_, _) => tokens);
        var pending = provider.GetAsync(); await tokens.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        source.Missing = true; tokens.Release.TrySetResult(true);
        Assert.Equal("artimation.runner.host.certificate_unavailable",
            (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => pending)).Code);
    }
    [Theory]
    [InlineData("expired")]
    [InlineData("unsafe")]
    [InlineData("outage")]
    public async Task Token_result_or_private_backend_details_do_not_become_a_fallback(string change)
    {
        using var fixture = new Certificates(); var tokens = new Tokens { Change = change };
        using var provider = new ArtimationRunnerCertificateTokenProvider(fixture.Options, new Source(fixture.Certificate), TimeProvider.System, (_, _) => tokens);
        var error = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => provider.GetAsync());
        Assert.Equal(change == "outage" ? "artimation.runner.host.certificate_token_unavailable" : "artimation.runner.host.token_unavailable", error.Code);
        Assert.DoesNotContain("private", error.ToString());
    }
    [Fact]
    public async Task Cancellation_of_token_acquisition_preserves_the_caller_signal()
    {
        using var fixture = new Certificates(); var tokens = new Tokens { Block = true }; using var stop = new CancellationTokenSource();
        using var provider = new ArtimationRunnerCertificateTokenProvider(fixture.Options, new Source(fixture.Certificate), TimeProvider.System, (_, _) => tokens);
        var pending = provider.GetAsync(stop.Token); await tokens.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }
    internal static ArtimationRunnerCertificateOptions Options() => new(Guid.NewGuid(), Guid.NewGuid(), "login.microsoftonline.com",
        "api://" + Guid.NewGuid().ToString("D"), new string('A', 40), new string('a', 64));
    private sealed class Certificates : IDisposable
    {
        private readonly RSA _rsa;
        internal X509Certificate2 Certificate { get; }
        internal ArtimationRunnerCertificateOptions Options { get; }
        internal Certificates(string? change = null)
        {
            _rsa = RSA.Create(change == "weak_rsa" ? 1024 : 2048);
            var request = new CertificateRequest("CN=ARTY test-owned ephemeral certificate", _rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var start = DateTimeOffset.UtcNow.AddMinutes(-1); var end = DateTimeOffset.UtcNow.AddHours(1);
            if (change == "expired") { start = DateTimeOffset.UtcNow.AddHours(-2); end = DateTimeOffset.UtcNow.AddMinutes(-1); }
            if (change == "not_yet_valid") { start = DateTimeOffset.UtcNow.AddMinutes(2); end = DateTimeOffset.UtcNow.AddHours(1); }
            using var privateCertificate = request.CreateSelfSigned(start, end);
            Certificate = change == "public_only" ? X509CertificateLoader.LoadCertificate(privateCertificate.RawData) : new X509Certificate2(privateCertificate);
            Options = ArtimationRunnerCertificateTokenProviderTests.Options() with { CertificateThumbprint = Certificate.Thumbprint,
                CertificateSha256 = Convert.ToHexString(SHA256.HashData(Certificate.RawData)).ToLowerInvariant() };
        }
        public void Dispose() { Certificate.Dispose(); _rsa.Dispose(); }
    }
    private sealed class Source(X509Certificate2 certificate) : IArtimationRunnerCertificateSource
    {
        internal int Calls; internal bool Missing;
        public X509Certificate2 Open(ArtimationRunnerCertificateOptions options)
        { Calls++; if (Missing) throw new ArtimationRunnerHostException("artimation.runner.host.certificate_unavailable"); return new X509Certificate2(certificate); }
    }
    private sealed class Tokens : IArtimationRunnerCertificateTokenAcquirer
    {
        internal int Calls; internal bool Block; internal string? Change;
        internal TaskCompletionSource<bool> Entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ArtimationRunnerAccessToken> AcquireAsync(CancellationToken ct)
        {
            Calls++; Entered.TrySetResult(true); if (Block) await Release.Task.WaitAsync(ct);
            if (Change == "outage") throw new InvalidOperationException("private certificate-provider details");
            return new(Change == "unsafe" ? "private token" : "synthetic-cached-token",
                Change == "expired" ? DateTime.UtcNow.AddSeconds(-1) : DateTime.UtcNow.AddMinutes(10));
        }
    }
}