using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScriptRuntimeSourceTests
{
    [Fact]
    public async Task Exact_published_source_is_resolved_without_human_source_authority()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        var source =
            await fixture.Service
                .GetPublishedExecutionSourceAsync(
                    fixture.Owner,
                    fixture.Definition.Id,
                    fixture.Version.Id);

        Assert.Equal(
            fixture.Version.Id,
            source.Version.ScriptVersionId);

        Assert.Equal(
            fixture.Content,
            source.Content);
    }

    [Fact]
    public async Task Different_owner_cannot_resolve_runtime_source()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        await Assert.ThrowsAsync<
            ArtimationNotFoundException>(
                () =>
                    fixture.Service
                        .GetPublishedExecutionSourceAsync(
                            Guid.NewGuid(),
                            fixture.Definition.Id,
                            fixture.Version.Id));
    }

    [Fact]
    public async Task Retired_script_cannot_authorize_new_runtime_source()
    {
        await using var fixture =
            await Fixture.CreateAsync();

        fixture.Definition.Status =
            ArtimationLifecycleStatuses.Retired;

        await fixture.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<
            ArtimationPolicyException>(
                () =>
                    fixture.Service
                        .GetPublishedExecutionSourceAsync(
                            fixture.Owner,
                            fixture.Definition.Id,
                            fixture.Version.Id));
    }

    private sealed class Fixture
        : IAsyncDisposable
    {
        public required TenantDbContext Db { get; init; }

        public required Guid Owner { get; init; }

        public required ArtimationScriptDefinition
            Definition { get; init; }

        public required ArtimationScriptVersion
            Version { get; init; }

        public required string Content { get; init; }

        public required ArtimationScriptTenantService
            Service { get; init; }

        public static async Task<Fixture>
            CreateAsync()
        {
            var options =
                new DbContextOptionsBuilder<
                        TenantDbContext>()
                    .UseInMemoryDatabase(
                        Guid.NewGuid()
                            .ToString("N"))
                    .Options;

            var db =
                new TenantDbContext(
                    options);

            var owner =
                Guid.NewGuid();

            const string content =
                "param([guid]$TenantId)`n";

            var draft =
                new ArtimationScriptDraft(
                    "Entra Users Export",
                    null,
                    ArtimationScriptRuntimeEngines
                        .WindowsPowerShell51,
                    content,
                    new[]
                    {
                        new ArtimationScriptParameterDefinition(
                            "TenantId",
                            ArtimationScriptParameterValueTypes.Guid,
                            true)
                    },
                    new[]
                    {
                        new ArtimationScriptOutputDefinition(
                            "users",
                            ArtimationScriptOutputKinds.File,
                            true,
                            "Entra_Users.csv",
                            "text/csv")
                    },
                    Array.Empty<
                        ArtimationScriptModuleRequirement>(),
                    new[]
                    {
                        "powershell.core"
                    });

            var seal =
                ArtimationScriptRules.Seal(
                    draft);

            var definition =
                new ArtimationScriptDefinition
                {
                    Key =
                        "entra-users-export",
                    SourceType =
                        ArtimationRecipeSourceTypes.Provider,
                    OwnerOrganizationId =
                        owner,
                    Status =
                        ArtimationLifecycleStatuses.Published,
                    CurrentPublishedVersionNumber =
                        1,
                    ConcurrencyToken =
                        Guid.NewGuid(),
                    CreatedByUserId =
                        Guid.NewGuid(),
                    UpdatedByUserId =
                        Guid.NewGuid(),
                    CreatedAtUtc =
                        DateTime.UtcNow,
                    UpdatedAtUtc =
                        DateTime.UtcNow
                };

            var protector =
                new TestProtector();

            var protectedContent =
                await protector.ProtectAsync(
                    owner,
                    definition.Id,
                    "version:1",
                    content);

            var version =
                new ArtimationScriptVersion
                {
                    ScriptDefinitionId =
                        definition.Id,
                    VersionNumber =
                        1,
                    Name =
                        draft.Name,
                    Description =
                        draft.Description,
                    RuntimeEngine =
                        draft.RuntimeEngine,
                    ContentCiphertext =
                        protectedContent.Ciphertext,
                    ContentProtectionKeyId =
                        protectedContent.KeyId,
                    ContentProtectionAlgorithm =
                        protectedContent.Algorithm,
                    ContentSha256 =
                        seal.ContentSha256,
                    ParametersJson =
                        JsonSerializer.Serialize(
                            seal.Draft.Parameters),
                    OutputsJson =
                        JsonSerializer.Serialize(
                            seal.Draft.Outputs),
                    RequiredModulesJson =
                        JsonSerializer.Serialize(
                            seal.Draft.RequiredModules),
                    RequiredRunnerCapabilitiesJson =
                        JsonSerializer.Serialize(
                            seal.Draft
                                .RequiredRunnerCapabilities),
                    ContractFingerprint =
                        seal.ContractFingerprint,
                    PublicationFingerprint =
                        Hash('a'),
                    ValidationSnapshotId =
                        Guid.NewGuid(),
                    TestSnapshotId =
                        Guid.NewGuid(),
                    PublishedByUserId =
                        Guid.NewGuid(),
                    PublishedAtUtc =
                        DateTime.UtcNow
                };

            db.AddRange(
                definition,
                version);

            await db.SaveChangesAsync();

            return new Fixture
            {
                Db =
                    db,
                Owner =
                    owner,
                Definition =
                    definition,
                Version =
                    version,
                Content =
                    content,
                Service =
                    new ArtimationScriptTenantService(
                        db,
                        protector)
            };
        }

        public ValueTask DisposeAsync() =>
            Db.DisposeAsync();

        private static string Hash(
            char value) =>
            new(value, 64);
    }

    private sealed class TestProtector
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
                        Encoding.UTF8.GetBytes(
                            plaintext)),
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
                Encoding.UTF8.GetString(
                    Convert.FromBase64String(
                        ciphertext)));
        }
    }
}