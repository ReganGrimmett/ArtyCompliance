using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationPersistenceInvariantTests
{
    [Fact]
    public async Task Published_recipe_version_is_immutable()
    {
        await using var db =
            CreateDb();

        var definition =
            CreateDefinition();

        var version =
            CreateVersion(
                definition);

        db.AddRange(
            definition,
            version);

        await db.SaveChangesAsync();

        version.Name =
            "Changed";

        Assert.Throws<
            InvalidOperationException>(
                () =>
                    db.SaveChanges());
    }

    [Fact]
    public async Task Connection_version_is_immutable()
    {
        await using var db =
            CreateDb();

        var connection =
            CreateConnection();

        var version =
            CreateConnectionVersion(
                connection);

        db.AddRange(
            connection,
            version);

        await db.SaveChangesAsync();

        version.CloudEnvironment =
            "GCCHigh";

        Assert.Throws<
            InvalidOperationException>(
                () =>
                    db.SaveChanges());
    }

    [Fact]
    public async Task Execution_binding_is_immutable()
    {
        await using var db =
            CreateDb();

        var definition =
            CreateArtifactDefinition();

        var artifactVersion =
            CreateArtifactVersion(
                definition);

        var connection =
            CreateConnection();

        var connectionVersion =
            CreateConnectionVersion(
                connection);

        db.AddRange(
            definition,
            artifactVersion,
            connection,
            connectionVersion);

        await db.SaveChangesAsync();

        var binding =
            CreateBinding(
                definition,
                artifactVersion,
                connection,
                connectionVersion);

        db.ArtimationExecutionBindings.Add(
            binding);

        await db.SaveChangesAsync();

        binding.CloudEnvironment =
            "GCCHigh";

        Assert.Throws<
            InvalidOperationException>(
                () =>
                    db.SaveChanges());
    }

    [Fact]
    public async Task Artimation_audit_is_append_only()
    {
        await using var db =
            CreateDb();

        var audit =
            new ArtimationAuditEvent
            {
                EventType =
                    "artimation.test",
                ActorOrganizationId =
                    Guid.NewGuid(),
                TargetOrganizationId =
                    Guid.NewGuid(),
                AccessPath =
                    "DirectMember",
                MetadataJson =
                    "{}"
            };

        db.ArtimationAuditEvents.Add(audit);

        await db.SaveChangesAsync();

        audit.MetadataJson =
            """{"changed":true}""";

        Assert.Throws<
            InvalidOperationException>(
                () =>
                    db.SaveChanges());
    }

    [Fact]
    public async Task Published_definition_identity_is_immutable()
    {
        await using var db =
            CreateDb();

        var definition =
            CreateDefinition();

        definition.CurrentPublishedVersionNumber =
            1;

        db.ArtimationDefinitions.Add(
            definition);

        await db.SaveChangesAsync();

        definition.Key =
            "changed.key";

        Assert.Throws<
            InvalidOperationException>(
                () =>
                    db.SaveChanges());
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "artimation-invariants-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(options);
    }

    private static ArtimationDefinition CreateDefinition()
    {
        return new ArtimationDefinition
        {
            Key =
                "provider.recipe",
            SourceType =
                "Provider",
            OwnerOrganizationId =
                Guid.NewGuid(),
            Status =
                "Published",
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static ArtimationVersion CreateVersion(
        ArtimationDefinition definition)
    {
        return new ArtimationVersion
        {
            ArtimationDefinitionId =
                definition.Id,
            VersionNumber =
                1,
            Name =
                "Recipe",
            SchemaVersion =
                1,
            RunnerType =
                "Web",
            ServiceType =
                "microsoft.graph",
            RecipeJson =
                "{}",
            SupportedCloudEnvironmentsJson =
                """["Commercial"]""",
            DestinationHostsJson =
                """["portal.example.com"]""",
            Fingerprint =
                new string('a', 64)
        };
    }

    private static ArtimationConnection CreateConnection()
    {
        return new ArtimationConnection
        {
            TargetOrganizationId =
                Guid.NewGuid(),
            Key =
                "graph",
            ServiceType =
                "microsoft.graph",
            Status =
                "Active",
            CurrentPublishedVersionNumber =
                1,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static ArtimationConnectionVersion
        CreateConnectionVersion(
            ArtimationConnection connection)
    {
        return new ArtimationConnectionVersion
        {
            ArtimationConnectionId =
                connection.Id,
            VersionNumber =
                1,
            CloudEnvironment =
                "Commercial",
            AuthenticationMode =
                "ApplicationOAuth",
            CredentialReference =
                "secretref:keyvault:test",
            ApprovedHostsJson =
                """["portal.example.com"]""",
            ApprovedScopesJson =
                "[]",
            ApprovedFileRootsJson =
                "[]",
            ApprovedRegistryRootsJson =
                "[]",
            MetadataJson =
                "{}",
            Fingerprint =
                new string('b', 64)
        };
    }

    private static ArtifactDefinition
        CreateArtifactDefinition()
    {
        return new ArtifactDefinition
        {
            Key =
                "artifact.test",
            SourceType =
                "Provider",
            SourceOrganizationId =
                Guid.NewGuid(),
            Status =
                "Published",
            CurrentPublishedVersionNumber =
                1,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static ArtifactDefinitionVersion
        CreateArtifactVersion(
            ArtifactDefinition definition)
    {
        return new ArtifactDefinitionVersion
        {
            ArtifactDefinitionId =
                definition.Id,
            VersionNumber =
                1,
            Name =
                "Artifact",
            ArtifactType =
                "Screenshot",
            RequirementLevel =
                "Required",
            CollectionMethod =
                "Automatic",
            ExpectedEvidenceMetadataJson =
                "{}",
            ArtimationDefinitionId =
                Guid.NewGuid(),
            ArtimationVersionId =
                Guid.NewGuid(),
            Fingerprint =
                new string('c', 64)
        };
    }

    private static ArtimationExecutionBinding
        CreateBinding(
            ArtifactDefinition definition,
            ArtifactDefinitionVersion artifactVersion,
            ArtimationConnection connection,
            ArtimationConnectionVersion connectionVersion)
    {
        return new ArtimationExecutionBinding
        {
            ExecutionId =
                Guid.NewGuid(),
            CorrelationId =
                Guid.NewGuid(),
            ActorOrganizationId =
                connection.TargetOrganizationId,
            TargetOrganizationId =
                connection.TargetOrganizationId,
            AccessPath =
                "DirectMember",
            ArtifactDefinitionId =
                definition.Id,
            ArtifactDefinitionVersionId =
                artifactVersion.Id,
            ArtifactDefinitionFingerprint =
                artifactVersion.Fingerprint,
            ArtifactMappingFingerprint =
                new string('d', 64),
            ArtimationDefinitionId =
                artifactVersion
                    .ArtimationDefinitionId!.Value,
            ArtimationVersionId =
                artifactVersion
                    .ArtimationVersionId!.Value,
            RecipeSourceType =
                "Provider",
            RecipeOwnerOrganizationId =
                definition.SourceOrganizationId,
            RecipeFingerprint =
                new string('e', 64),
            RunnerType =
                "Web",
            ServiceType =
                "microsoft.graph",
            ConnectionId =
                connection.Id,
            ConnectionVersionId =
                connectionVersion.Id,
            ConnectionFingerprint =
                connectionVersion.Fingerprint,
            CloudEnvironment =
                "Commercial",
            DestinationProfileFingerprint =
                new string('f', 64),
            BindingFingerprint =
                new string('1', 64)
        };
    }
}