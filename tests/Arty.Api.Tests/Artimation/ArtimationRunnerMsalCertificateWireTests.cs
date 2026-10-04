using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.Identity.Client;

namespace Arty.Api.Tests.Artimation;

/// <summary>Actual MSAL certificate flow with test-owned RSA and intercepted HTTPS metadata/token endpoints; no network or IAM.</summary>
public sealed class ArtimationRunnerMsalCertificateWireTests
{
    [Theory]
    [InlineData("login.microsoftonline.com")]
    [InlineData("login.microsoftonline.us")]
    public async Task Actual_MSAL_sends_verifiable_app_certificate_assertion_and_default_resource_scope_then_uses_app_cache(string host)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=ARTY ephemeral MSAL wire test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
        var options = ArtimationRunnerCertificateTokenProviderTests.Options() with { AuthorityHost = host,
            CertificateThumbprint = certificate.Thumbprint, CertificateSha256 = Convert.ToHexString(SHA256.HashData(certificate.RawData)).ToLowerInvariant() };
        using var handler = new Wire(options, certificate); using var http = new HttpClient(handler);
        var source = new CertificateSource(certificate);
        using var provider = new ArtimationRunnerCertificateTokenProvider(options, source, TimeProvider.System,
            (configured, approved) => new ArtimationRunnerMsalCertificateTokenAcquirer(configured, approved, new HttpFactory(http)));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var first = await provider.GetAsync(deadline.Token); var second = await provider.GetAsync(deadline.Token);
        Assert.Equal("synthetic-MSAL-issued-token", first.Value); Assert.Equal(first.Value, second.Value);
        Assert.True(first.ExpiresAtUtc > DateTime.UtcNow.AddMinutes(30)); Assert.Equal(1, handler.TokenCalls);
        Assert.Equal(4, source.OpenCalls); // Fresh certificate before and after both actual MSAL calls, including app cache hit.
        source.Removed = true;
        Assert.Equal("artimation.runner.host.certificate_unavailable",
            (await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => provider.GetAsync(deadline.Token))).Code);
        Assert.Equal(1, handler.TokenCalls); Assert.Equal(5, source.OpenCalls);
    }
    private sealed class CertificateSource(X509Certificate2 certificate) : IArtimationRunnerCertificateSource
    {
        internal int OpenCalls; internal bool Removed;
        public X509Certificate2 Open(ArtimationRunnerCertificateOptions options)
        {
            OpenCalls++;
            if (Removed) throw new ArtimationRunnerHostException("artimation.runner.host.certificate_unavailable");
            return new X509Certificate2(certificate);
        }
    }
    private sealed class HttpFactory(HttpClient http) : IMsalHttpClientFactory
    { public HttpClient GetHttpClient() => http; }
    private sealed class Wire(ArtimationRunnerCertificateOptions options, X509Certificate2 certificate) : HttpMessageHandler
    {
        internal int TokenCalls;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal(Uri.UriSchemeHttps, request.RequestUri!.Scheme); Assert.Contains(request.RequestUri.Host, new[] { "login.microsoftonline.com", "login.microsoftonline.us" });
            var tokenEndpoint = options.Authority + "/oauth2/v2.0/token";
            var discovery = options.Authority + "/v2.0/.well-known/openid-configuration";
            if (request.RequestUri.AbsolutePath.Contains("/discovery/instance", StringComparison.Ordinal))
                return Json(new { tenant_discovery_endpoint = discovery, metadata = new[] { new { preferred_network = options.AuthorityHost,
                    preferred_cache = options.AuthorityHost, aliases = new[] { options.AuthorityHost } } } });
            if (request.Method == HttpMethod.Get && request.RequestUri.AbsolutePath.EndsWith("/.well-known/openid-configuration", StringComparison.Ordinal))
                return Json(new { issuer = options.Authority + "/v2.0", authorization_endpoint = options.Authority + "/oauth2/v2.0/authorize",
                    token_endpoint = tokenEndpoint, end_session_endpoint = options.Authority + "/oauth2/v2.0/logout" });
            Assert.Equal(HttpMethod.Post, request.Method); Assert.Equal(tokenEndpoint, request.RequestUri.AbsoluteUri);
            var body = await request.Content!.ReadAsStringAsync(ct);
            var fields = body.Split('&').Select(part => part.Split('=', 2)).ToDictionary(part => Uri.UnescapeDataString(part[0]),
                part => Uri.UnescapeDataString(part[1].Replace('+', ' ')), StringComparer.Ordinal);
            Assert.Equal("client_credentials", fields["grant_type"]); Assert.Equal(options.ClientId.ToString("D"), fields["client_id"]);
            Assert.Equal(options.Scope, fields["scope"]); Assert.DoesNotContain("client_secret", fields.Keys);
            Assert.Equal("urn:ietf:params:oauth:client-assertion-type:jwt-bearer", fields["client_assertion_type"]);
            var parts = fields["client_assertion"].Split('.'); Assert.Equal(3, parts.Length);
            using var header = JsonDocument.Parse(Decode(parts[0])); using var claims = JsonDocument.Parse(Decode(parts[1]));
            var algorithm = header.RootElement.GetProperty("alg").GetString(); Assert.Contains(algorithm, new[] { "RS256", "PS256" });
            Assert.Equal(options.ClientId.ToString("D"), claims.RootElement.GetProperty("iss").GetString());
            Assert.Equal(options.ClientId.ToString("D"), claims.RootElement.GetProperty("sub").GetString());
            Assert.Equal(tokenEndpoint, claims.RootElement.GetProperty("aud").GetString());
            var expiry = claims.RootElement.GetProperty("exp");
            long assertionExpiry = 0;
            Assert.True(expiry.ValueKind == JsonValueKind.Number && expiry.TryGetInt64(out assertionExpiry) ||
                expiry.ValueKind == JsonValueKind.String && long.TryParse(expiry.GetString(),
                    System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out assertionExpiry));
            Assert.True(assertionExpiry > DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            using var publicKey = certificate.GetRSAPublicKey();
            Assert.True(publicKey!.VerifyData(Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]), Decode(parts[2]),
                HashAlgorithmName.SHA256, algorithm == "PS256" ? RSASignaturePadding.Pss : RSASignaturePadding.Pkcs1));
            TokenCalls++;
            return Json(new { token_type = "Bearer", expires_in = 3600, ext_expires_in = 3600, access_token = "synthetic-MSAL-issued-token" });
        }
        private static byte[] Decode(string value)
        { var padded = value.Replace('-', '+').Replace('_', '/'); return Convert.FromBase64String(padded.PadRight((padded.Length + 3) / 4 * 4, '=')); }
        private static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK)
            { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
    }
}