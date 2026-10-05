using System.Security.AccessControl;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Deployment;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace Arty.Api.Services.Storage;

public sealed class ArtyManagedStorageOptions
{
    public const string Section = "Arty:ManagedEvidenceStorage";
    public bool Enabled { get; set; }
    public string RootDirectory { get; set; } = string.Empty;
    public string PublicBaseUri { get; set; } = string.Empty;
    public long MaximumObjectBytes { get; set; } = 64L * 1024 * 1024;
    public bool IsValid() => !Enabled || (Path.IsPathFullyQualified(RootDirectory) &&
        Uri.TryCreate(PublicBaseUri, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
        uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.AbsolutePath == "/" &&
        MaximumObjectBytes is > 0 and <= 2147483648);
}

/// <summary>Canonical provider: binary IO never bypasses the Artifact admission, quota or evidence lifecycle.</summary>
public sealed partial class ArtyManagedArtifactObjectStorageBackend : IArtifactObjectStorageBackend
{
    public const string CapabilityHeader = "X-Arty-Storage-Capability";
    public const string TransferRoute = "/api/artifact-object-transfer";
    private readonly ArtyManagedStorageOptions options;
    private readonly IDataProtector protector;
    private readonly TimeProvider clock;
    private readonly string contentRoot;
    public string ProviderKind => ArtifactStorageProviderKinds.ArtyManaged;

    public ArtyManagedArtifactObjectStorageBackend(IOptions<ArtyManagedStorageOptions> options,
        IDataProtectionProvider protection, TimeProvider clock, IHostEnvironment environment)
    {
        this.options = options.Value;
        protector = protection.CreateProtector("ARTY.ManagedEvidence.Transfer.v1");
        this.clock = clock;
        contentRoot = Path.GetFullPath(environment.ContentRootPath);
    }
    public Task ValidateBindingAsync(ResolvedOrganizationStorageBinding binding, CancellationToken cancellationToken = default)
    { RequireBinding(binding, binding.OrganizationId); return Task.CompletedTask; }

