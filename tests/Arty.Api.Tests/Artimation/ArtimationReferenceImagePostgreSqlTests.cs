using System.Security.Cryptography;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationReferenceImagePostgreSqlTests
{
    private static bool Required => Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION") == "1";

    [Fact]
    public async Task PostgreSql_restart_preserves_verified_metadata_and_publication_pins_latest_capture()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        await using var fixture = await ArtimationReferenceImageAssetTests.Fixture.CreateAsync(database.Options);
        fixture.Recorder.Clock.Now = fixture.Recorder.Clock.Now.AddTicks(17);
        var first = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(first.ImageVersionId, fixture.Png);
        first = await fixture.Service.CompleteAsync(fixture.RecipeId, first.ImageVersionId,
            first.ConcurrencyToken, "receipt-first", fixture.Recorder.Actor);

        // A fixed clock deliberately gives both captures the same timestamp.
        // Durable capture order must select the replacement, independently of random UUID order.
        var replacementBytes = ArtimationReferenceImageAssetTests.CreatePng(254);
        var latest = await fixture.Service.AdmitAsync(fixture.RecipeId, fixture.Recording.SessionId,
            Guid.NewGuid(), fixture.Recording.ConcurrencyToken, "recorded-0001", replacementBytes, fixture.Recorder.Actor);
        fixture.Factory.Storage.Upload(latest.ImageVersionId, replacementBytes);
        latest = await fixture.Service.CompleteAsync(fixture.RecipeId, latest.ImageVersionId,
            latest.ConcurrencyToken, "receipt-latest", fixture.Recorder.Actor);
        Assert.Equal(first.Version.CapturedAtUtc, latest.Version.CapturedAtUtc);
        Assert.NotEqual(first.Version.Sha256Hex, latest.Version.Sha256Hex);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(replacementBytes)).ToLowerInvariant(), latest.Version.Sha256Hex);
        Assert.Equal(ArtimationReferenceImageRules.Fingerprint(latest.Version), latest.Version.Fingerprint);

        await using var restart = fixture.Recorder.Open();
        var images = new ArtimationReferenceImageTenantService(restart, fixture.Factory, fixture.Recorder.Clock);
        var recovered = await images.GetAsync(fixture.RecipeId, latest.ImageVersionId, fixture.Recorder.Actor);
        Assert.Equal("Ready", recovered.State);
        Assert.Equal(latest.Version, recovered.Version);
        Assert.Equal(latest.ConcurrencyToken, recovered.ConcurrencyToken);
        Assert.Equal(latest.ExpiresAtUtc, recovered.ExpiresAtUtc);
        var rows = await restart.ArtimationReferenceImages.OrderBy(value => value.CaptureOrdinal).ToArrayAsync();
        Assert.Equal(new[] { 1, 2 }, rows.Select(value => value.CaptureOrdinal));
        var row = rows[1];
        Assert.Equal(latest.Version.ImageVersionId, row.Id);
        Assert.Equal(fixture.Recorder.Actor.TargetOrganizationId, row.OwnerOrganizationId);
        Assert.Equal(fixture.RecipeId, row.RecipeDefinitionId);
        Assert.Equal(fixture.Recording.SessionId, row.RecordingSessionId);
        Assert.Equal(latest.Version.Sha256Hex, row.Sha256);
        Assert.Equal(latest.Version.Fingerprint, row.VersionFingerprint);
        Assert.Equal(replacementBytes.Length, row.Bytes);
        Assert.Equal(1, row.Width);
        Assert.Equal(1, row.Height);
        Assert.Equal(fixture.Factory.BindingId, row.StorageBindingId);
        Assert.Equal(fixture.Factory.Fingerprint, row.StorageBindingFingerprint);
        Assert.Equal("immutable-object-v1", row.ObjectVersion);
        Assert.Equal("receipt-latest", row.ProviderETag);
        Assert.Equal(DateTimeKind.Utc, row.CreatedAtUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, row.ExpiresAtUtc.Kind);
        Assert.True(row.CompletedAtUtc.HasValue);
        Assert.Equal(DateTimeKind.Utc, row.CompletedAtUtc.Value.Kind);
        Assert.Equal(latest.Version.CapturedAtUtc, row.CreatedAtUtc);
        Assert.Equal(fixture.Recorder.Clock.Now.Ticks - fixture.Recorder.Clock.Now.Ticks % 10, row.CompletedAtUtc.Value.Ticks);
        Assert.Equal(0, row.CreatedAtUtc.Ticks % 10);
        Assert.DoesNotContain("storage.example.test", row.VersionJson);

        var foreignOrganization = Guid.NewGuid();
        var foreignActor = fixture.Recorder.Actor with
        {
            ActorOrganizationId = foreignOrganization, TargetOrganizationId = foreignOrganization
        };
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => images.GetAsync(fixture.RecipeId,
            latest.ImageVersionId, foreignActor));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => images.AuthorizeDownloadAsync(fixture.RecipeId,
            latest.ImageVersionId, foreignActor));

        var completed = await new ArtimationRecorderTenantService(restart, fixture.Recorder.Clock).CompleteAsync(
            fixture.Recording.SessionId, fixture.Recording.ConcurrencyToken, fixture.Recorder.Actor);
        Assert.Equal("Completed", completed.State);
        Assert.NotNull(completed.CompiledRecipeJson);
        using (var graph = JsonDocument.Parse(completed.CompiledRecipeJson))
        {
            var reference = Assert.Single(graph.RootElement.GetProperty("referenceImages").EnumerateArray());
            Assert.Equal(latest.ImageVersionId, reference.GetProperty("imageVersionId").GetGuid());
            Assert.Equal(latest.Version.Sha256Hex, reference.GetProperty("sha256").GetString());
            Assert.Equal(latest.Version.Fingerprint, reference.GetProperty("fingerprint").GetString());
        }
        restart.ChangeTracker.Clear();
        var definition = await restart.ArtimationDefinitions.SingleAsync();
        var recipes = new ArtimationRecipeTenantService(restart);
        var draft = await recipes.SaveDraftAsync(new(fixture.RecipeId, definition.ConcurrencyToken,
            new("Reference Recipe", null, 2, ArtimationRunnerTypes.Web, "portal", completed.CompiledRecipeJson,
                ["Commercial"], ["portal.example.test"]), fixture.Recorder.Actor));
        await using var publishingDb = fixture.Recorder.Open();
        var persistedDraft = await publishingDb.ArtimationDefinitions.SingleAsync();
        Assert.Equal(draft.ConcurrencyToken, persistedDraft.ConcurrencyToken);
        var recoveredDraft = JsonSerializer.Deserialize<ArtimationRecipeDraft>(persistedDraft.DraftRecipeJson!,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(recoveredDraft);
        Assert.Contains(latest.ImageVersionId.ToString(), recoveredDraft.RecipeJson);
        Assert.DoesNotContain(first.ImageVersionId.ToString(), recoveredDraft.RecipeJson);
        var publication = await new ArtimationRecipeTenantService(publishingDb).PublishAsync(
            new(fixture.RecipeId, draft.ConcurrencyToken, fixture.Recorder.Actor));

        await using var publishedRestart = fixture.Recorder.Open();
        var binding = Assert.Single(await publishedRestart.ArtimationRecipeReferenceImageBindings.ToArrayAsync());
        Assert.Equal(publication.ArtimationVersionId, binding.RecipeVersionId);
        Assert.Equal(latest.ImageVersionId, binding.ImageVersionId);
        Assert.Equal("recorded-0001", binding.NodeId);
        Assert.Equal(latest.Version.Fingerprint, binding.ImageFingerprint);
        var published = await publishedRestart.ArtimationVersions.SingleAsync();
        Assert.Contains(latest.ImageVersionId.ToString(), published.RecipeJson);
        Assert.DoesNotContain(first.ImageVersionId.ToString(), published.RecipeJson);
        Assert.Equal(completed.CompiledRecipeJson,
            (await new ArtimationRecorderTenantService(publishedRestart, fixture.Recorder.Clock)
                .GetAsync(completed.SessionId, fixture.Recorder.Actor)).CompiledRecipeJson);
        Assert.Equal(2, await publishedRestart.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.ready"));
        Assert.Empty(await publishedRestart.ArtifactVersions.ToArrayAsync());
        Assert.Empty(await publishedRestart.ArtimationExecutionBindings.ToArrayAsync());
    }

    [Fact]
    public async Task PostgreSql_constraints_restrict_published_image_deletion_and_down_up_preserves_recording_history()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        await using var fixture = await ArtimationReferenceImageAssetTests.Fixture.CreateAsync(database.Options);
        var admitted = await fixture.AdmitAsync();
        string[] invalidUpdates =
        [
            """UPDATE artimation_reference_images SET "State" = 'Invalid'""",
            """UPDATE artimation_reference_images SET "CaptureOrdinal" = 0""",
            """UPDATE artimation_reference_images SET "CaptureOrdinal" = 201""",
            """UPDATE artimation_reference_images SET "Bytes" = 44""",
            """UPDATE artimation_reference_images SET "Bytes" = 4194305""",
            """UPDATE artimation_reference_images SET "Width" = 3841""",
            """UPDATE artimation_reference_images SET "Height" = 2161""",
            """UPDATE artimation_reference_images SET "ExpiresAtUtc" = "CreatedAtUtc";""",
            """UPDATE artimation_reference_images SET "ExpiresAtUtc" = "CreatedAtUtc" + interval '16 minutes'""",
            """UPDATE artimation_reference_images SET "State" = 'Ready'""",
            """UPDATE artimation_reference_images SET "CompletedAtUtc" = "CreatedAtUtc";""",
            """UPDATE artimation_reference_images SET "State" = 'Ready', "ProviderETag" = 'receipt', "CompletedAtUtc" = "ExpiresAtUtc" + interval '1 second'"""
        ];
        foreach (var sql in invalidUpdates)
        {
            var failure = await Assert.ThrowsAsync<PostgresException>(() => fixture.Recorder.Db.Database.ExecuteSqlRawAsync(sql));
            Assert.Equal(PostgresErrorCodes.CheckViolation, failure.SqlState);
        }
        string[] duplicateRows =
        [
            DuplicateSql("\"RequestId\"", "\"CaptureOrdinal\" + 1", "\"StorageObjectKey\" || '/duplicate'"),
            DuplicateSql("gen_random_uuid()", "\"CaptureOrdinal\"", "\"StorageObjectKey\" || '/duplicate'"),
            DuplicateSql("gen_random_uuid()", "\"CaptureOrdinal\" + 1", "\"StorageObjectKey\"")
        ];
        foreach (var sql in duplicateRows)
        {
            var failure = await Assert.ThrowsAsync<PostgresException>(() => fixture.Recorder.Db.Database.ExecuteSqlRawAsync(sql));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, failure.SqlState);
        }
        var foreignRecording = await Assert.ThrowsAsync<PostgresException>(() => fixture.Recorder.Db.Database.ExecuteSqlRawAsync(
            """UPDATE artimation_reference_images SET "RecordingSessionId" = gen_random_uuid()"""));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, foreignRecording.SqlState);
        var foreignRecipe = await Assert.ThrowsAsync<PostgresException>(() => fixture.Recorder.Db.Database.ExecuteSqlRawAsync(
            """UPDATE artimation_reference_images SET "RecipeDefinitionId" = gen_random_uuid()"""));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, foreignRecipe.SqlState);
        Assert.Equal("Uploading", (await fixture.Service.GetAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor)).State);

        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        var ready = await fixture.Service.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId,
            admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor);
        var completed = await fixture.Recorder.Service.CompleteAsync(fixture.Recording.SessionId,
            fixture.Recording.ConcurrencyToken, fixture.Recorder.Actor);
        await using var author = fixture.Recorder.Open();
        var definition = await author.ArtimationDefinitions.SingleAsync();
        var recipes = new ArtimationRecipeTenantService(author);
        var draft = await recipes.SaveDraftAsync(new(fixture.RecipeId, definition.ConcurrencyToken,
            new("Reference Recipe", null, 2, ArtimationRunnerTypes.Web, "portal", completed.CompiledRecipeJson!,
                ["Commercial"], ["portal.example.test"]), fixture.Recorder.Actor));
        var publication = await recipes.PublishAsync(new(fixture.RecipeId, draft.ConcurrencyToken, fixture.Recorder.Actor));
        // Compare persisted PostgreSQL JSONB history, rather than the added entity's pre-storage formatting.
        author.ChangeTracker.Clear();
        var publishedJson = (await author.ArtimationVersions.SingleAsync()).RecipeJson;
        var draftJson = (await author.ArtimationDefinitions.SingleAsync()).DraftRecipeJson;
        var audits = await author.ArtimationAuditEvents.CountAsync();
        var imageDelete = await Assert.ThrowsAsync<PostgresException>(() => author.Database.ExecuteSqlInterpolatedAsync(
            $"""DELETE FROM artimation_reference_images WHERE "Id" = {ready.ImageVersionId}"""));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, imageDelete.SqlState);
        var recordingDelete = await Assert.ThrowsAsync<PostgresException>(() => author.Database.ExecuteSqlInterpolatedAsync(
            $"""DELETE FROM artimation_recording_sessions WHERE "Id" = {completed.SessionId}"""));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, recordingDelete.SqlState);
        Assert.Single(await author.ArtimationRecipeReferenceImageBindings.ToArrayAsync());

        var migrations = author.Database.GetMigrations().ToArray();
        var referenceIndex = Array.FindIndex(migrations,
            value => value.EndsWith("_Step241FReferenceImageAssets", StringComparison.Ordinal));
        Assert.True(referenceIndex > 0);
        await author.GetService<IMigrator>().MigrateAsync(migrations[referenceIndex - 1]);
        author.ChangeTracker.Clear();
        // Query only columns present at this historical checkpoint. Today's recorder model also
        // contains live-recorder columns introduced later; exercise the current service after Up.
        var historyWithoutImages = await author.ArtimationRecordingSessions
            .Where(row => row.Id == completed.SessionId)
            .Select(row => new { row.State, row.CompiledRecipeJson, row.SnapshotJson })
            .SingleAsync();
        Assert.Equal("Completed", historyWithoutImages.State);
        Assert.NotNull(historyWithoutImages.CompiledRecipeJson);
        Assert.Equal(completed.CompiledRecipeJson,
            ArtimationFingerprint.CanonicalizeJson(historyWithoutImages.CompiledRecipeJson));
        var historicalSnapshot = JsonSerializer.Deserialize<ArtimationRecordingSnapshot>(historyWithoutImages.SnapshotJson);
        Assert.NotNull(historicalSnapshot);
        Assert.Equal(completed.Snapshot.CompiledRecipeFingerprint, historicalSnapshot.CompiledRecipeFingerprint);
        Assert.Equal(publishedJson, (await author.ArtimationVersions.SingleAsync()).RecipeJson);
        Assert.Equal(publication.ArtimationVersionId, (await author.ArtimationVersions.SingleAsync()).Id);
        Assert.Equal(draftJson, (await author.ArtimationDefinitions.SingleAsync()).DraftRecipeJson);
        Assert.Equal(audits, await author.ArtimationAuditEvents.CountAsync());
        Assert.Single(await author.ArtimationConnectionVersions.ToArrayAsync());

        await author.GetService<IMigrator>().MigrateAsync(migrations[^1]);
        author.ChangeTracker.Clear();
        Assert.Empty(await author.ArtimationReferenceImages.ToArrayAsync());
        Assert.Empty(await author.ArtimationRecipeReferenceImageBindings.ToArrayAsync());
        var recoveredHistory = await new ArtimationRecorderTenantService(author, fixture.Recorder.Clock)
            .GetAsync(completed.SessionId, fixture.Recorder.Actor);
        Assert.False(recoveredHistory.LiveRequested);
        Assert.Equal(completed.CompiledRecipeJson, recoveredHistory.CompiledRecipeJson);
        Assert.Equal(completed.Snapshot.CompiledRecipeFingerprint, recoveredHistory.Snapshot.CompiledRecipeFingerprint);
        Assert.Equal(publishedJson, (await author.ArtimationVersions.SingleAsync()).RecipeJson);
        Assert.Equal(audits, await author.ArtimationAuditEvents.CountAsync());
        Assert.False(author.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task PostgreSql_late_provider_completion_after_persisted_abort_cannot_release_image_or_ready_audit()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        await using var fixture = await ArtimationReferenceImageAssetTests.Fixture.CreateAsync(database.Options);
        var admitted = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        var factory = new CompletionGateFactory(fixture.Factory, 1);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var completingDb = fixture.Recorder.Open();
        var completion = new ArtimationReferenceImageTenantService(completingDb, factory, fixture.Recorder.Clock)
            .CompleteAsync(fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken,
                "receipt-1", fixture.Recorder.Actor, deadline.Token);
        try
        {
            var providerRequest = await factory.WaitForCallAsync(0);
            Assert.Equal(fixture.Recorder.Actor.TargetOrganizationId, providerRequest.OrganizationId);
            Assert.Equal(admitted.ImageVersionId, providerRequest.UploadSessionId);
            await using var abortDb = fixture.Recorder.Open();
            var abortService = new ArtimationReferenceImageTenantService(abortDb, fixture.Factory, fixture.Recorder.Clock);
            var completing = await abortService.GetAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor);
            Assert.Equal("Completing", completing.State);
            Assert.NotEqual(admitted.ConcurrencyToken, completing.ConcurrencyToken);
            var aborted = await abortService.AbortAsync(fixture.RecipeId, admitted.ImageVersionId,
                completing.ConcurrencyToken, fixture.Recorder.Actor);
            Assert.Equal("Aborted", aborted.State);
            factory.Release(0);
            await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => completion);

            await using var verify = fixture.Recorder.Open();
            var row = await verify.ArtimationReferenceImages.SingleAsync();
            Assert.Equal("Aborted", row.State);
            Assert.Equal(aborted.ConcurrencyToken, row.ConcurrencyToken);
            Assert.Null(row.CompletedAtUtc);
            Assert.Null(row.ObjectVersion);
            Assert.Equal(1, fixture.Factory.Storage.CompleteCount);
            Assert.Equal(1, fixture.Factory.Storage.AbortCount);
            Assert.Equal(4, await verify.ArtimationAuditEvents.CountAsync());
            Assert.Equal(1, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.aborted"));
            Assert.Equal(0, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.ready"));
            await Assert.ThrowsAsync<ArtimationValidationException>(() =>
                new ArtimationReferenceImageTenantService(verify, fixture.Factory, fixture.Recorder.Clock)
                    .AuthorizeDownloadAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor));
        }
        finally
        {
            factory.Release(0);
            await ObserveForCleanupAsync(completion);
        }
    }

    [Fact]
    public async Task PostgreSql_concurrent_finalization_rejects_stale_response_and_commits_only_one_ready_audit()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        await using var fixture = await ArtimationReferenceImageAssetTests.Fixture.CreateAsync(database.Options);
        var admitted = await fixture.AdmitAsync();
        fixture.Factory.Storage.Upload(admitted.ImageVersionId, fixture.Png);
        var factory = new CompletionGateFactory(fixture.Factory, 2);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var firstDb = fixture.Recorder.Open();
        await using var secondDb = fixture.Recorder.Open();
        var first = new ArtimationReferenceImageTenantService(firstDb, factory, fixture.Recorder.Clock)
            .CompleteAsync(fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken,
                "receipt-1", fixture.Recorder.Actor, deadline.Token);
        Task<ArtimationReferenceImageState>? second = null;
        try
        {
            await factory.WaitForCallAsync(0);
            var secondService = new ArtimationReferenceImageTenantService(secondDb, factory, fixture.Recorder.Clock);
            var completing = await secondService.GetAsync(fixture.RecipeId, admitted.ImageVersionId, fixture.Recorder.Actor);
            Assert.Equal("Completing", completing.State);
            await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => secondService.CompleteAsync(fixture.RecipeId,
                admitted.ImageVersionId, admitted.ConcurrencyToken, "receipt-1", fixture.Recorder.Actor));
            Assert.Equal(1, fixture.Factory.Storage.CompleteCount);
            second = secondService.CompleteAsync(fixture.RecipeId, admitted.ImageVersionId, completing.ConcurrencyToken,
                "receipt-1", fixture.Recorder.Actor, deadline.Token);
            await factory.WaitForCallAsync(1);
            factory.Release(1);
            var ready = await second;
            Assert.Equal("Ready", ready.State);
            factory.Release(0);
            await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => first);

            await using var verify = fixture.Recorder.Open();
            var row = await verify.ArtimationReferenceImages.SingleAsync();
            Assert.Equal("Ready", row.State);
            Assert.Equal(ready.ConcurrencyToken, row.ConcurrencyToken);
            Assert.Equal("immutable-object-v1", row.ObjectVersion);
            Assert.NotNull(row.CompletedAtUtc);
            Assert.Equal(4, await verify.ArtimationAuditEvents.CountAsync());
            Assert.Equal(1, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.ready"));
            Assert.Equal(0, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.aborted"));
            var retry = await new ArtimationReferenceImageTenantService(verify, fixture.Factory, fixture.Recorder.Clock)
                .CompleteAsync(fixture.RecipeId, admitted.ImageVersionId, admitted.ConcurrencyToken,
                    "receipt-1", fixture.Recorder.Actor);
            Assert.Equal(ready.ConcurrencyToken, retry.ConcurrencyToken);
            Assert.Equal(2, fixture.Factory.Storage.CompleteCount);
            Assert.Equal(1, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.ready"));
        }
        finally
        {
            factory.Release(0);
            factory.Release(1);
            await ObserveForCleanupAsync(first);
            if (second is not null) await ObserveForCleanupAsync(second);
        }
    }

    [Fact]
    public async Task PostgreSql_late_begin_response_after_abort_recovers_exact_session_without_orphan_or_upload_authority()
    {
        if (!Required) return;
        await using var database = await ArtimationRecorderPostgreSqlTests.Database.CreateAsync();
        await using var fixture = await ArtimationReferenceImageAssetTests.Fixture.CreateAsync(database.Options);
        var factory = new BeginGateFactory(fixture.Factory);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var admittingDb = fixture.Recorder.Open();
        var admission = new ArtimationReferenceImageTenantService(admittingDb, factory, fixture.Recorder.Clock)
            .AdmitAsync(fixture.RecipeId, fixture.Recording.SessionId, fixture.RequestId,
                fixture.Recording.ConcurrencyToken, "recorded-0001", fixture.Png, fixture.Recorder.Actor, deadline.Token);
        try
        {
            var initialRequest = await factory.WaitForBeginAsync();
            await using var abortDb = fixture.Recorder.Open();
            var abortService = new ArtimationReferenceImageTenantService(abortDb, factory, fixture.Recorder.Clock);
            var created = await abortService.GetAsync(fixture.RecipeId, initialRequest.UploadSessionId, fixture.Recorder.Actor);
            Assert.Equal("Created", created.State);
            Assert.Null((await abortDb.ArtimationReferenceImages.SingleAsync()).ProviderSessionId);
            var aborted = await abortService.AbortAsync(fixture.RecipeId, created.ImageVersionId,
                created.ConcurrencyToken, fixture.Recorder.Actor);
            Assert.Equal("Aborted", aborted.State);
            Assert.Equal(initialRequest, factory.RecoveryRequest);
            Assert.Equal(new AbortedStorageSession(initialRequest.OrganizationId, initialRequest.UploadSessionId,
                initialRequest.UploadSessionId.ToString("N"), initialRequest.StorageObjectKey), factory.Aborted);
            Assert.Equal(new ArtifactObjectStorageDeleteRequest(initialRequest.OrganizationId, initialRequest.StorageObjectKey,
                initialRequest.ExpectedBytes, initialRequest.ExpectedSha256), factory.Deleted);
            factory.Release();
            await Assert.ThrowsAsync<ArtimationConcurrencyException>(() => admission);

            await using var verify = fixture.Recorder.Open();
            var row = await verify.ArtimationReferenceImages.SingleAsync();
            Assert.Equal(created.ImageVersionId, row.Id);
            Assert.Equal("Aborted", row.State);
            Assert.Equal(aborted.ConcurrencyToken, row.ConcurrencyToken);
            Assert.Null(row.ProviderSessionId);
            Assert.Null(row.CompletedAtUtc);
            Assert.Equal(2, fixture.Factory.Storage.BeginCount);
            Assert.Equal(1, fixture.Factory.Storage.AbortCount);
            Assert.Equal(0, fixture.Factory.Storage.AuthorizeCount);
            Assert.Equal(4, await verify.ArtimationAuditEvents.CountAsync());
            Assert.Equal(1, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.aborted"));
            Assert.Equal(0, await verify.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.reference_image.ready"));
            var service = new ArtimationReferenceImageTenantService(verify, fixture.Factory, fixture.Recorder.Clock);
            await Assert.ThrowsAsync<ArtimationValidationException>(() => service.AuthorizeUploadAsync(fixture.RecipeId,
                row.Id, aborted.ConcurrencyToken, fixture.Recorder.Actor));
            await Assert.ThrowsAsync<ArtimationValidationException>(() => service.AuthorizeDownloadAsync(fixture.RecipeId,
                row.Id, fixture.Recorder.Actor));
            Assert.Equal(0, fixture.Factory.Storage.AuthorizeCount);
        }
        finally
        {
            factory.Release();
            await ObserveForCleanupAsync(admission);
        }
    }
    private static string DuplicateSql(string requestSql, string ordinalSql, string keySql) => $$"""
        INSERT INTO artimation_reference_images
          ("Id","RequestId","OwnerOrganizationId","RecipeDefinitionId","RecordingSessionId","CreatedByUserId",
           "CaptureOrdinal","NodeId","VersionJson","VersionFingerprint","Bytes","Sha256","Width","Height",
           "StorageBindingId","StorageBindingFingerprint","StorageObjectKey","ProviderSessionId","ProviderETag",
           "ObjectVersion","State","ConcurrencyToken","CreatedAtUtc","ExpiresAtUtc","CompletedAtUtc")
        SELECT gen_random_uuid(),{{requestSql}},"OwnerOrganizationId","RecipeDefinitionId","RecordingSessionId","CreatedByUserId",
           {{ordinalSql}},"NodeId","VersionJson","VersionFingerprint","Bytes","Sha256","Width","Height",
           "StorageBindingId","StorageBindingFingerprint",{{keySql}},"ProviderSessionId","ProviderETag",
           "ObjectVersion","State","ConcurrencyToken","CreatedAtUtc","ExpiresAtUtc","CompletedAtUtc"
        FROM artimation_reference_images
        """;

    private static async Task ObserveForCleanupAsync(Task operation)
    {
        // Release and observe background work before disposing its context, even after a failed assertion.
        // Assertions above are responsible for checking the expected completion result.
        try { await operation; }
        catch { }
    }

    private sealed class CompletionGateFactory : IArtifactObjectStorageBindingSessionFactory
    {
        private readonly ArtimationReferenceImageAssetTests.Factory _inner;
        private readonly CompletionGateStorage _storage;
        public CompletionGateFactory(ArtimationReferenceImageAssetTests.Factory inner, int calls)
        {
            _inner = inner;
            _storage = new(inner.Storage, calls);
        }
        public Task<ArtifactObjectStorageCompletionRequest> WaitForCallAsync(int index) =>
            _storage.Gates[index].Entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release(int index) => _storage.Gates[index].Released.TrySetResult(true);
        public async Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid organizationId,
            CancellationToken cancellationToken = default) =>
            (await _inner.OpenCurrentAsync(organizationId, cancellationToken)) with { Storage = _storage };
        public async Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid organizationId, Guid bindingId,
            string fingerprint, CancellationToken cancellationToken = default) =>
            (await _inner.OpenRegisteredAsync(organizationId, bindingId, fingerprint, cancellationToken)) with { Storage = _storage };
    }

    private sealed class CompletionGate
    {
        public TaskCompletionSource<ArtifactObjectStorageCompletionRequest> Entered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Released { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed class CompletionGateStorage(IArtifactObjectStorage inner, int calls) : IArtifactObjectStorage
    {
        private int _completions;
        public CompletionGate[] Gates { get; } = Enumerable.Range(0, calls).Select(_ => new CompletionGate()).ToArray();
        public Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default) => inner.BeginAsync(request, cancellationToken);
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default) => inner.AuthorizePartAsync(request, cancellationToken);
        public async Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default)
        {
            var index = Interlocked.Increment(ref _completions) - 1;
            Assert.InRange(index, 0, Gates.Length - 1);
            // The provider has succeeded; only its response is withheld from the service.
            var stored = await inner.CompleteAsync(request, cancellationToken);
            Gates[index].Entered.TrySetResult(request);
            await Gates[index].Released.Task.WaitAsync(cancellationToken);
            return stored;
        }
        public Task AbortAsync(Guid organizationId, Guid uploadSessionId, string providerSessionId, string storageObjectKey,
            CancellationToken cancellationToken = default) =>
            inner.AbortAsync(organizationId, uploadSessionId, providerSessionId, storageObjectKey, cancellationToken);
        public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default) => inner.AuthorizeDownloadAsync(request, cancellationToken);
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default) => inner.DeleteAsync(request, cancellationToken);
    }

    private sealed record AbortedStorageSession(Guid OrganizationId, Guid UploadSessionId,
        string ProviderSessionId, string StorageObjectKey);

    private sealed class BeginGateFactory : IArtifactObjectStorageBindingSessionFactory
    {
        private readonly ArtimationReferenceImageAssetTests.Factory _inner;
        private readonly BeginGateStorage _storage;
        public BeginGateFactory(ArtimationReferenceImageAssetTests.Factory inner)
        {
            _inner = inner;
            _storage = new(inner.Storage);
        }
        public ArtifactObjectStorageSessionRequest? RecoveryRequest => _storage.RecoveryRequest;
        public AbortedStorageSession? Aborted => _storage.Aborted;
        public ArtifactObjectStorageDeleteRequest? Deleted => _storage.Deleted;
        public Task<ArtifactObjectStorageSessionRequest> WaitForBeginAsync() =>
            _storage.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15));
        public void Release() => _storage.Released.TrySetResult(true);
        public async Task<ArtifactObjectStorageBindingSession> OpenCurrentAsync(Guid organizationId,
            CancellationToken cancellationToken = default) =>
            (await _inner.OpenCurrentAsync(organizationId, cancellationToken)) with { Storage = _storage };
        public async Task<ArtifactObjectStorageBindingSession> OpenRegisteredAsync(Guid organizationId, Guid bindingId,
            string fingerprint, CancellationToken cancellationToken = default) =>
            (await _inner.OpenRegisteredAsync(organizationId, bindingId, fingerprint, cancellationToken)) with { Storage = _storage };
    }

    private sealed class BeginGateStorage(IArtifactObjectStorage inner) : IArtifactObjectStorage
    {
        private int _begins;
        public ArtifactObjectStorageSessionRequest? RecoveryRequest { get; private set; }
        public AbortedStorageSession? Aborted { get; private set; }
        public ArtifactObjectStorageDeleteRequest? Deleted { get; private set; }
        public TaskCompletionSource<ArtifactObjectStorageSessionRequest> Entered { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Released { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ArtifactObjectStorageSession> BeginAsync(ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default)
        {
            var index = Interlocked.Increment(ref _begins);
            var session = await inner.BeginAsync(request, cancellationToken);
            if (index == 1)
            {
                // Withhold the first receipt after the remote session exists.
                Entered.TrySetResult(request);
                await Released.Task.WaitAsync(cancellationToken);
            }
            else RecoveryRequest = request;
            return session;
        }
        public Task<ArtifactObjectStoragePartDestination> AuthorizePartAsync(ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default) => inner.AuthorizePartAsync(request, cancellationToken);
        public Task<ArtifactStoredObjectInfo> CompleteAsync(ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default) => inner.CompleteAsync(request, cancellationToken);
        public Task AbortAsync(Guid organizationId, Guid uploadSessionId, string providerSessionId, string storageObjectKey,
            CancellationToken cancellationToken = default)
        {
            Aborted = new(organizationId, uploadSessionId, providerSessionId, storageObjectKey);
            return inner.AbortAsync(organizationId, uploadSessionId, providerSessionId, storageObjectKey, cancellationToken);
        }
        public Task<ArtifactObjectStorageDownloadAuthorization> AuthorizeDownloadAsync(ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default) => inner.AuthorizeDownloadAsync(request, cancellationToken);
        public Task<ArtifactObjectStorageDeleteResult> DeleteAsync(ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
        {
            Deleted = request;
            return inner.DeleteAsync(request, cancellationToken);
        }
    }
}
