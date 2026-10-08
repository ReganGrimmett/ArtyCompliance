using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Arty.Application.Deployment;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Options;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationProductionEvidenceStorageOptions
{
    public bool Enabled { get; set; }
    public string HostedAdapterBaseUri { get; set; } = string.Empty;
    public string HostedAdapterCredentialReference { get; set; } = string.Empty;
    public string[] HostedAllowedObjectHosts { get; set; } = [];
    public string HostedRootPrefix { get; set; } = "organizations";
    public string BackupPolicyReference { get; set; } = string.Empty;

    public bool IsValid()
    {
        if (!Enabled) return true;
        if (!ValidReference(BackupPolicyReference)) return false;
        var hasHostedConfiguration = !string.IsNullOrWhiteSpace(HostedAdapterBaseUri) ||
            !string.IsNullOrWhiteSpace(HostedAdapterCredentialReference) || HostedAllowedObjectHosts is { Length: > 0 };
        return !hasHostedConfiguration || HasValidHostedProfile();
    }

    internal bool HasValidHostedProfile()
    {
        try
        {
            _ = Step182DeploymentRules.RequireAdapterBaseUri(HostedAdapterBaseUri);
            _ = Step182DeploymentRules.RequireSecretReference(HostedAdapterCredentialReference);
            _ = Step182DeploymentRules.NormalizeAllowedObjectHosts(HostedAllowedObjectHosts);
            _ = Step182DeploymentRules.RequireRootPrefix(HostedRootPrefix);
            return ValidReference(BackupPolicyReference);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    internal static bool ValidReference(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 256 &&
        !value.Any(character => char.IsControl(character) || char.IsWhiteSpace(character));
}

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
    public ArtimationProductionEvidenceStorageOptions EvidenceStorage { get; set; } = new();

    public bool IsValid()
    {
        if (!Enabled || !TryHttpsBase(ControlPlaneBaseUri, out _) ||
            !TryHttpsRoot(ApiBaseUri, out _) ||
            !ValidText(Region, 100) || !ValidText(ReleaseVersion, 100) ||
            ReleaseSha256.Length != 64 || ReleaseSha256 != ReleaseSha256.ToLowerInvariant() ||
            ReleaseSha256.Any(value => !char.IsAsciiHexDigit(value)) ||
            !ValidScope(ManagedIdentityScope) || EvidenceStorage is null || !EvidenceStorage.IsValid() ||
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

public sealed record ArtimationProductionStorageCommand(
    Guid BindingId,
    Guid DataAuthorityInstanceId,
    long DataAuthorityEpoch,
    string BindingKey,
    string BindingKind,
    string ProviderKind,
    string AdapterBaseUri,
    string CredentialReference,
    IReadOnlyList<string> AllowedObjectHosts,
    string RootPrefix,
    string DefenderWorkspaceId,
    string StorageResourceId,
    string BlobContainerUri,
    string LogAnalyticsEndpoint,
    string BackupPolicyReference);

public sealed record ArtimationProductionRecoveryReceipt(
    Guid RecoveryDrillId,
    string VerificationChallenge,
    string BackupPolicyReference,
    Guid DataAuthorityInstanceId,
    long DataAuthorityEpoch,
    string MetadataSnapshotSha256,
    string ObjectManifestSha256,
    string RestoredObjectSha256,
    string AuditReconstructionSha256,
    long MetadataRecordCount,
    long ObjectCount,
    long AuditEventCount,
    bool HistoricalVersionAccessVerified,
    bool TargetIsolationVerified,
    DateTimeOffset CompletedAtUtc);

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
    string ApiBaseUri,
    ArtimationProductionStorageCommand? Storage = null,
    string? VerificationChallenge = null);

public sealed record ArtimationProductionInfrastructureResult(
    Guid TargetOrganizationId,
    Guid DeploymentId,
    string State,
    string RequestSha256,
    string ReceiptSha256,
    bool WarmStandbyReady,
    bool AuthenticatedSessionTeardownRequired,
    bool ConfigurationVerified,
    string? StorageBindingSha256 = null,
    bool StorageReady = false,
    bool DefenderResultDeliveryReady = false,
    bool BackupPolicyReady = false,
    ArtimationProductionRecoveryReceipt? Recovery = null);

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

    internal static string StorageSha256(ArtimationProductionStorageCommand command) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(command, Json)));

    internal static string RecoverySha256(ArtimationProductionRecoveryReceipt receipt) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(receipt, Json)));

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
            command.Browser != (command.BrowserRunnerInstances >= 2) ||
            command.PowerShell != (command.PowerShellRunnerInstances >= 1) ||
            command.EvidenceStorage != (command.Storage is not null) ||
            command.Storage is not null && !ValidStorage(command.Storage) ||
            (verification ? !ValidSha256(command.VerificationChallenge) : command.VerificationChallenge is not null))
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
            if (!response.IsSuccessStatusCode) throw Unavailable("production_control_plane_rejected");

            var result = await ReadReceiptAsync(response.Content, cancellationToken);
            var allowedState = verification ? result.State == "Active" : result.State == "Initializing";
            var storageHash = command.Storage is null ? null : StorageSha256(command.Storage);
            var storageReceiptValid = command.Storage is null
                ? result.StorageBindingSha256 is null && !result.StorageReady && !result.DefenderResultDeliveryReady && !result.BackupPolicyReady
                : result.StorageBindingSha256 == storageHash && result.StorageReady && result.DefenderResultDeliveryReady && result.BackupPolicyReady;
            var recoveryReceiptValid = verification && command.Storage is not null
                ? ValidRecovery(result.Recovery, command.Storage, command.VerificationChallenge!)
                : result.Recovery is null;
            if (result.TargetOrganizationId != command.TargetOrganizationId || result.DeploymentId != command.DeploymentId ||
                result.RequestSha256 != requestSha256 || string.IsNullOrEmpty(result.ReceiptSha256) || result.ReceiptSha256.Length != 64 ||
                result.ReceiptSha256 != result.ReceiptSha256.ToLowerInvariant() || result.ReceiptSha256.Any(value => !char.IsAsciiHexDigit(value)) ||
                !allowedState || !result.WarmStandbyReady || !result.AuthenticatedSessionTeardownRequired ||
                result.ConfigurationVerified != verification || !storageReceiptValid || !recoveryReceiptValid)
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

    private static bool ValidStorage(ArtimationProductionStorageCommand value)
    {
        try
        {
            if (value.BindingId == Guid.Empty || value.DataAuthorityInstanceId == Guid.Empty || value.DataAuthorityEpoch <= 0 || !ValidBindingKey(value.BindingKey) ||
                value.BindingKind is not (OrganizationStorageBindingKinds.Hosted or OrganizationStorageBindingKinds.BringYourOwn or OrganizationStorageBindingKinds.SelfHosted) ||
                value.ProviderKind != ArtifactStorageProviderKinds.RemoteAdapter ||
                !Guid.TryParse(value.DefenderWorkspaceId, out var workspace) || workspace == Guid.Empty ||
                string.IsNullOrWhiteSpace(value.StorageResourceId) || !value.StorageResourceId.StartsWith("/subscriptions/", StringComparison.OrdinalIgnoreCase) ||
                value.StorageResourceId.Any(character => char.IsControl(character) || character is '\'' or '"') ||
                !Uri.TryCreate(value.BlobContainerUri, UriKind.Absolute, out var container) || container.Scheme != Uri.UriSchemeHttps || container.UserInfo.Length != 0 || container.Query.Length != 0 || container.Fragment.Length != 0 || container.Segments.Length != 2 || container.Segments[1] == "/" ||
                !Uri.TryCreate(value.LogAnalyticsEndpoint, UriKind.Absolute, out var logs) || logs != new Uri("https://api.loganalytics.azure.com/") ||
                !ArtimationProductionEvidenceStorageOptions.ValidReference(value.BackupPolicyReference)) return false;
            _ = Step182DeploymentRules.RequireAdapterBaseUri(value.AdapterBaseUri);
            _ = Step182DeploymentRules.RequireSecretReference(value.CredentialReference);
            var hosts = Step182DeploymentRules.NormalizeAllowedObjectHosts(value.AllowedObjectHosts);
            _ = Step182DeploymentRules.RequireRootPrefix(value.RootPrefix);
            return hosts.Contains(container.Host, StringComparer.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool ValidBindingKey(string value)
    {
        if (value == "default") return true;
        try { return Step182DeploymentRules.RequireBindingKey(value) == value; }
        catch (ArgumentException) { return false; }
    }

    private static bool ValidRecovery(ArtimationProductionRecoveryReceipt? value, ArtimationProductionStorageCommand storage, string challenge)
    {
        if (value is null || value.RecoveryDrillId == Guid.Empty || value.VerificationChallenge != challenge ||
            value.BackupPolicyReference != storage.BackupPolicyReference || value.DataAuthorityInstanceId != storage.DataAuthorityInstanceId ||
            value.DataAuthorityEpoch != storage.DataAuthorityEpoch || !ValidSha256(value.MetadataSnapshotSha256) ||
            !ValidSha256(value.ObjectManifestSha256) || !ValidSha256(value.RestoredObjectSha256) ||
            !ValidSha256(value.AuditReconstructionSha256) || value.MetadataRecordCount <= 0 || value.ObjectCount <= 0 ||
            value.AuditEventCount <= 0 || !value.HistoricalVersionAccessVerified || !value.TargetIsolationVerified)
            return false;
        var now = DateTimeOffset.UtcNow;
        return value.CompletedAtUtc >= now.AddMinutes(-15) && value.CompletedAtUtc <= now.AddMinutes(5);
    }

    private static bool ValidSha256(string? value) => value is { Length: 64 } &&
        value == value.ToLowerInvariant() && value.All(char.IsAsciiHexDigit);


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
