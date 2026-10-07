using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Options;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationProductionInfrastructureOptions
{
    public bool Enabled { get; set; }
    public string ControlPlaneBaseUri { get; set; } = string.Empty;
    public string ManagedIdentityScope { get; set; } = string.Empty;
    public string? ManagedIdentityClientId { get; set; }
    public string CloudEnvironment { get; set; } = "Commercial";
    public string Region { get; set; } = string.Empty;
    public string ReleaseVersion { get; set; } = string.Empty;
    public string ReleaseSha256 { get; set; } = string.Empty;
    public string ApiBaseUri { get; set; } = string.Empty;

    public bool IsValid()
    {
        if (!Enabled || !TryHttpsBase(ControlPlaneBaseUri, out _) ||
            !TryHttpsRoot(ApiBaseUri, out _) ||
            !ValidText(Region, 100) || !ValidText(ReleaseVersion, 100) ||
            ReleaseSha256.Length != 64 || ReleaseSha256 != ReleaseSha256.ToLowerInvariant() ||
            ReleaseSha256.Any(value => !char.IsAsciiHexDigit(value)) ||
            !ValidScope(ManagedIdentityScope) ||
            CloudEnvironment is not ("Commercial" or "USGovernment" or "China"))
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(ManagedIdentityClientId) ||
            Guid.TryParse(ManagedIdentityClientId, out var clientId) && clientId != Guid.Empty;
    }

    internal Uri RequireControlPlaneUri() => IsValid()
        ? new Uri(ControlPlaneBaseUri.TrimEnd('/') + "/", UriKind.Absolute)
        : throw new InvalidOperationException("The ARTY production infrastructure control-plane profile is invalid.");

    internal static string ExpectedIssuer(string cloudEnvironment, Guid directoryTenantId) => cloudEnvironment switch
    {
        "Commercial" => $"https://login.microsoftonline.com/{directoryTenantId:D}/v2.0",
        "USGovernment" => $"https://login.microsoftonline.us/{directoryTenantId:D}/v2.0",
        "China" => $"https://login.chinacloudapi.cn/{directoryTenantId:D}/v2.0",
        _ => string.Empty
    };

    private static bool TryHttpsBase(string value, out Uri? uri) =>
        Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 &&
        uri.AbsolutePath.EndsWith("/", StringComparison.Ordinal);

    private static bool TryHttpsRoot(string value, out Uri? uri) =>
        Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 &&
        uri.AbsolutePath == "/";

    private static bool ValidScope(string value) => ValidText(value, 500) && value.EndsWith("/.default", StringComparison.Ordinal) &&
        (value.StartsWith("api://", StringComparison.OrdinalIgnoreCase) || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

    private static bool ValidText(string value, int maximum) => !string.IsNullOrWhiteSpace(value) &&
        value.Length <= maximum && !value.Any(character => char.IsControl(character) || char.IsWhiteSpace(character));
}

public sealed record ArtimationProductionInfrastructureCommand(
    Guid TargetOrganizationId,
    Guid DeploymentId,
    Guid DirectoryTenantId,
    string CloudEnvironment,
    string Region,
    bool Browser,
    bool PowerShell,
    int BrowserRunnerInstances,
    int PowerShellRunnerInstances,
    bool EvidenceStorage,
    string ReleaseVersion,
    string ReleaseSha256,
    string ApiBaseUri);

public sealed record ArtimationProductionInfrastructureResult(
    Guid TargetOrganizationId,
    Guid DeploymentId,
    string State,
    string RequestSha256,
    string ReceiptSha256,
    bool WarmStandbyReady,
    bool AuthenticatedSessionTeardownRequired,
    bool ConfigurationVerified);

public interface IArtimationProductionInfrastructureControlPlane
{
    ArtimationInfrastructureRequirement Readiness { get; }
    Task<ArtimationProductionInfrastructureResult> DeployAsync(ArtimationProductionInfrastructureCommand command, CancellationToken cancellationToken);
    Task<ArtimationProductionInfrastructureResult> VerifyAsync(ArtimationProductionInfrastructureCommand command, CancellationToken cancellationToken);
}

public interface IArtimationProductionControlPlaneTokenProvider
{
    Task<AccessToken> GetAsync(ArtimationProductionInfrastructureOptions options, CancellationToken cancellationToken);
}

public sealed class ArtimationProductionControlPlaneTokenProvider : IArtimationProductionControlPlaneTokenProvider
{
    public async Task<AccessToken> GetAsync(ArtimationProductionInfrastructureOptions options, CancellationToken cancellationToken)
    {
        var identity = string.IsNullOrWhiteSpace(options.ManagedIdentityClientId)
            ? ManagedIdentityId.SystemAssigned
            : ManagedIdentityId.FromUserAssignedClientId(options.ManagedIdentityClientId);
        var credential = new ManagedIdentityCredential(identity);
        return await credential.GetTokenAsync(new TokenRequestContext([options.ManagedIdentityScope]), cancellationToken);
    }
}
public sealed class ArtimationProductionInfrastructureControlPlane(
    IOptions<ArtimationInfrastructureOptions> configured,
    IHttpClientFactory clients,
    IArtimationProductionControlPlaneTokenProvider tokens) : IArtimationProductionInfrastructureControlPlane
{
    public const string HttpClientName = "ArtimationProductionInfrastructureControlPlane";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private ArtimationProductionInfrastructureOptions Options => configured.Value.Production;

    public ArtimationInfrastructureRequirement Readiness => Options.IsValid()
        ? new("Production control plane", "READY", "Managed-identity deployment adapter, immutable runner release and target region are configured by the ARTY host.")
        : new("Production control plane", "BLOCKED", "The ARTY host must configure an approved managed-identity control plane, immutable runner release, region and fixed HTTPS API address.");

    public Task<ArtimationProductionInfrastructureResult> DeployAsync(ArtimationProductionInfrastructureCommand command, CancellationToken cancellationToken) =>
        SendAsync("deployments", command, false, cancellationToken);

    public Task<ArtimationProductionInfrastructureResult> VerifyAsync(ArtimationProductionInfrastructureCommand command, CancellationToken cancellationToken) =>
        SendAsync($"deployments/{command.DeploymentId:D}/verify", command, true, cancellationToken);

    private async Task<ArtimationProductionInfrastructureResult> SendAsync(
        string relativePath,
        ArtimationProductionInfrastructureCommand command,
        bool verification,
        CancellationToken cancellationToken)
    {
        if (!Options.IsValid() || command.TargetOrganizationId == Guid.Empty || command.DeploymentId == Guid.Empty ||
            command.DirectoryTenantId == Guid.Empty || command.CloudEnvironment != Options.CloudEnvironment ||
            command.Region != Options.Region || command.ReleaseVersion != Options.ReleaseVersion ||
            command.ReleaseSha256 != Options.ReleaseSha256 || command.ApiBaseUri != Options.ApiBaseUri ||
            command.BrowserRunnerInstances is < 0 or > 10 || command.PowerShellRunnerInstances is < 0 or > 10 ||
            command.Browser && command.BrowserRunnerInstances < 2 || command.PowerShell && command.PowerShellRunnerInstances < 1)
        {
            throw new ArtimationRunnerWorkloadException(409, "artimation.deployment.production_request_invalid", "The production deployment request does not match the approved ARTY host profile.");
        }

        var requestBytes = JsonSerializer.SerializeToUtf8Bytes(command, Json);
        var requestSha256 = Convert.ToHexStringLower(SHA256.HashData(requestBytes));
        var envelope = new { command, requestSha256 };
        AccessToken token;
        try
        {
            token = await tokens.GetAsync(Options, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is AuthenticationFailedException or CredentialUnavailableException)
        {
            throw Unavailable("production_identity_unavailable");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Options.RequireControlPlaneUri(), relativePath))
        {
            Content = JsonContent.Create(envelope, options: Json)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        request.Headers.Add("X-Arty-Target-Organization", command.TargetOrganizationId.ToString("D"));
        request.Headers.Add("X-Arty-Deployment-Id", command.DeploymentId.ToString("D"));
        request.Headers.Add("X-Arty-Request-Sha256", requestSha256);

        try
        {
            using var response = await clients.CreateClient(HttpClientName).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw Unavailable("production_control_plane_rejected");
            }

            var result = await ReadReceiptAsync(response.Content, cancellationToken);
            var allowedState = verification ? result.State == "Active" : result.State == "Initializing";
            if (result.TargetOrganizationId != command.TargetOrganizationId || result.DeploymentId != command.DeploymentId ||
                result.RequestSha256 != requestSha256 || result.ReceiptSha256.Length != 64 ||
                result.ReceiptSha256 != result.ReceiptSha256.ToLowerInvariant() || result.ReceiptSha256.Any(value => !char.IsAsciiHexDigit(value)) ||
                !allowedState || !result.WarmStandbyReady || !result.AuthenticatedSessionTeardownRequired ||
                result.ConfigurationVerified != verification)
            {
                throw Unavailable("production_receipt_invalid");
            }

            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (ArtimationRunnerWorkloadException)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or NotSupportedException or OperationCanceledException)
        {
            throw Unavailable("production_control_plane_unavailable");
        }
    }

    private static async Task<ArtimationProductionInfrastructureResult> ReadReceiptAsync(HttpContent content, CancellationToken cancellationToken)
    {
        const int maximumBytes = 65536;
        if (content.Headers.ContentLength is > maximumBytes) throw Unavailable("production_receipt_invalid");
        await using var source = await content.ReadAsStreamAsync(cancellationToken);
        using var bounded = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var read = await source.ReadAsync(buffer, cancellationToken);
            if (read == 0) break;
            if (bounded.Length + read > maximumBytes) throw Unavailable("production_receipt_invalid");
            bounded.Write(buffer, 0, read);
        }
        return JsonSerializer.Deserialize<ArtimationProductionInfrastructureResult>(bounded.ToArray(), Json)
            ?? throw Unavailable("production_receipt_invalid");
    }
    private static ArtimationRunnerWorkloadException Unavailable(string code) =>
        new(409, "artimation.deployment." + code, "The approved production deployment control plane could not establish a verified target-scoped receipt.");
}