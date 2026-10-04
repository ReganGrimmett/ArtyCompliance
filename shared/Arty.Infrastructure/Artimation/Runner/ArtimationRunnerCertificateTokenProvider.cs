using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Serialization;
using Microsoft.Identity.Client;

namespace Arty.Infrastructure.Artimation.Runner;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ArtimationRunnerCertificateOptions(Guid ClientId, Guid TenantId, string AuthorityHost,
    string ApiResourceId, string CertificateThumbprint, string CertificateSha256, string StoreLocation = "LocalMachine")
{
    public ArtimationRunnerCertificateOptions Validate()
    {
        if (ClientId == Guid.Empty || TenantId == Guid.Empty ||
            AuthorityHost is not ("login.microsoftonline.com" or "login.microsoftonline.us") ||
            !Uri.TryCreate(ApiResourceId, UriKind.Absolute, out var resource) ||
            resource.Scheme is not ("api" or "https") || !string.IsNullOrEmpty(resource.UserInfo) ||
            !string.IsNullOrEmpty(resource.Query) || !string.IsNullOrEmpty(resource.Fragment) ||
            ApiResourceId.Length > 2048 || ApiResourceId.EndsWith("/", StringComparison.Ordinal) ||
            ApiResourceId.EndsWith("/.default", StringComparison.Ordinal) ||
            resource.Scheme == "api" && (!Guid.TryParseExact(resource.Host, "D", out var api) || api == Guid.Empty || resource.AbsolutePath is not ("" or "/")) ||
            CertificateThumbprint is null || CertificateThumbprint.Length != 40 || !CertificateThumbprint.All(Uri.IsHexDigit) ||
            CertificateThumbprint != CertificateThumbprint.ToUpperInvariant() ||
            CertificateSha256 is null || CertificateSha256.Length != 64 || !CertificateSha256.All(Uri.IsHexDigit) ||
            CertificateSha256 != CertificateSha256.ToLowerInvariant() || StoreLocation is not ("CurrentUser" or "LocalMachine"))
            throw Error("certificate_configuration_invalid");
        return this;
    }
    internal string Authority => $"https://{AuthorityHost}/{TenantId:D}";
    internal string Scope => ApiResourceId + "/.default";
    internal static ArtimationRunnerHostException Error(string suffix) => new("artimation.runner.host." + suffix);
}

