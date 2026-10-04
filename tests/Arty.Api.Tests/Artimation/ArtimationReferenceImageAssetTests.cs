using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationReferenceImageAssetTests
{
    [Fact]
    public async Task Verified_reference_recovers_and_publication_pins_exact_versions_without_evidence()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        Assert.Equal("Uploading", admitted.State);
        Assert.Equal(fixture.Recorder.Actor.TargetOrganizationId, admitted.Version.OwnerOrganizationId);
        var destination = await fixture.Service.AuthorizeUploadAsync(fixture.RecipeId, admitted.ImageVersionId,
            admitted.ConcurrencyToken, fixture.Recorder.Actor);
        Assert.Equal("https://storage.example.test/upload", destination.UploadUri);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => fixture.Recorder.Service.CompleteAsync(
            fixture.Recording.SessionId, fixture.Recording.ConcurrencyToken, fixture.Recorder.Actor));
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        var ready = await fixture.Service.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId,
            admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor);
        Assert.Equal("Ready", ready.State);
        var retry = await fixture.Service.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId,
            admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor);
        Assert.Equal(ready.ConcurrencyToken, retry.ConcurrencyToken);
        Assert.Equal(1, fixture.Factory.Storage.CompleteCount);
        await using var restart = fixture.Recorder.Open();
        var recovered = await new ArtimationReferenceImageTenantService(restart, fixture.Factory, fixture.Recorder.Clock)
            .GetAsync(fixture.RecipeId, ready.ImageVersionId, fixture.Recorder.Actor);
        Assert.Equal(ready.Version, recovered.Version);
        var completedRecording = await fixture.Recorder.Service.CompleteAsync(fixture.Recording.SessionId,
            fixture.Recording.ConcurrencyToken, fixture.Recorder.Actor);
        var graph = completedRecording.CompiledRecipeJson!;
        Assert.Contains(ready.ImageVersionId.ToString(), graph);
        restart.ChangeTracker.Clear();
        var recipes = new ArtimationRecipeTenantService(restart);
        var draft = await recipes.SaveDraftAsync(new(fixture.RecipeId, fixture.Recorder.Definition.ConcurrencyToken,
            new("Reference Recipe", null, 2, ArtimationRunnerTypes.Web, "portal", graph, ["Commercial"], ["portal.example.test"]),
            fixture.Recorder.Actor));
        var publication = await recipes.PublishAsync(new(fixture.RecipeId, draft.ConcurrencyToken, fixture.Recorder.Actor));
        var binding = Assert.Single(await restart.ArtimationRecipeReferenceImageBindings.ToArrayAsync());
        Assert.Equal(publication.ArtimationVersionId, binding.RecipeVersionId);
        Assert.Equal(ready.ImageVersionId, binding.ImageVersionId);
        Assert.Equal(ready.Version.Fingerprint, binding.ImageFingerprint);
        Assert.Contains(ready.ImageVersionId.ToString(), (await restart.ArtimationVersions.SingleAsync()).RecipeJson);
        Assert.Empty(await restart.ArtifactVersions.ToArrayAsync());
        Assert.Empty(await restart.ArtimationExecutionBindings.ToArrayAsync());
        var authorization = await fixture.Service.AuthorizeDownloadAsync(fixture.RecipeId, ready.ImageVersionId, fixture.Recorder.Actor);
        Assert.Equal("https://storage.example.test/download", authorization.DownloadUri);
        Assert.DoesNotContain("storage.example.test", (await restart.ArtimationReferenceImages.SingleAsync()).VersionJson);
    }

    [Fact]
    public async Task Repeated_capture_at_identical_timestamp_uses_latest_ordinal_and_preserves_history()
    {
        await using var fixture = await Fixture.CreateAsync();
        var first = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(first.ImageVersionId, fixture.Png);
        first = await fixture.Service.CompleteAsync(fixture.RecipeId, first.ImageVersionId,
            first.ConcurrencyToken, "receipt-first", fixture.Recorder.Actor);
        var newerPng = CreatePng(254);
        var latest = await fixture.Service.AdmitAsync(fixture.RecipeId, fixture.Recording.SessionId,
            Guid.NewGuid(), fixture.Recording.ConcurrencyToken, "recorded-0001", newerPng, fixture.Recorder.Actor);
        fixture.Factory.Storage.Upload(latest.ImageVersionId, newerPng);
        latest = await fixture.Service.CompleteAsync(fixture.RecipeId, latest.ImageVersionId,
            latest.ConcurrencyToken, "receipt-latest", fixture.Recorder.Actor);
        Assert.Equal(first.Version.CapturedAtUtc, latest.Version.CapturedAtUtc);
        var rows = await fixture.Recorder.Db.ArtimationReferenceImages.OrderBy(value => value.CaptureOrdinal).ToArrayAsync();
        Assert.Equal(new[] { 1, 2 }, rows.Select(value => value.CaptureOrdinal));
        Assert.All(rows, value => Assert.Equal("Ready", value.State));
        var completed = await fixture.Recorder.Service.CompleteAsync(fixture.Recording.SessionId,
            fixture.Recording.ConcurrencyToken, fixture.Recorder.Actor);
        using var graph = JsonDocument.Parse(completed.CompiledRecipeJson!);
        var reference = Assert.Single(graph.RootElement.GetProperty("referenceImages").EnumerateArray());
        Assert.Equal(latest.ImageVersionId, reference.GetProperty("imageVersionId").GetGuid());
        Assert.Equal(first.Version, (await fixture.Service.GetAsync(fixture.RecipeId,
            first.ImageVersionId, fixture.Recorder.Actor)).Version);
    }
    [Theory]
    [InlineData("owner")]
    [InlineData("user")]
    [InlineData("provider")]
    [InlineData("recipe")]
    [InlineData("session")]
    [InlineData("node")]
    [InlineData("token")]
    [InlineData("png")]
    public async Task Unsafe_capture_admission_never_starts_storage(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var actor = mutation switch
        {
            "owner" => fixture.Recorder.Actor with { ActorOrganizationId = Guid.NewGuid(), TargetOrganizationId = Guid.NewGuid() },
            "user" => fixture.Recorder.Actor with { UserId = Guid.NewGuid() },
            "provider" => fixture.Recorder.Actor with { ActorOrganizationId = Guid.NewGuid(), AccessPath = "ProviderDelegated", AccessGrantId = Guid.NewGuid() },
            _ => fixture.Recorder.Actor
        };
        var error = await Assert.ThrowsAnyAsync<Exception>(() => fixture.Service.AdmitAsync(
            mutation == "recipe" ? Guid.NewGuid() : fixture.RecipeId,
            mutation == "session" ? Guid.NewGuid() : fixture.Recording.SessionId, Guid.NewGuid(),
            mutation == "token" ? Guid.NewGuid() : fixture.Recording.ConcurrencyToken,
            mutation == "node" ? "unrecorded" : "recorded-0001", mutation == "png" ? [0, 1, 2] : fixture.Png, actor));
        Assert.True(error is ArtimationValidationException or ArtimationNotFoundException);
        Assert.Equal(0, fixture.Factory.Storage.BeginCount);
        Assert.Empty(await fixture.Recorder.Db.ArtimationReferenceImages.ToArrayAsync());
    }

    [Fact]
    public async Task Exact_admission_retry_is_stable_but_changed_payload_or_user_is_rejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        var repeated = await fixture.AdmitAsync();
        Assert.Equal(admitted.ImageVersionId, repeated.ImageVersionId);
        Assert.Equal(admitted.ConcurrencyToken, repeated.ConcurrencyToken);
        Assert.Equal(1, fixture.Factory.Storage.BeginCount);
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.AdmitAsync(fixture.RecipeId,
            fixture.Recording.SessionId, fixture.RequestId, fixture.Recording.ConcurrencyToken, "recorded-0001",
            CreatePng(254), fixture.Recorder.Actor));
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.AdmitAsync(fixture.RecipeId,
            fixture.Recording.SessionId, fixture.RequestId, fixture.Recording.ConcurrencyToken, "recorded-0001",
            fixture.Png, fixture.Recorder.Actor with { UserId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task Lost_begin_and_completion_responses_resume_same_durable_storage_identity()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Factory.Storage.FailBeginAfterCreation = true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => fixture.AdmitAsync());
        var created = await fixture.Recorder.Db.ArtimationReferenceImages.SingleAsync();
        Assert.Equal("Created", created.State);
        fixture.Factory.Storage.FailBeginAfterCreation = false;
        await using var restart = fixture.Recorder.Open();
        var service = new ArtimationReferenceImageTenantService(restart, fixture.Factory, fixture.Recorder.Clock);
        var admitted = await service.AdmitAsync(fixture.RecipeId, fixture.Recording.SessionId, fixture.RequestId,
            fixture.Recording.ConcurrencyToken, "recorded-0001", fixture.Png, fixture.Recorder.Actor);
        Assert.Equal(created.Id, admitted.ImageVersionId);
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        fixture.Factory.Storage.FailCompleteAfterSuccess = true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => service.CompleteAsync(
            fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor));
        var completing = await service.GetAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor);
        Assert.Equal("Completing", completing.State);
        fixture.Factory.Storage.FailCompleteAfterSuccess = false;
        var ready = await service.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId, completing.ConcurrencyToken,
            "receipt-1", fixture.Recorder.Actor);
        Assert.Equal("Ready", ready.State);
    }

    [Fact]
    public async Task Lost_begin_receipt_can_be_aborted_and_cleanup_retried_after_restart()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Factory.Storage.FailBeginAfterCreation = true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => fixture.AdmitAsync());
        var admission = await fixture.Recorder.Db.ArtimationReferenceImages.SingleAsync();
        Assert.Null(admission.ProviderSessionId);
        fixture.Factory.Storage.FailBeginAfterCreation = false;
        fixture.Factory.Storage.FailAbort = true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => fixture.Service.AbortAsync(
            fixture.RecipeId, admission.Id, admission.ConcurrencyToken, fixture.Recorder.Actor));
        fixture.Factory.Storage.FailAbort = false;
        await using var restart = fixture.Recorder.Open();
        var service = new ArtimationReferenceImageTenantService(restart, fixture.Factory, fixture.Recorder.Clock);
        var aborted = await service.AbortAsync(fixture.RecipeId, admission.Id, admission.ConcurrencyToken, fixture.Recorder.Actor);
        Assert.Equal("Aborted", aborted.State);
        Assert.Equal(3, fixture.Factory.Storage.BeginCount);
        Assert.Equal(2, fixture.Factory.Storage.AbortCount);
        Assert.Null((await restart.ArtimationReferenceImages.SingleAsync()).ProviderSessionId);
        await Assert.ThrowsAsync<ArtimationValidationException>(() => service.AuthorizeDownloadAsync(
            fixture.RecipeId, admission.Id, fixture.Recorder.Actor));
    }
    [Theory]
    [InlineData("key")]
    [InlineData("bytes")]
    [InlineData("hash")]
    [InlineData("object-version")]
    [InlineData("payload")]
    public async Task Unverified_provider_or_changed_bytes_never_release_reference(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, mutation == "payload" ? CreatePng(254) : fixture.Png);
        fixture.Factory.Storage.Mutation = mutation;
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.CompleteAsync(fixture.RecipeId,
            admitted.ImageVersionId, admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor));
        Assert.Equal("Completing", (await fixture.Service.GetAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor)).State);
        await Assert.ThrowsAsync<ArtimationValidationException>(() =>
            fixture.Service.AuthorizeDownloadAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor));
        Assert.DoesNotContain(await fixture.Recorder.Db.ArtimationAuditEvents.ToArrayAsync(), value => value.EventType == "artimation.reference_image.ready");
    }

    [Theory]
    [InlineData("storage-owner")]
    [InlineData("storage-id")]
    [InlineData("storage-hash")]
    public async Task Changed_historical_storage_binding_cannot_redirect_bytes(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        fixture.Factory.Mutation = mutation;
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.AuthorizeUploadAsync(
            fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, fixture.Recorder.Actor));
        Assert.Equal(0, fixture.Factory.Storage.AuthorizeCount);
    }

    [Fact]
    public async Task Expired_upload_rejects_completion_but_abort_is_idempotent_and_retryable()
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        fixture.Recorder.Clock.Now = admitted.ExpiresAtUtc;
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.AuthorizeUploadAsync(
            fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, fixture.Recorder.Actor));
        await Assert.ThrowsAsync<ArtimationValidationException>(() => fixture.Service.CompleteAsync(
            fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor));
        fixture.Factory.Storage.FailAbort = true;
        await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(() => fixture.Service.AbortAsync(
            fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, fixture.Recorder.Actor));
        var aborted = await fixture.Service.GetAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor);
        Assert.Equal("Aborted", aborted.State);
        fixture.Factory.Storage.FailAbort = false;
        var retry = await fixture.Service.AbortAsync(fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, fixture.Recorder.Actor);
        Assert.Equal(aborted.ConcurrencyToken, retry.ConcurrencyToken);
        Assert.Equal(2, fixture.Factory.Storage.AbortCount);
    }

    [Theory]
    [InlineData("hash")]
    [InlineData("fingerprint")]
    [InlineData("pending")]
    public async Task Draft_and_publication_reject_foreign_unverified_or_changed_reference(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        if (mutation != "pending")
            admitted = await fixture.Service.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId,
                admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor);
        var row = await fixture.Recorder.Db.ArtimationReferenceImages.SingleAsync();
        var version = admitted.Version;
        if (mutation == "hash") version = version with { Sha256Hex = new('a', 64) };
        if (mutation == "fingerprint") version = version with { Fingerprint = new('a', 64) };
        var draft = new ArtimationRecipeDraft("Reference", null, 2, ArtimationRunnerTypes.Web, "portal",
            Graph(version), ["Commercial"], ["portal.example.test"]);
        var service = new ArtimationRecipeTenantService(fixture.Recorder.Db);
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.SaveDraftAsync(new(fixture.RecipeId,
            fixture.Recorder.Definition.ConcurrencyToken, draft, fixture.Recorder.Actor)));
        // A persisted/imported draft still must revalidate on publication.
        fixture.Recorder.Definition.DraftRecipeJson = JsonSerializer.Serialize(draft, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        await fixture.Recorder.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.PublishAsync(new(fixture.RecipeId,
            fixture.Recorder.Definition.ConcurrencyToken, fixture.Recorder.Actor)));
        Assert.Empty(await fixture.Recorder.Db.ArtimationVersions.ToArrayAsync());
        Assert.Empty(await fixture.Recorder.Db.ArtimationRecipeReferenceImageBindings.ToArrayAsync());
    }

    [Theory]
    [InlineData("organization")]
    [InlineData("recipe")]
    [InlineData("node")]
    public async Task Organization_A_cannot_publish_B_images_or_rebind_exact_Recipe_and_node(string scope)
    {
        await using var a = await Fixture.CreateAsync();
        await using var b = await Fixture.CreateAsync();
        Assert.NotEqual(a.Recorder.Actor.TargetOrganizationId, b.Recorder.Actor.TargetOrganizationId);
        var source = scope == "organization" ? b : a;
        var image = await source.AdmitAsync();
        source.Factory.Storage.Upload(image.ImageVersionId, source.Png);
        image = await source.Service.CompleteAsync(source.RecipeId, image.ImageVersionId,
            image.ConcurrencyToken, "receipt-1", source.Recorder.Actor);
        var definition = a.Recorder.Definition;
        if (scope == "recipe")
        {
            definition = new ArtimationDefinition
            {
                Key = "other-recipe", SourceType = ArtimationRecipeSourceTypes.Organization,
                OwnerOrganizationId = a.Recorder.Actor.TargetOrganizationId
            };
            a.Recorder.Db.Add(definition);
            await a.Recorder.Db.SaveChangesAsync();
        }
        var graph = Graph(image.Version);
        if (scope == "node") graph = graph.Replace("recorded-0001", "recorded-0002");
        await Assert.ThrowsAsync<ArtimationPolicyException>(() =>
            new ArtimationRecipeTenantService(a.Recorder.Db).SaveDraftAsync(new(definition.Id,
                definition.ConcurrencyToken, new("Unsafe reference", null, 2, ArtimationRunnerTypes.Web,
                    "portal", graph, ["Commercial"], ["portal.example.test"]), a.Recorder.Actor)));
        if (scope == "organization")
        {
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() =>
                a.Service.GetAsync(a.RecipeId, image.ImageVersionId, a.Recorder.Actor));
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() =>
                a.Service.AuthorizeDownloadAsync(a.RecipeId, image.ImageVersionId, a.Recorder.Actor));
        }
        Assert.Empty(await a.Recorder.Db.ArtimationVersions.ToArrayAsync());
    }
    [Theory]
    [InlineData("content")]
    [InlineData("storage")]
    [InlineData("delete")]
    [InlineData("terminal")]
    public async Task Verified_asset_history_cannot_change(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var admitted = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        await fixture.Service.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor);
        var row = await fixture.Recorder.Db.ArtimationReferenceImages.SingleAsync();
        switch (mutation)
        {
            case "content": row.Sha256 = new('a', 64); break;
            case "storage": row.StorageObjectKey += "/other"; break;
            case "delete": fixture.Recorder.Db.Remove(row); break;
            case "terminal": row.State = "Aborted"; row.ConcurrencyToken = Guid.NewGuid(); break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Recorder.Db.SaveChangesAsync());
    }

    internal static string Graph(ArtimationReferenceImageVersion version) => JsonSerializer.Serialize(new
    {
        graphVersion = 2, entryNodeId = "root", variables = Array.Empty<object>(), outputs = Array.Empty<object>(),
        nodes = new object[] { new { id = "root", type = "sequence", children = new[] { "recorded-0001" } },
            new { id = "recorded-0001", type = "action", actionType = "browser.click", actionVersion = 1, selector = "#go" } },
        referenceImages = new[] { new { nodeId = version.NodeId, imageVersionId = version.ImageVersionId, sha256 = version.Sha256Hex, fingerprint = version.Fingerprint } }
    });

    internal sealed class Fixture : IAsyncDisposable
    {
        public required ArtimationRecorderTenantServiceTests.Fixture Recorder { get; init; }
        public required ArtimationRecordingState Recording { get; init; }
        public required Factory Factory { get; init; }
        public Guid RequestId { get; } = Guid.NewGuid();
        public Guid RecipeId => Recorder.Definition.Id;
        public byte[] Png { get; } = CreatePng();
        public ArtimationReferenceImageTenantService Service => new(Recorder.Db, Factory, Recorder.Clock);
        public Task<ArtimationReferenceImageState> AdmitAsync() => Service.AdmitAsync(RecipeId, Recording.SessionId,
            RequestId, Recording.ConcurrencyToken, "recorded-0001", Png, Recorder.Actor);
        public static async Task<Fixture> CreateAsync(DbContextOptions<TenantDbContext>? options = null)
        {
            var recorder = await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync(options: options);
            var state = await recorder.Service.StartAsync(recorder.Command);
            state = await recorder.Service.AppendAsync(state.SessionId, state.ConcurrencyToken,
                ArtimationRecorderTenantServiceTests.Action(1), recorder.Actor);
            return new() { Recorder = recorder, Recording = state, Factory = new(recorder.Actor.TargetOrganizationId) };
        }
        public ValueTask DisposeAsync() => Recorder.DisposeAsync();
    }

    internal sealed class Factory(Guid owner) : IArtifactObjectStorageBindingSessionFactory
    {
        public Guid BindingId { get; } = Guid.NewGuid();
        public string Fingerprint { get; } = new('b', 64);
        public Storage Storage { get; } = new();
        public string? Mutation { get; set; }
        public Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid organizationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArtifactObjectStorageBindingSession(owner, BindingId, Fingerprint, Storage));
        public Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid organizationId, Guid bindingId,
            string fingerprint, CancellationToken cancellationToken = default)
        {
            Assert.Equal(owner, organizationId); Assert.Equal(BindingId, bindingId); Assert.Equal(Fingerprint, fingerprint);
            return Task.FromResult(new ArtifactObjectStorageBindingSession(
                Mutation == "storage-owner" ? Guid.NewGuid() : owner,
                Mutation == "storage-id" ? Guid.NewGuid() : BindingId,
                Mutation == "storage-hash" ? new('a', 64) : Fingerprint, Storage));
        }
    }

    internal sealed class Storage : IArtifactObjectStorage
    {
        private readonly Dictionary<Guid, ArtifactObjectStorageSessionRequest> _sessions = [];
        private readonly Dictionary<Guid, byte[]> _bytes = [];
        private readonly HashSet<Guid> _aborted = [];
        public int BeginCount { get; private set; }
        public int CompleteCount { get; private set; }
        public int AuthorizeCount { get; private set; }
        public int AbortCount { get; private set; }
        public bool FailBegin { get; set; }
        public bool FailBeginAfterCreation { get; set; }
        public bool FailComplete { get; set; }
        public bool FailCompleteAfterSuccess { get; set; }
        public bool FailAbort { get; set; }
        public string? Mutation { get; set; }
        public void Upload(Guid id, byte[] bytes) => _bytes[id] = bytes.ToArray();
        public Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request, CancellationToken cancellationToken = default)
        {
            BeginCount++;
            if (FailBegin) throw new ArtifactObjectStorageUnavailableException("Synthetic response loss.");
            if (_sessions.TryGetValue(request.UploadSessionId, out var previous)) Assert.Equal(previous, request);
            else _sessions.Add(request.UploadSessionId, request);
            if (FailBeginAfterCreation) throw new ArtifactObjectStorageUnavailableException("Synthetic response loss after creation.");
            return Task.FromResult(new ArtifactObjectStorageSession(request.UploadSessionId.ToString("N")));
        }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request, CancellationToken cancellationToken = default)
        {
            AuthorizeCount++;
            Assert.DoesNotContain(request.UploadSessionId, _aborted);
            var expected = _sessions[request.UploadSessionId];
            Assert.Equal(expected.OrganizationId, request.OrganizationId);
            Assert.Equal(expected.StorageObjectKey, request.StorageObjectKey);
            Assert.Equal(expected.ExpectedBytes, request.ExpectedBytes);
            Assert.Equal(1, request.PartNumber);
            return Task.FromResult(new ArtifactObjectStoragePartDestination("https://storage.example.test/upload",
                DateTime.UtcNow.AddMinutes(5), new Dictionary<string, string>()));
        }
        public Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request, CancellationToken cancellationToken = default)
        {
            CompleteCount++;
            Assert.DoesNotContain(request.UploadSessionId, _aborted);
            if (FailComplete) throw new ArtifactObjectStorageUnavailableException("Synthetic response loss.");
            var expected = _sessions[request.UploadSessionId];
            Assert.Equal(expected.OrganizationId, request.OrganizationId);
            Assert.Equal(expected.StorageObjectKey, request.StorageObjectKey);
            var bytes = _bytes[request.UploadSessionId];
            var sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            var completed = new ArtifactStoredObjectInfo(Mutation == "key" ? "foreign/object" : expected.StorageObjectKey,
                bytes.Length + (Mutation == "bytes" ? 1 : 0), Mutation == "hash" ? new('a', 64) : sha)
                { ObjectVersion = Mutation == "object-version" ? "https://untrusted.example.test/secret" : "immutable-object-v1" };
            if (FailCompleteAfterSuccess) throw new ArtifactObjectStorageUnavailableException("Synthetic receipt loss after completion.");
            return Task.FromResult(completed);
        }
        public Task AbortAsync(Guid organizationId, Guid uploadSessionId, string providerSessionId, string storageObjectKey, CancellationToken cancellationToken = default)
        {
            AbortCount++;
            if (FailAbort) throw new ArtifactObjectStorageUnavailableException("Synthetic response loss.");
            _aborted.Add(uploadSessionId);
            _bytes.Remove(uploadSessionId);
            return Task.CompletedTask;
        }
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request, CancellationToken cancellationToken = default)
        {
            var session = _sessions.Single(value => value.Value.StorageObjectKey == request.StorageObjectKey);
            Assert.Equal(session.Value.OrganizationId, request.OrganizationId);
            Assert.Equal(session.Value.ExpectedBytes, request.ExpectedBytes);
            Assert.Equal(session.Value.ExpectedSha256, request.ExpectedSha256);
            var removed = _bytes.Remove(session.Key);
            return Task.FromResult(new ArtifactObjectStorageDeleteResult(request.StorageObjectKey, removed));
        }        public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ArtifactObjectStorageDownloadRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArtifactObjectStorageDownloadAuthorization("https://storage.example.test/download",
                DateTime.UtcNow.AddMinutes(5), new Dictionary<string, string>()));
    }

    internal static byte[] CreatePng(byte pixel = 255)
    {
        using var output = new MemoryStream();
        output.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0, 4), 1);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4, 4), 1);
        header[8] = 8; header[9] = 6;
        Chunk(output, "IHDR", header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
            zlib.Write(new byte[] { 0, pixel, 0, 0, 255 });
        Chunk(output, "IDAT", compressed.ToArray());
        Chunk(output, "IEND", []);
        return output.ToArray();
    }
    private static void Chunk(Stream output, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length); output.Write(length);
        var typed = Encoding.ASCII.GetBytes(type).Concat(data).ToArray(); output.Write(typed);
        uint crc = uint.MaxValue;
        foreach (var value in typed)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1;
        }
        BinaryPrimitives.WriteUInt32BigEndian(length, ~crc); output.Write(length);
    }
}