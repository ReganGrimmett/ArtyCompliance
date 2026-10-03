using Arty.Application.Artimation.Windows;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationScriptTenantServiceTests
{
    [Fact]
    public async Task Draft_round_trip_uses_ciphertext_storage()
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);

        var entity =
            await db.ArtimationScriptDefinitions
                .SingleAsync(
                    value =>
                        value.Id == setup.State.Id);

        Assert.Equal(
            Draft().Content,
            setup.Draft.Draft.Content);

        Assert.NotEqual(
            Draft().Content,
            entity.DraftContentCiphertext);
    }

    [Fact]
    public async Task Validation_snapshot_seals_current_draft()
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);

        var validation =
            await setup.Service.ValidateDraftAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    setup.Actor));

        Assert.True(validation.Succeeded);
        Assert.Equal(
            setup.Draft.DraftFingerprint,
            validation.DraftFingerprint);
        Assert.Equal(
            64,
            validation.SnapshotFingerprint.Length);
    }

    [Fact]
    public async Task Publish_requires_a_test_snapshot()
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);

        var validation =
            await setup.Service.ValidateDraftAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    setup.Actor));

        await Assert.ThrowsAsync<
            ArtimationNotFoundException>(
                () =>
                    setup.Service.PublishAsync(
                        new(
                            setup.State.Id,
                            setup.State.ConcurrencyToken,
                            validation.Id,
                            Guid.NewGuid(),
                            setup.Actor)));
    }

    [Fact]
    public async Task Successful_test_allows_publish_and_source_round_trip()
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);

        var validation =
            await setup.Service.ValidateDraftAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    setup.Actor));

        var test =
            await setup.Service.RecordTestSnapshotAsync(
                TestCommand(
                    setup,
                    validation.Id));

        var published =
            await setup.Service.PublishAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    validation.Id,
                    test.Id,
                    setup.Actor));

        var source =
            await setup.Service.GetPublishedSourceAsync(
                published.ScriptDefinitionId,
                published.ScriptVersionId,
                setup.Actor);

        Assert.Equal(1, published.VersionNumber);
        Assert.Equal(
            Draft().Content,
            source.Content);
    }

    [Fact]
    public async Task Changed_draft_invalidates_old_validation_and_test()
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);

        var validation =
            await setup.Service.ValidateDraftAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    setup.Actor));

        var test =
            await setup.Service.RecordTestSnapshotAsync(
                TestCommand(
                    setup,
                    validation.Id));

        var changed =
            await setup.Service.SaveDraftAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    Draft() with
                    {
                        Content =
                            Draft().Content +
                            "`n# changed"
                    },
                    setup.Actor));

        await Assert.ThrowsAsync<
            ArtimationPolicyException>(
                () =>
                    setup.Service.PublishAsync(
                        new(
                            changed.Id,
                            changed.ConcurrencyToken,
                            validation.Id,
                            test.Id,
                            setup.Actor)));
    }

    [Fact]
    public async Task Test_manifest_must_match_declared_outputs()
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);

        var validation =
            await setup.Service.ValidateDraftAsync(
                new(
                    setup.State.Id,
                    setup.State.ConcurrencyToken,
                    setup.Actor));

        var command =
            TestCommand(
                setup,
                validation.Id) with
            {
                OutputManifestJson =
                    """
                    {
                      "outputs": [
                        {
                          "key": "wrong",
                          "kind": "file",
                          "fileName": "bad.csv",
                          "contentType": "text/csv",
                          "bytes": 1,
                          "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
                        }
                      ]
                    }
                    """
            };

        await Assert.ThrowsAsync<
            ArtimationPolicyException>(
                () =>
                    setup.Service.RecordTestSnapshotAsync(
                        command));
    }

    [Theory]
    [InlineData("root", true)]
    [InlineData("root", false)]
    [InlineData("output", true)]
    [InlineData("output", false)]
    [InlineData("duplicate-root", true)]
    [InlineData("duplicate-root", false)]
    [InlineData("duplicate-output", true)]
    [InlineData("duplicate-output", false)]
    public async Task Test_manifest_rejects_undeclared_or_ambiguous_fields_before_persistence(
        string shape, bool succeeded)
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);
        var validation = await setup.Service.ValidateDraftAsync(
            new(setup.State.Id, setup.State.ConcurrencyToken, setup.Actor));
        const string sensitive = "sensitive-content-must-not-be-retained";
        var manifest = Manifest();
        var malformed = shape switch
        {
            "root" => manifest.Insert(manifest.IndexOf('{') + 1,
                "\"scriptContent\":\"" + sensitive + "\","),
            "output" => manifest.Replace("\"key\":", "\"credential\":\"" + sensitive + "\",\"key\":"),
            "duplicate-root" => manifest.Insert(manifest.IndexOf('{') + 1,
                "\"outputs\":[{\"credential\":\"" + sensitive + "\"}],"),
            "duplicate-output" => manifest.Replace("\"sha256\":",
                "\"sha256\":\"" + sensitive + "\",\"sha256\":"),
            _ => throw new InvalidOperationException(shape)
        };
        var exception = await Assert.ThrowsAsync<ArtimationPolicyException>(
            () => setup.Service.RecordTestSnapshotAsync(
                TestCommand(setup, validation.Id) with
                {
                    OutputManifestJson = malformed,
                    Succeeded = succeeded,
                    FailureCode = succeeded ? null : "artimation.script.test.runner_failed"
                }));
        Assert.Equal("artimation.script.test.manifest_fields_invalid", exception.Code);
        Assert.DoesNotContain(sensitive, exception.Message);
        Assert.Empty(await db.ArtimationScriptTestSnapshots.ToArrayAsync());
    }

    [Theory]
    [InlineData(ArtimationScriptOutputKinds.Json, false)]
    [InlineData(ArtimationScriptOutputKinds.Json, true)]
    [InlineData(ArtimationScriptOutputKinds.Metadata, false)]
    [InlineData(ArtimationScriptOutputKinds.Metadata, true)]
    public async Task Typed_manifest_metadata_must_match_the_runtime_output_contract(
        string kind, bool tamperContentType)
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db, kind);
        var validation = await setup.Service.ValidateDraftAsync(
            new(setup.State.Id, setup.State.ConcurrencyToken, setup.Actor));
        var fileName = kind == ArtimationScriptOutputKinds.Json ? "users.json" : "users.metadata.json";
        var manifest = Manifest().Replace("\"file\"", "\"" + kind + "\"")
            .Replace("Entra_Users.csv", fileName).Replace("text/csv", "application/json");
        var unsafeManifest = tamperContentType
            ? manifest.Replace("application/json", "sensitive-content-must-not-be-retained")
            : manifest.Replace(fileName, "sensitive-content-must-not-be-retained");
        var exception = await Assert.ThrowsAsync<ArtimationPolicyException>(
            () => setup.Service.RecordTestSnapshotAsync(
                TestCommand(setup, validation.Id) with { OutputManifestJson = unsafeManifest }));
        Assert.Equal("artimation.script.test.manifest_contract_mismatch", exception.Code);
        Assert.Empty(await db.ArtimationScriptTestSnapshots.ToArrayAsync());

        var snapshot = await setup.Service.RecordTestSnapshotAsync(
            TestCommand(setup, validation.Id) with { OutputManifestJson = manifest });
        Assert.True(snapshot.Succeeded);
        Assert.Contains(fileName, snapshot.OutputManifestJson);
    }

    [Theory]
    [InlineData("Bearer synthetic-diagnostic-marker", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData("password=synthetic-diagnostic-marker", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData("unknown.runtime.code", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData("script line\nsynthetic-diagnostic-marker", ArtimationScriptDiagnosticRules.RunnerFailed)]
    [InlineData(WindowsPowerShellFailureCodes.Timeout, WindowsPowerShellFailureCodes.Timeout)]
    [InlineData(WindowsPowerShellFailureCodes.ProcessFailed, WindowsPowerShellFailureCodes.ProcessFailed)]
    [InlineData(ArtimationScriptDiagnosticRules.Cancelled, ArtimationScriptDiagnosticRules.Cancelled)]
    [InlineData(ArtimationScriptDiagnosticRules.RunnerFailed, ArtimationScriptDiagnosticRules.RunnerFailed)]
    public async Task Failed_snapshot_retains_only_fixed_diagnostic_codes(string supplied, string expected)
    {
        await using var db = CreateDb();
        var setup = await CreateSavedAsync(db);
        var validation = await setup.Service.ValidateDraftAsync(
            new(setup.State.Id, setup.State.ConcurrencyToken, setup.Actor));
        var state = await setup.Service.RecordTestSnapshotAsync(
            TestCommand(setup, validation.Id) with
            {
                Succeeded = false, OutputManifestJson = """{"outputs":[]}""", FailureCode = supplied
            });
        Assert.False(state.Succeeded);
        Assert.Equal(expected, state.FailureCode);
        var persisted = await db.ArtimationScriptTestSnapshots.SingleAsync();
        Assert.Equal(expected, persisted.FailureCode);
        Assert.DoesNotContain("synthetic-diagnostic-marker", System.Text.Json.JsonSerializer.Serialize(state));
    }
    private static async Task<SavedSetup>
        CreateSavedAsync(
            TenantDbContext db,
            string outputKind = ArtimationScriptOutputKinds.File,
            string sourceType = ArtimationRecipeSourceTypes.Provider)
    {
        var owner = Guid.NewGuid();
        var actor = Actor(owner);

        var service =
            new ArtimationScriptTenantService(
                db,
                new DeterministicProtector());

        var created =
            await service.CreateAsync(
                new(
                    "entra-users-export",
                    sourceType,
                    owner,
                    actor));

        var saved =
            await service.SaveDraftAsync(
                new(
                    created.Id,
                    created.ConcurrencyToken,
                    Draft(outputKind),
                    actor));

        var draft =
            await service.GetDraftAsync(
                saved.Id,
                actor);

        return new(
            service,
            actor,
            saved,
            draft);
    }

    private static RecordArtimationScriptTestSnapshotCommand
        TestCommand(
            SavedSetup setup,
            Guid validationSnapshotId)
    {
        return new(
            setup.State.Id,
            setup.State.ConcurrencyToken,
            validationSnapshotId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Hash('c'),
            Guid.NewGuid(),
            ArtimationRunnerTypes.Windows,
            "1.0.0",
            Hash('b'),
            ArtimationScriptRuntimeEngines.PowerShell7,
            true,
            Manifest(),
            null,
            setup.Actor);
    }

    private static string Manifest()
    {
        return
            """
            {
              "outputs": [
                {
                  "key": "users",
                  "kind": "file",
                  "fileName": "Entra_Users.csv",
                  "contentType": "text/csv",
                  "bytes": 128,
                  "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
                }
              ]
            }
            """;
    }

    private static ArtimationScriptDraft Draft(string outputKind = ArtimationScriptOutputKinds.File)
    {
        return new(
            "Entra Users Export",
            "Exports Entra users as CSV evidence.",
            ArtimationScriptRuntimeEngines.PowerShell7,
            "param([string]$TenantId)`n'Test'`n",
            new[]
            {
                new ArtimationScriptParameterDefinition(
                    "TenantId",
                    ArtimationScriptParameterValueTypes.String,
                    true)
            },
            new[]
            {
                new ArtimationScriptOutputDefinition(
                    "users",
                    outputKind,
                    true,
                    outputKind == ArtimationScriptOutputKinds.File ? "Entra_Users.csv" : null,
                    outputKind == ArtimationScriptOutputKinds.File ? "text/csv" : null)
            },
            Array.Empty<
                ArtimationScriptModuleRequirement>(),
            new[]
            {
                "powershell.core"
            });
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(options);
    }

    private static ArtimationActorContext Actor(
        Guid organizationId)
    {
        return new(
            Guid.NewGuid(),
            organizationId,
            organizationId,
            AccessPath.DirectMember.ToString(),
            null,
            null);
    }

    private static string Hash(
        char value)
    {
        return new string(value, 64);
    }

    private sealed record SavedSetup(
        ArtimationScriptTenantService Service,
        ArtimationActorContext Actor,
        ArtimationScriptDefinitionState State,
        ArtimationScriptDraftState Draft);

    private sealed class DeterministicProtector
        : IArtimationScriptContentProtector
    {
        public Task<ArtimationProtectedScriptContent>
            ProtectAsync(
                Guid ownerOrganizationId,
                Guid scriptDefinitionId,
                string purpose,
                string plaintext,
                CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new ArtimationProtectedScriptContent(
                    Convert.ToBase64String(
                        System.Text.Encoding.UTF8
                            .GetBytes(plaintext)),
                    "test-key",
                    ArtimationScriptContentProtectionAlgorithms
                        .Aes256Gcm));
        }

        public Task<string> UnprotectAsync(
            Guid ownerOrganizationId,
            Guid scriptDefinitionId,
            string purpose,
            string ciphertext,
            string keyId,
            string algorithm,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                System.Text.Encoding.UTF8
                    .GetString(
                        Convert.FromBase64String(
                            ciphertext)));
        }
    }
}