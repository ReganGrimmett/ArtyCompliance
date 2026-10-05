using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Deployment;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Arty.Api.Tests.Step182;

public sealed partial class ArtyManagedEvidenceStorageTests
{
    [Fact]
    public async Task Real_binary_roundtrip_is_verified_immutable_and_survives_reopened_provider()
    {
        using var f = new Fixture(); var receipt = await f.UploadAsync();
        var reopened = f.Reopen();
        var repeated = await reopened.CompleteAsync(f.Binding, f.Completion(receipt));
        Assert.Equal(f.Hash, repeated.Sha256); Assert.Equal(f.Upload.ToString("N"), repeated.ObjectVersion);
        var auth = await reopened.AuthorizeDownloadAsync(f.Binding, f.Download());
        Assert.Empty(new Uri(auth.DownloadUri).Query); Assert.Contains(ArtyManagedArtifactObjectStorageBackend.CapabilityHeader, auth.RequiredHeaders);
        var read = await reopened.OpenDownloadAsync(auth.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader], default);
        await using var content = read.Content;
        using var bytes = new MemoryStream(); await content.CopyToAsync(bytes);
        Assert.Equal(f.Bytes, bytes.ToArray()); Assert.Equal("image/png", read.ContentType);
        Assert.Equal(f.Session!.ProviderSessionId, (await reopened.BeginAsync(f.Binding, f.Request())).ProviderSessionId);
    }
    [Fact]
    public async Task Part_retry_returns_exact_ETag_and_changed_bytes_cannot_replace_original()
    {
        using var f = new Fixture(); var receipt = await f.UploadAsync(complete: false);
        Assert.Equal(receipt.ProviderETag, await f.PutAsync(f.Bytes));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.PutAsync(new byte[] { 7, 8, 9 }));
        var result = await f.Backend.CompleteAsync(f.Binding, f.Completion(receipt)); Assert.Equal(f.Hash, result.Sha256);
    }
    [Fact]
    public async Task Wrong_final_hash_denies_commit_and_abort_cleans_staging()
    {
        using var f = new Fixture(); f.Hash = new string('0', 64);
        var receipt = await f.UploadAsync(complete: false);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.CompleteAsync(f.Binding, f.Completion(receipt)));
        await f.AbortAsync(); Assert.Empty(Directory.EnumerateFiles(f.Root, "*.blob", SearchOption.AllDirectories));
        Assert.Empty(Directory.EnumerateFiles(f.Root, "*.part-*", SearchOption.AllDirectories));
    }
    [Fact]
    public async Task Abort_fences_already_issued_put_reopened_begin_and_completion()
    {
        using var f = new Fixture(); var receipt = await f.UploadAsync(complete: false);
        await f.AbortAsync(); await f.AbortAsync();
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.PutAsync(f.Bytes));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Reopen().BeginAsync(f.Binding, f.Request()));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.CompleteAsync(f.Binding, f.Completion(receipt)));
    }
    [Fact]
    public async Task Empty_session_abort_is_durable_without_parts()
    {
        using var f = new Fixture(); f.Session = await f.Backend.BeginAsync(f.Binding, f.Request()); await f.AbortAsync();
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Reopen().BeginAsync(f.Binding, f.Request()));
    }
    [Fact]
    public async Task Delete_is_idempotent_and_old_download_cannot_resurrect_object()
    {
        using var f = new Fixture(); await f.UploadAsync();
        var auth = await f.Backend.AuthorizeDownloadAsync(f.Binding, f.Download());
        var request = new ArtifactObjectStorageDeleteRequest(f.Target, f.Key, f.Bytes.Length, f.Hash);
        Assert.True((await f.Backend.DeleteAsync(f.Binding, request)).WasDeleted);
        Assert.False((await f.Backend.DeleteAsync(f.Binding, request)).WasDeleted);
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.OpenDownloadAsync(auth.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader], default));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request()));
    }
    [Fact]
    public async Task Exact_deadline_is_retained_and_expired_capability_is_denied()
    {
        using var f = new Fixture(); f.Session = await f.Backend.BeginAsync(f.Binding, f.Request());
        var deadline = f.Clock.GetUtcNow().UtcDateTime.AddSeconds(2);
        var auth = await f.Backend.AuthorizePartAsync(f.Binding, f.Part() with { MaximumExpiresAtUtc = deadline });
        Assert.Equal(deadline, auth.ExpiresAtUtc); f.Clock.Advance(TimeSpan.FromSeconds(3));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.ReceivePartAsync(auth.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader], new MemoryStream(f.Bytes), f.Bytes.Length, default));
    }
    [Fact]
    public async Task Cross_target_requests_wrong_binding_and_changed_admission_are_denied()
    {
        using var f = new Fixture(); await f.UploadAsync();
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request() with { OrganizationId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request() with { UploadSessionId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.AuthorizeDownloadAsync(f.Binding with { Id = Guid.NewGuid() }, f.Download()));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request() with { ExpectedSha256 = new string('0',64) }));
    }
    [Theory]
    [InlineData("../outside")]
    [InlineData("a/../outside")]
    [InlineData("C:\\temp\\outside")]
    [InlineData("a//b")]
    [InlineData("%2e%2e/file")]
    public async Task Caller_paths_and_encoded_traversal_are_rejected(string key)
    {
        using var f = new Fixture();
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request() with { StorageObjectKey = key }));
    }
    [Fact]
    public async Task Tampered_token_wrong_operation_and_wrong_transfer_size_are_denied()
    {
        using var f = new Fixture(); await f.UploadAsync();
        var auth = await f.Backend.AuthorizeDownloadAsync(f.Binding, f.Download());
        var token = auth.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader];
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.OpenDownloadAsync(token + "tampered", default));
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.ReceivePartAsync(token, new MemoryStream(f.Bytes), f.Bytes.Length, default));
        using var second = new Fixture(); second.Session = await second.Backend.BeginAsync(second.Binding, second.Request());
        var part = await second.Backend.AuthorizePartAsync(second.Binding, second.Part());
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => second.Backend.ReceivePartAsync(part.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader], new MemoryStream(second.Bytes), 999, default));
    }
    [Fact]
    public async Task Missing_metadata_and_corrupt_existing_binary_fail_closed()
    {
        using var f = new Fixture(); await f.UploadAsync();
        var blob = Directory.EnumerateFiles(f.Root, "*.blob", SearchOption.AllDirectories).Single();
        await File.WriteAllBytesAsync(blob, new byte[] { 5, 4, 3 });
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.AuthorizeDownloadAsync(f.Binding, f.Download()));
    }
    [Fact]
    public async Task Disabled_insecure_public_endpoint_source_root_and_foreign_host_are_denied()
    {
        using var f = new Fixture(); f.Options.Enabled = false;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request()));
        f.Options.Enabled = true; f.Options.PublicBaseUri = "http://localhost/";
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request()));
        f.Options.PublicBaseUri = "https://localhost:7058/"; f.Options.RootDirectory = f.Environment.ContentRootPath;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.BeginAsync(f.Binding, f.Request()));
        f.Options.RootDirectory = f.Root;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => f.Backend.ValidateBindingAsync(f.Binding with { AllowedObjectHosts = new[] { "other.example" } }));
    }
    [Fact]
    public async Task Independent_providers_serialize_concurrent_begin_and_completion()
    {
        using var f = new Fixture(); var sessions = await Task.WhenAll(f.Backend.BeginAsync(f.Binding, f.Request()), f.Reopen().BeginAsync(f.Binding, f.Request()));
        Assert.Equal(sessions[0], sessions[1]); f.Session = sessions[0];
        var receipt = await f.UploadAsync(complete: false);
        var complete = await Task.WhenAll(f.Backend.CompleteAsync(f.Binding, f.Completion(receipt)), f.Reopen().CompleteAsync(f.Binding, f.Completion(receipt)));
        Assert.Equal(complete[0], complete[1]); Assert.Single(Directory.EnumerateFiles(f.Root,"*.blob",SearchOption.AllDirectories));
    }
    private sealed class Fixture : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "arty-managed-" + Guid.NewGuid().ToString("N"));
        public Guid Target { get; } = Guid.NewGuid(); public Guid Upload { get; } = Guid.NewGuid();
        public byte[] Bytes { get; } = [1, 2, 3]; public string Hash { get; set; }
        public string Key => "quarantine/" + Target.ToString("N") + "/library/" + Upload.ToString("N");
        public ArtyManagedStorageOptions Options { get; } public ResolvedOrganizationStorageBinding Binding { get; }
        public ArtyManagedArtifactObjectStorageBackend Backend { get; } public ArtifactObjectStorageSession? Session { get; set; }
        public FakeClock Clock { get; } = new(); public Host Environment { get; } = new();
        private readonly EphemeralDataProtectionProvider protection = new();
        public Fixture()
        {
            Directory.CreateDirectory(Root);
            if (OperatingSystem.IsWindows())
            {
                using var identity = WindowsIdentity.GetCurrent(); var acl = new DirectorySecurity();
                acl.SetOwner(identity.User!); acl.SetAccessRuleProtection(true, false);
                acl.AddAccessRule(new FileSystemAccessRule(identity.User!, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                new DirectoryInfo(Root).SetAccessControl(acl);
            }
            else File.SetUnixFileMode(Root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            Hash = Convert.ToHexStringLower(SHA256.HashData(Bytes));
            Options = new() { Enabled = true, RootDirectory = Root, PublicBaseUri = "https://localhost:7058/" };
            Binding = new(Guid.NewGuid(), Target, "managed", "Hosted", "ArtyManaged", Options.PublicBaseUri, null, ["localhost"], "organizations/" + Target.ToString("N"), "Validated");
            Backend = Reopen();
        }
        public ArtyManagedArtifactObjectStorageBackend Reopen() => new(Microsoft.Extensions.Options.Options.Create(Options), protection, Clock, Environment);
        public ArtifactObjectStorageSessionRequest Request() => new(Target, Upload, Key, Bytes.Length, Hash, 1);
        public ArtifactObjectStoragePartRequest Part() => new(Target, Upload, Session!.ProviderSessionId, Key, 1, Bytes.Length);
        public ArtifactObjectStorageCompletionRequest Completion(ArtifactObjectStorageCompletedPart part) => new(Target, Upload, Session!.ProviderSessionId, Key, [part]);
        public ArtifactObjectStorageDownloadRequest Download() => new(Target, Key, "evidence.png", "image/png", Bytes.Length, Hash, TimeSpan.FromMinutes(1));
        public Task AbortAsync() => Backend.AbortAsync(Binding, Target, Upload, Session!.ProviderSessionId, Key);
        public async Task<string> PutAsync(byte[] bytes)
        {
            var auth = await Backend.AuthorizePartAsync(Binding, Part());
            return await Backend.ReceivePartAsync(auth.RequiredHeaders[ArtyManagedArtifactObjectStorageBackend.CapabilityHeader], new MemoryStream(bytes), bytes.Length, default);
        }
        public async Task<ArtifactObjectStorageCompletedPart> UploadAsync(bool complete = true)
        {
            Session = await Backend.BeginAsync(Binding, Request()); var etag = await PutAsync(Bytes);
            var part = new ArtifactObjectStorageCompletedPart(1, Bytes.Length, Convert.ToHexStringLower(SHA256.HashData(Bytes)), etag);
            if (complete) await Backend.CompleteAsync(Binding, Completion(part)); return part;
        }
        public void Dispose() { if (Directory.Exists(Root)) Directory.Delete(Root, true); }
    }
    private sealed class FakeClock : TimeProvider
    { private DateTimeOffset now = DateTimeOffset.UtcNow; public override DateTimeOffset GetUtcNow() => now; public void Advance(TimeSpan duration) => now += duration; }
    private sealed class Host : IHostEnvironment
    { public string EnvironmentName { get; set; } = "Testing"; public string ApplicationName { get; set; } = "Tests";
      public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(),"unrelated-application-root"); public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider(); }
}