    public async Task<ArtifactObjectStorageSession> BeginAsync(ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStorageSessionRequest request, CancellationToken cancellationToken = default)
    {
        var paths = Paths(binding, request.OrganizationId, request.StorageObjectKey);
        if (request.UploadSessionId == Guid.Empty || request.ExpectedBytes <= 0 || request.ExpectedBytes > options.MaximumObjectBytes ||
            !ArtimationGovernanceRules.IsSha256(request.ExpectedSha256) || request.ExpectedSha256 != request.ExpectedSha256.ToLowerInvariant() ||
            request.PartCount is < 1 or > 10000 || request.PartCount > request.ExpectedBytes) throw Denied();
        await using var held = await LockAsync(paths, cancellationToken);
        if (File.Exists(paths.Deleted)) throw Denied();
        var state = ReadState(paths);
        if (state is null)
        {
            state = new(request, "Uploading", []);
            WriteState(paths, state);
        }
        else if (state.Request != request || state.State == "Aborted") throw Denied();
        return new(SessionId(binding, request));
    }
    public async Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStoragePartRequest request, CancellationToken cancellationToken = default)
    {
        var paths = Paths(binding, request.OrganizationId, request.StorageObjectKey);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = RequireSession(binding, paths, request.UploadSessionId, request.ProviderSessionId);
        if (state.State != "Uploading" || request.PartNumber < 1 || request.PartNumber > state.Request.PartCount ||
            request.ExpectedBytes <= 0 || request.ExpectedBytes > Math.Min(state.Request.ExpectedBytes, 8L * 1024 * 1024)) throw Denied();
        var expires = clock.GetUtcNow().UtcDateTime.AddMinutes(2);
        if (request.MaximumExpiresAtUtc is DateTime maximum)
        {
            if (maximum.Kind != DateTimeKind.Utc || maximum <= clock.GetUtcNow().UtcDateTime) throw Denied();
            if (expires > maximum) expires = maximum;
        }
        var capability = new TransferCapability("Put", binding, request.StorageObjectKey, request.UploadSessionId,
            request.ProviderSessionId, request.PartNumber, request.ExpectedBytes, "", expires);
        return new(options.PublicBaseUri.TrimEnd('/') + TransferRoute, expires, Headers(capability));
    }
    public async Task<ArtifactStoredObjectInfo> CompleteAsync(ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStorageCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var paths = Paths(binding, request.OrganizationId, request.StorageObjectKey);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = RequireSession(binding, paths, request.UploadSessionId, request.ProviderSessionId);
        if (state.State == "Aborted" || request.Parts.Count != state.Request.PartCount || state.Parts.Length != state.Request.PartCount ||
            !request.Parts.OrderBy(value => value.PartNumber).SequenceEqual(state.Parts.OrderBy(value => value.PartNumber))) throw Denied();
        if (state.State == "Complete") return await VerifyObjectAsync(paths.Object, state.Request, cancellationToken);
        var pending = paths.Object + ".pending";
        try
        {
            using (var output = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                foreach (var part in state.Parts.OrderBy(value => value.PartNumber))
                {
                    var partPath = PartPath(paths, part.PartNumber);
                    await VerifyBytesAsync(partPath, part.Bytes, part.Sha256, cancellationToken);
                    using var input = new FileStream(partPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    await input.CopyToAsync(output, cancellationToken);
                }
                output.Flush(true);
            }
            await VerifyObjectAsync(pending, state.Request, cancellationToken);
            if (File.Exists(paths.Object)) await VerifyObjectAsync(paths.Object, state.Request, cancellationToken);
            else File.Move(pending, paths.Object, false);
            WriteState(paths, state with { State = "Complete" });
            CleanupParts(paths, state);
            return await VerifyObjectAsync(paths.Object, state.Request, cancellationToken);
        }
        finally { DeleteFile(pending); }
    }
    public async Task AbortAsync(ResolvedOrganizationStorageBinding binding, Guid organizationId, Guid uploadSessionId,
        string providerSessionId, string storageObjectKey, CancellationToken cancellationToken = default)
    {
        var paths = Paths(binding, organizationId, storageObjectKey);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = RequireSession(binding, paths, uploadSessionId, providerSessionId, allowDeleted: true);
        // Persist the fence before deleting staging data; completed immutable objects are removed only by exact Delete.
        WriteState(paths, state with { State = "Aborted" });
        CleanupParts(paths, state);
        DeleteFile(paths.Object + ".pending");
    }
    public async Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStorageDownloadRequest request, CancellationToken cancellationToken = default)
    {
        var paths = Paths(binding, request.OrganizationId, request.StorageObjectKey);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = ReadState(paths);
        if (state is null || state.State != "Complete" || File.Exists(paths.Deleted) || request.Lifetime <= TimeSpan.Zero ||
            request.Lifetime > TimeSpan.FromMinutes(5) || request.ExpectedBytes != state.Request.ExpectedBytes ||
            request.ExpectedSha256 != state.Request.ExpectedSha256 || !new[] { "image/png", "image/jpeg", "application/octet-stream", "application/pdf", "text/plain", "text/csv", "application/json" }.Contains(request.ContentType)) throw Denied();
        await VerifyObjectAsync(paths.Object, state.Request, cancellationToken);
        var expires = clock.GetUtcNow().UtcDateTime.Add(request.Lifetime);
        var capability = new TransferCapability("Get", binding, request.StorageObjectKey, state.Request.UploadSessionId,
            SessionId(binding, state.Request), 0, request.ExpectedBytes, request.ExpectedSha256, expires) { ContentType = request.ContentType };
        return new(options.PublicBaseUri.TrimEnd('/') + TransferRoute, expires, Headers(capability));
    }
    public async Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ResolvedOrganizationStorageBinding binding,
        ArtifactObjectStorageDeleteRequest request, CancellationToken cancellationToken = default)
    {
        var paths = Paths(binding, request.OrganizationId, request.StorageObjectKey);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = ReadState(paths);
        if (state is null || state.Request.ExpectedBytes != request.ExpectedBytes || state.Request.ExpectedSha256 != request.ExpectedSha256) throw Denied();
        var exists = File.Exists(paths.Object);
        if (exists) await VerifyObjectAsync(paths.Object, state.Request, cancellationToken);
        // Durable deletion prevents old PUT/download/Begin/Complete capabilities from resurrecting an object.
        using (var tombstone = new FileStream(paths.Deleted, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None)) tombstone.Flush(true);
        DeleteFile(paths.Object); CleanupParts(paths, state); DeleteFile(paths.Object + ".pending");
        return new(request.StorageObjectKey, exists);
    }
    public async Task<string> ReceivePartAsync(string token, Stream body, long? contentLength, CancellationToken cancellationToken)
    {
        var capability = Decode(token, "Put");
        if (contentLength != capability.Bytes) throw Denied();
        var paths = Paths(capability.Binding, capability.Binding.OrganizationId, capability.Key);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = RequireSession(capability.Binding, paths, capability.Upload, capability.Session);
        if (state.State != "Uploading" || capability.Part < 1 || capability.Part > state.Request.PartCount) throw Denied();
        var partPath = PartPath(paths, capability.Part);
        var pending = partPath + ".pending";
        try
        {
            using (var file = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var buffer = new byte[65536]; long bytes = 0;
                while (true)
                {
                    var count = await body.ReadAsync(buffer, cancellationToken);
                    if (count == 0) break;
                    bytes += count; if (bytes > capability.Bytes) throw Denied();
                    await file.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
                }
                if (bytes != capability.Bytes) throw Denied();
                file.Flush(true);
            }
            var hash = await HashAsync(pending, cancellationToken);
            var part = new ArtifactObjectStorageCompletedPart(capability.Part, capability.Bytes, hash, '"' + hash + '"');
            var prior = state.Parts.SingleOrDefault(value => value.PartNumber == capability.Part);
            if (prior is not null && prior != part) throw Denied();
            if (File.Exists(partPath)) await VerifyBytesAsync(partPath, capability.Bytes, hash, cancellationToken);
            else File.Move(pending, partPath, false);
            var parts = state.Parts.Where(value => value.PartNumber != capability.Part).Append(part).ToArray();
            if (parts.Sum(value => value.Bytes) > state.Request.ExpectedBytes) throw Denied();
            WriteState(paths, state with { Parts = parts });
            return part.ProviderETag;
        }
        finally { DeleteFile(pending); }
    }
    public async Task<ManagedEvidenceRead> OpenDownloadAsync(string token, CancellationToken cancellationToken)
    {
        var capability = Decode(token, "Get");
        var paths = Paths(capability.Binding, capability.Binding.OrganizationId, capability.Key);
        await using var held = await LockAsync(paths, cancellationToken);
        var state = RequireSession(capability.Binding, paths, capability.Upload, capability.Session);
        if (state.State != "Complete" || state.Request.ExpectedBytes != capability.Bytes || state.Request.ExpectedSha256 != capability.Hash) throw Denied();
        await VerifyObjectAsync(paths.Object, state.Request, cancellationToken);
        // No write sharing: a verified stream cannot be changed between hash verification and delivery.
        return new(new FileStream(paths.Object, FileMode.Open, FileAccess.Read, FileShare.Read), capability.ContentType);
    }
    private TransferCapability Decode(string token, string operation)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(token) || token.Length > 16384) throw Denied();
            var value = JsonSerializer.Deserialize<TransferCapability>(protector.Unprotect(token)) ?? throw Denied();
            if (value.Operation != operation || value.Expires.Kind != DateTimeKind.Utc || value.Expires <= clock.GetUtcNow().UtcDateTime ||
                value.Expires > clock.GetUtcNow().UtcDateTime.AddMinutes(5)) throw Denied();
            RequireBinding(value.Binding, value.Binding.OrganizationId);
            return value;
        }
        catch (Exception error) when (error is CryptographicException or JsonException or ArgumentException) { throw Denied(); }
    }
    private IReadOnlyDictionary<string, string> Headers(TransferCapability value) =>
        new Dictionary<string, string> { [CapabilityHeader] = protector.Protect(JsonSerializer.Serialize(value)) };
    private static string SessionId(ResolvedOrganizationStorageBinding binding, ArtifactObjectStorageSessionRequest request) =>
        HashText(ArtimationFingerprint.ComputeObject(binding) + ":" + JsonSerializer.Serialize(request));
    private static string HashText(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static async Task<string> HashAsync(string path, CancellationToken ct)
    {
        RequireOrdinary(path);
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct));
    }
    private static async Task VerifyBytesAsync(string path, long size, string hash, CancellationToken ct)
    { if (!File.Exists(path) || new FileInfo(path).Length != size || await HashAsync(path, ct) != hash) throw Denied(); }
    private static async Task<ArtifactStoredObjectInfo> VerifyObjectAsync(string path, ArtifactObjectStorageSessionRequest request, CancellationToken ct)
    {
        await VerifyBytesAsync(path, request.ExpectedBytes, request.ExpectedSha256, ct);
        return new(request.StorageObjectKey, request.ExpectedBytes, request.ExpectedSha256) { ObjectVersion = request.UploadSessionId.ToString("N") };
    }
    private SessionState RequireSession(ResolvedOrganizationStorageBinding binding, ObjectPaths paths, Guid upload, string session, bool allowDeleted = false)
    {
        var state = ReadState(paths) ?? throw Denied();
        if ((!allowDeleted && File.Exists(paths.Deleted)) || state.Request.UploadSessionId != upload || session != SessionId(binding, state.Request)) throw Denied();
        return state;
    }
    private static SessionState? ReadState(ObjectPaths paths)
    {
        RequireOrdinary(paths.State);
        if (!File.Exists(paths.State)) return null;
        if (new FileInfo(paths.State).Length > 4 * 1024 * 1024) throw Denied();
        try { return JsonSerializer.Deserialize<SessionState>(File.ReadAllText(paths.State)) ?? throw Denied(); }
        catch (JsonException) { throw Denied(); }
    }
    private static void WriteState(ObjectPaths paths, SessionState state)
    {
        var pending = paths.State + ".pending";
        RequireOrdinary(pending); RequireOrdinary(paths.State);
        using (var file = new FileStream(pending, FileMode.Create, FileAccess.Write, FileShare.None))
        { JsonSerializer.Serialize(file, state); file.Flush(true); }
        File.Move(pending, paths.State, true);
    }
    private static string PartPath(ObjectPaths paths, int number)
    { var path = paths.Object + ".part-" + number.ToString(System.Globalization.CultureInfo.InvariantCulture); RequireOrdinary(path); RequireOrdinary(path + ".pending"); return path; }
    private static void CleanupParts(ObjectPaths paths, SessionState state)
    { for (var number = 1; number <= state.Request.PartCount; number++) { DeleteFile(PartPath(paths, number)); DeleteFile(PartPath(paths, number) + ".pending"); } }
    private static void DeleteFile(string path) { RequireOrdinary(path); File.Delete(path); }
    private void RequireBinding(ResolvedOrganizationStorageBinding binding, Guid organization)
    {
        if (!options.Enabled || !options.IsValid() || binding.Id == Guid.Empty || organization == Guid.Empty || binding.OrganizationId != organization ||
            binding.ProviderKind != ProviderKind || binding.BindingKind != OrganizationStorageBindingKinds.Hosted ||
            binding.State != OrganizationStorageBindingStates.Validated || binding.CredentialReference is not null ||
            binding.AdapterBaseUri != options.PublicBaseUri || !binding.AllowedObjectHosts.SequenceEqual(new[] { new Uri(options.PublicBaseUri).Host })) throw Denied();
        var root = Path.GetFullPath(options.RootDirectory).TrimEnd(Path.DirectorySeparatorChar);
        if (root.Equals(contentRoot, StringComparison.OrdinalIgnoreCase) || root.StartsWith(contentRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(root)) throw Denied();
        RequireDirectory(root); RequirePrivateRoot(root);
    }
    private ObjectPaths Paths(ResolvedOrganizationStorageBinding binding, Guid organization, string key)
    {
        RequireBinding(binding, organization);
        if (string.IsNullOrWhiteSpace(key) || key.Length > 2048 || key.Contains('\\') || key.Any(char.IsControl) ||
            key.Split('/').Any(value => value.Length == 0 || value is "." or ".." || value.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_' and not '.'))) throw Denied();
        var directory = Path.Combine(Path.GetFullPath(options.RootDirectory), organization.ToString("N"), binding.Id.ToString("N"));
        RequireDirectory(Path.GetDirectoryName(directory)!); RequireDirectory(directory);
        Directory.CreateDirectory(directory); RequireDirectory(directory);
        var stem = Path.Combine(directory, HashText(key));
        var paths = new ObjectPaths(stem + ".blob", stem + ".json", stem + ".lock", stem + ".deleted");
        foreach (var path in new[] { paths.Object, paths.State, paths.Lock, paths.Deleted, paths.Object + ".pending", paths.State + ".pending" }) RequireOrdinary(path);
        return paths;
    }
    private static void RequireDirectory(string path)
    {
        for (var current = new DirectoryInfo(path); current is not null; current = current.Parent)
            if (current.LinkTarget is not null || current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0) throw Denied();
    }
    private static void RequireOrdinary(string path)
    {
        if (new FileInfo(path).LinkTarget is not null || (File.Exists(path) || Directory.Exists(path)) && ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 || Directory.Exists(path))) throw Denied();
    }
    private static async Task<FileStream> LockAsync(ObjectPaths paths, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (true)
        {
            ct.ThrowIfCancellationRequested(); RequireOrdinary(paths.Lock);
            try { return new FileStream(paths.Lock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (DateTime.UtcNow < deadline) { await Task.Delay(25, ct); }
        }
    }
    public async Task RequireRegisteredTransferAsync(string token, string operation, OrganizationStorageBindingResolver resolver, CancellationToken ct)
    {
        var capability = Decode(token, operation);
        var current = await resolver.ResolveRegisteredAsync(capability.Binding.OrganizationId, capability.Binding.Id, ct);
        if (ArtimationFingerprint.ComputeObject(current) != ArtimationFingerprint.ComputeObject(capability.Binding)) throw Denied();
    }
    private static void RequirePrivateRoot(string root)
    {
        if (OperatingSystem.IsWindows()) RequirePrivateAcl(new DirectoryInfo(root).GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner));
        else if ((File.GetUnixFileMode(root) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
            UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0) throw Denied();
    }
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void RequirePrivateAcl(FileSystemSecurity security)
    {
        using var identity = WindowsIdentity.GetCurrent();
        var allowed = new[] { identity.User?.Value, new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null).Value,
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Value };
        if (security.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner || !allowed.Contains(owner.Value)) throw Denied();
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
            if (rule.AccessControlType == AccessControlType.Allow && !allowed.Contains(rule.IdentityReference.Value)) throw Denied();
    }
    private static ArtifactObjectStorageUnavailableException Denied() => new("ARTY-managed evidence storage operation is unavailable or does not match its immutable admission.");
    private sealed record ObjectPaths(string Object, string State, string Lock, string Deleted);
    private sealed record SessionState(ArtifactObjectStorageSessionRequest Request, string State, ArtifactObjectStorageCompletedPart[] Parts);
    private sealed record TransferCapability(string Operation, ResolvedOrganizationStorageBinding Binding, string Key,
        Guid Upload, string Session, int Part, long Bytes, string Hash, DateTime Expires)
    { public string ContentType { get; init; } = "application/octet-stream"; }
    public sealed record ManagedEvidenceRead(Stream Content, string ContentType);
}