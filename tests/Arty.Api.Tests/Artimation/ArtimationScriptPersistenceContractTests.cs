using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScriptPersistenceContractTests
{
    [Fact]
    public void Script_entities_map_to_dedicated_tables()
    {
        using var db = CreateDb();

        Assert.Equal(
            "artimation_script_definitions",
            Table<ArtimationScriptDefinition>(db));

        Assert.Equal(
            "artimation_script_versions",
            Table<ArtimationScriptVersion>(db));

        Assert.Equal(
            "artimation_script_validation_snapshots",
            Table<ArtimationScriptValidationSnapshot>(db));

        Assert.Equal(
            "artimation_script_test_snapshots",
            Table<ArtimationScriptTestSnapshot>(db));
    }

    [Fact]
    public void Script_definition_uses_concurrency_token()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtimationScriptDefinition));

        var token =
            entity?.FindProperty(
                nameof(
                    ArtimationScriptDefinition
                        .ConcurrencyToken));

        Assert.NotNull(token);
        Assert.True(token!.IsConcurrencyToken);
    }

    [Fact]
    public void Published_versions_have_unique_version_and_publication_fingerprint()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(
                    ArtimationScriptVersion));

        Assert.NotNull(entity);

        var unique =
            entity!.GetIndexes()
                .Where(value => value.IsUnique)
                .Select(
                    value =>
                        string.Join(
                            ",",
                            value.Properties
                                .Select(
                                    property =>
                                        property.Name)))
                .ToArray();

        Assert.Contains(
            "ScriptDefinitionId,VersionNumber",
            unique);

        Assert.Contains(
            "ScriptDefinitionId,PublicationFingerprint",
            unique);
    }

    [Fact]
    public void Script_source_is_persisted_only_as_ciphertext_envelope_fields()
    {
        var properties =
            typeof(ArtimationScriptVersion)
                .GetProperties()
                .Select(value => value.Name)
                .ToArray();

        Assert.Contains(
            nameof(
                ArtimationScriptVersion
                    .ContentCiphertext),
            properties);

        Assert.Contains(
            nameof(
                ArtimationScriptVersion
                    .ContentProtectionKeyId),
            properties);

        Assert.Contains(
            nameof(
                ArtimationScriptVersion
                    .ContentProtectionAlgorithm),
            properties);

        Assert.DoesNotContain(
            "ScriptContent",
            properties);

        Assert.DoesNotContain(
            "Content",
            properties);
    }

    [Fact]
    public void Test_snapshot_pins_execution_connection_and_runner_provenance()
    {
        var properties =
            typeof(
                ArtimationScriptTestSnapshot)
                .GetProperties()
                .Select(value => value.Name)
                .ToHashSet(
                    StringComparer.Ordinal);

        foreach (var required in new[]
        {
            "ExecutionId",
            "TargetOrganizationId",
            "ConnectionId",
            "ConnectionVersionId",
            "ConnectionFingerprint",
            "RunnerInstanceId",
            "RunnerType",
            "RunnerApplicationVersion",
            "RunnerBuildSha256",
            "RuntimeEngine",
            "OutputManifestFingerprint"
        })
        {
            Assert.Contains(
                required,
                properties);
        }
    }

    private static string? Table<TEntity>(
        TenantDbContext db)
        where TEntity : class =>
        db.Model
            .FindEntityType(typeof(TEntity))
            ?.GetTableName();

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString("N"))
                .Options;

        return new TenantDbContext(options);
    }
}