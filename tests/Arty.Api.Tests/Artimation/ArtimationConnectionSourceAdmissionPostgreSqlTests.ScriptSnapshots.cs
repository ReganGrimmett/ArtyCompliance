using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scripts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_script_validation_and_test_snapshot_seals_survive_fresh_reload_and_publication() => RunAsync(async (f, ct) =>
    {
        var setup = await CreateSnapshotScriptAsync(f, ct);
        Assert.Equal(0, setup.Validation.ValidatedAtUtc.Ticks % 10);
        ArtimationScriptTestSnapshotState test;
        await using (var recordDb = f.OpenTenant())
        {
            // Recording re-reads and verifies the exact persisted validation seal.
            var scripts = new ArtimationScriptTenantService(recordDb, new ScriptContentProtector());
            test = await scripts.RecordTestSnapshotAsync(setup.TestCommand, ct);
            Assert.Equal(0, test.TestedAtUtc.Ticks % 10);
        }
        ArtimationScriptPublishedVersionState published;
        await using (var publishDb = f.OpenTenant())
        {
            var validation = await publishDb.ArtimationScriptValidationSnapshots.AsNoTracking().SingleAsync(ct);
            var storedTest = await publishDb.ArtimationScriptTestSnapshots.AsNoTracking().SingleAsync(ct);
            Assert.Equal(setup.Validation.ValidatedAtUtc, validation.ValidatedAtUtc);
            Assert.Equal(DateTimeKind.Utc, validation.ValidatedAtUtc.Kind);
            Assert.Equal(setup.Validation.SnapshotFingerprint, validation.SnapshotFingerprint);
            Assert.Equal(test.TestedAtUtc, storedTest.TestedAtUtc);
            Assert.Equal(DateTimeKind.Utc, storedTest.TestedAtUtc.Kind);
            Assert.Equal(test.SnapshotFingerprint, storedTest.SnapshotFingerprint);
            Assert.Equal(f.Target, storedTest.TargetOrganizationId);
            Assert.Equal(f.RuntimeFingerprint, storedTest.ConnectionFingerprint);
            // Publication verifies both seals again from fresh AsNoTracking rows.
            var scripts = new ArtimationScriptTenantService(publishDb, new ScriptContentProtector());
            published = await scripts.PublishAsync(new(setup.Saved.Id, setup.Saved.ConcurrencyToken,
                setup.Validation.Id, test.Id, setup.Actor), ct);
        }
        await using var restart = f.OpenTenant();
        var source = await new ArtimationScriptTenantService(restart, new ScriptContentProtector())
            .GetPublishedSourceAsync(published.ScriptDefinitionId, published.ScriptVersionId, setup.Actor, ct);
        Assert.Equal(SnapshotScriptContent, source.Content);
        Assert.Equal(1, source.Version.VersionNumber);
        Assert.Equal(setup.Validation.Id, source.Version.ValidationSnapshotId);
        Assert.Equal(test.Id, source.Version.TestSnapshotId);
        Assert.Equal(published.PublicationFingerprint, source.Version.PublicationFingerprint);
        Assert.Single(await restart.ArtimationScriptVersions.AsNoTracking().ToArrayAsync(ct));
        Assert.Single(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.published").ToArrayAsync(ct));
    });

    [Theory]
    [InlineData("validation", "artimation.script.validation.integrity_failed")]
    [InlineData("test", "artimation.script.test.required")]
    public Task PostgreSql_script_sealed_snapshot_timestamp_tampering_still_denies_publication(string snapshot, string expectedCode) => RunAsync(async (f, ct) =>
    {
        var setup = await CreateSnapshotScriptAsync(f, ct);
        ArtimationScriptTestSnapshotState test;
        await using (var recordDb = f.OpenTenant())
            test = await new ArtimationScriptTenantService(recordDb, new ScriptContentProtector())
                .RecordTestSnapshotAsync(setup.TestCommand, ct);
        // Deliberately corrupt only this synthetic database through external SQL.
        // The production EF immutable-snapshot write invariant remains enabled.
        await using (var connection = await f.OpenConnectionAsync(true, ct))
        await using (var mutation = connection.CreateCommand())
        {
            mutation.CommandTimeout = 15;
            mutation.CommandText = snapshot == "validation"
                ? """UPDATE artimation_script_validation_snapshots SET "ValidatedAtUtc" = @timestamp WHERE "Id" = @id"""
                : """UPDATE artimation_script_test_snapshots SET "TestedAtUtc" = @timestamp WHERE "Id" = @id""";
            mutation.Parameters.AddWithValue("timestamp", (snapshot == "validation"
                ? setup.Validation.ValidatedAtUtc : test.TestedAtUtc).AddTicks(10));
            mutation.Parameters.AddWithValue("id", snapshot == "validation" ? setup.Validation.Id : test.Id);
            Assert.Equal(1, await mutation.ExecuteNonQueryAsync(ct));
        }
        await using (var publishDb = f.OpenTenant())
        {
            var scripts = new ArtimationScriptTenantService(publishDb, new ScriptContentProtector());
            var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => scripts.PublishAsync(
                new(setup.Saved.Id, setup.Saved.ConcurrencyToken, setup.Validation.Id, test.Id, setup.Actor), ct));
            Assert.Equal(expectedCode, error.Code);
        }
        await using var restart = f.OpenTenant();
        var definition = await restart.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(ct);
        Assert.Equal(setup.Saved.ConcurrencyToken, definition.ConcurrencyToken);
        Assert.Null(definition.CurrentPublishedVersionNumber);
        Assert.NotNull(definition.DraftContentCiphertext);
        Assert.Empty(await restart.ArtimationScriptVersions.AsNoTracking().ToArrayAsync(ct));
        Assert.Empty(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.published").ToArrayAsync(ct));
        var persistedValidation = await restart.ArtimationScriptValidationSnapshots.AsNoTracking().SingleAsync(ct);
        var persistedTest = await restart.ArtimationScriptTestSnapshots.AsNoTracking().SingleAsync(ct);
        Assert.Equal(setup.Validation.SnapshotFingerprint, persistedValidation.SnapshotFingerprint);
        Assert.Equal(test.SnapshotFingerprint, persistedTest.SnapshotFingerprint);
        Assert.Equal(setup.Validation.ValidatedAtUtc.AddTicks(snapshot == "validation" ? 10 : 0), persistedValidation.ValidatedAtUtc);
        Assert.Equal(test.TestedAtUtc.AddTicks(snapshot == "test" ? 10 : 0), persistedTest.TestedAtUtc);
    });

    private const string SnapshotScriptContent = "param([guid]$TenantId)\n# synthetic-seal-roundtrip\n";
    private sealed record SnapshotScriptSetup(ArtimationActorContext Actor,
        ArtimationScriptDefinitionState Saved, ArtimationScriptValidationSnapshotState Validation,
        RecordArtimationScriptTestSnapshotCommand TestCommand);

    private static async Task<SnapshotScriptSetup> CreateSnapshotScriptAsync(Fixture f, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        var actor = new ArtimationActorContext(Guid.NewGuid(), f.Target, f.Target, "DirectMember", null, null);
        var scripts = new ArtimationScriptTenantService(db, new ScriptContentProtector());
        var created = await scripts.CreateAsync(new("snapshot-roundtrip-script", ArtimationRecipeSourceTypes.Organization, f.Target, actor), ct);
        var draft = new ArtimationScriptDraft("Synthetic immutable seals", null,
            ArtimationScriptRuntimeEngines.WindowsPowerShell51, SnapshotScriptContent,
            [new ArtimationScriptParameterDefinition("TenantId", ArtimationScriptParameterValueTypes.Guid, true)],
            [new ArtimationScriptOutputDefinition("users", ArtimationScriptOutputKinds.File, true, "Entra_Users.csv", "text/csv")],
            [], ["powershell.core"]);
        var saved = await scripts.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, draft, actor), ct);
        var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, actor), ct);
        var manifest = JsonSerializer.Serialize(new
        {
            outputs = new[] { new { key = "users", kind = ArtimationScriptOutputKinds.File, fileName = "Entra_Users.csv", contentType = "text/csv",
                bytes = 128, sha256 = ArtimationFingerprint.ComputeObject(new { Output = "synthetic-csv" }) } }
        });
        var command = new RecordArtimationScriptTestSnapshotCommand(saved.Id, saved.ConcurrencyToken,
            validation.Id, Guid.NewGuid(), f.Target, f.RuntimeId, f.RuntimeVersionId, f.RuntimeFingerprint,
            Guid.NewGuid(), ArtimationRunnerTypes.Windows, "source.acceptance",
            ArtimationFingerprint.ComputeObject(new { Build = "synthetic-seal-runner" }),
            draft.RuntimeEngine, true, manifest, null, actor);
        return new(actor, saved, validation, command);
    }
}