internal interface IArtimationRunnerCertificateSource
{
    // Each call owns its returned certificate. No file/password/credential creation or fallback.
    X509Certificate2 Open(ArtimationRunnerCertificateOptions options);
}
internal sealed class ArtimationRunnerWindowsCertificateSource : IArtimationRunnerCertificateSource
{
    public X509Certificate2 Open(ArtimationRunnerCertificateOptions options)
    {
        if (!OperatingSystem.IsWindows()) throw ArtimationRunnerCertificateOptions.Error("certificate_unavailable");
        using var store = new X509Store(StoreName.My, options.StoreLocation == "CurrentUser"
            ? System.Security.Cryptography.X509Certificates.StoreLocation.CurrentUser
            : System.Security.Cryptography.X509Certificates.StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var available = store.Certificates;
        var matches = available.Cast<X509Certificate2>().Where(value => value.Thumbprint == options.CertificateThumbprint).ToArray();
        try
        {
            if (matches.Length != 1) throw ArtimationRunnerCertificateOptions.Error("certificate_unavailable");
            return new X509Certificate2(matches[0]);
        }
        finally { foreach (var certificate in available) certificate.Dispose(); }
    }
}
internal interface IArtimationRunnerCertificateTokenAcquirer
{
    Task<ArtimationRunnerAccessToken> AcquireAsync(CancellationToken ct);
}
internal sealed class ArtimationRunnerMsalCertificateTokenAcquirer : IArtimationRunnerCertificateTokenAcquirer
{
    private readonly IConfidentialClientApplication _application;
    private readonly string[] _scopes;
    public ArtimationRunnerMsalCertificateTokenAcquirer(ArtimationRunnerCertificateOptions options, X509Certificate2 certificate,
        IMsalHttpClientFactory? testHttpClients = null)
    {
        var builder = ConfidentialClientApplicationBuilder.Create(options.ClientId.ToString("D"))
            .WithAuthority(options.Authority).WithCertificate(certificate);
        if (testHttpClients is not null) builder = builder.WithHttpClientFactory(testHttpClients);
        _application = builder.Build();
        _scopes = [options.Scope];
    }
    public async Task<ArtimationRunnerAccessToken> AcquireAsync(CancellationToken ct)
    {
        // MSAL's app cache is memory-only; there is no user/silent, static bearer or secret path.
        var result = await _application.AcquireTokenForClient(_scopes).ExecuteAsync(ct);
        return new(result.AccessToken, result.ExpiresOn.UtcDateTime);
    }
}

/// <summary>One approved certificate/client/tenant/resource, memory-only MSAL app cache. API verifies token authority.</summary>
public sealed class ArtimationRunnerCertificateTokenProvider : IArtimationRunnerAccessTokenProvider, IDisposable
{
    private readonly ArtimationRunnerCertificateOptions _options;
    private readonly IArtimationRunnerCertificateSource _source;
    private readonly TimeProvider _clock;
    private readonly Func<ArtimationRunnerCertificateOptions, X509Certificate2, IArtimationRunnerCertificateTokenAcquirer> _factory;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private X509Certificate2? _certificate;
    private IArtimationRunnerCertificateTokenAcquirer? _acquirer;
    private bool _disposed;
    public ArtimationRunnerCertificateTokenProvider(ArtimationRunnerCertificateOptions options)
        : this(options, new ArtimationRunnerWindowsCertificateSource(), TimeProvider.System,
            (configured, certificate) => new ArtimationRunnerMsalCertificateTokenAcquirer(configured, certificate)) { }
    internal ArtimationRunnerCertificateTokenProvider(ArtimationRunnerCertificateOptions options,
        IArtimationRunnerCertificateSource source, TimeProvider clock,
        Func<ArtimationRunnerCertificateOptions, X509Certificate2, IArtimationRunnerCertificateTokenAcquirer> factory)
    { _options = options.Validate(); _source = source; _clock = clock; _factory = factory; }
    public async Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_disposed) throw ArtimationRunnerCertificateOptions.Error("certificate_unavailable");
            using var current = _source.Open(_options);
            RequireCertificate(current);
            if (_acquirer is null)
            {
                _certificate = new X509Certificate2(current);
                _acquirer = _factory(_options, _certificate);
            }
            var token = await _acquirer.AcquireAsync(cancellationToken);
            // Check store presence/private-key access/time again after the await, even for a cached token.
            using var final = _source.Open(_options);
            RequireCertificate(final);
            if (token is null || string.IsNullOrEmpty(token.Value) || token.Value.Length > 16384 ||
                token.Value.Any(char.IsWhiteSpace) || token.Value.Any(char.IsControl) || token.ExpiresAtUtc.Kind != DateTimeKind.Utc ||
                token.ExpiresAtUtc <= _clock.GetUtcNow().UtcDateTime.AddSeconds(5))
                throw ArtimationRunnerCertificateOptions.Error("token_unavailable");
            return token;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (ArtimationRunnerHostException) { throw; }
        catch (Exception exception) when (exception is MsalException or CryptographicException or UnauthorizedAccessException or
            IOException or PlatformNotSupportedException or InvalidOperationException or ArgumentException)
        { throw ArtimationRunnerCertificateOptions.Error("certificate_token_unavailable"); }
        finally { _gate.Release(); }
    }
    private void RequireCertificate(X509Certificate2 certificate)
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        if (!certificate.HasPrivateKey || certificate.Thumbprint != _options.CertificateThumbprint ||
            Convert.ToHexString(SHA256.HashData(certificate.RawData)).ToLowerInvariant() != _options.CertificateSha256 ||
            certificate.NotBefore.ToUniversalTime() > now || certificate.NotAfter.ToUniversalTime() <= now.AddSeconds(5))
            throw ArtimationRunnerCertificateOptions.Error("certificate_unavailable");
        using var privateKey = certificate.GetRSAPrivateKey();
        using var publicKey = certificate.GetRSAPublicKey();
        if (privateKey is null || publicKey is null || privateKey.KeySize < 2048)
            throw ArtimationRunnerCertificateOptions.Error("certificate_unavailable");
        var challenge = RandomNumberGenerator.GetBytes(32);
        try
        {
            var signature = privateKey.SignData(challenge, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            if (!publicKey.VerifyData(challenge, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                throw ArtimationRunnerCertificateOptions.Error("certificate_unavailable");
        }
        finally { CryptographicOperations.ZeroMemory(challenge); }
    }
    public void Dispose()
    {
        _gate.Wait();
        try { _disposed = true; _certificate?.Dispose(); _certificate = null; _acquirer = null; }
        finally { _gate.Release(); }
    }
}