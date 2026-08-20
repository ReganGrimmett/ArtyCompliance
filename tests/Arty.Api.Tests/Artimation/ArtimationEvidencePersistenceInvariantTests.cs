using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class
    ArtimationEvidencePersistenceInvariantTests
{
    [Fact]
    public void Model_contains_materialization_tables()
    {
        using var db =
            CreateDb();

        Assert.Equal(
            "artimation_evidence_materializations",
            db.Model
                .FindEntityType(
                    typeof(
                        ArtimationEvidenceMaterialization))!
                .GetTableName());

        Assert.Equal(
            "artimation_evidence_outputs",
            db.Model
                .FindEntityType(
                    typeof(
                        ArtimationEvidenceOutput))!
                .GetTableName());

        Assert.Equal(
            "artimation_evidence_mapping_snapshots",
            db.Model
                .FindEntityType(
                    typeof(
                        ArtimationEvidenceMappingSnapshot))!
                .GetTableName());
    }

    [Fact]
    public async Task Materializations_cannot_be_deleted()
    {
        await using var db =
            CreateDb();

        var entity =
            MinimalMaterialization();

        db.ArtimationEvidenceMaterializations
            .Add(entity);

        await db.SaveChangesAsync();

        db.Remove(entity);

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    [Fact]
    public async Task Mapping_snapshots_are_immutable()
    {
        await using var db =
            CreateDb();

        var snapshot =
            new ArtimationEvidenceMappingSnapshot
            {
                MaterializationId =
                    Guid.NewGuid(),

                SourceRequirementControlBindingId =
                    Guid.NewGuid(),

                AssessmentFrameworkNodeId =
                    Guid.NewGuid(),

                FrameworkVersionIdSnapshot =
                    Guid.NewGuid(),

                LogicalNodeIdSnapshot =
                    Guid.NewGuid(),

                NodeKeySnapshot =
                    "AC.L2-3.1.1",

                CodeSnapshot =
                    "AC.L2-3.1.1",

                TitleSnapshot =
                    "Test"
            };

        db.ArtimationEvidenceMappingSnapshots
            .Add(snapshot);

        await db.SaveChangesAsync();

        snapshot.TitleSnapshot =
            "Changed";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    [Fact]
    public async Task Completed_outputs_are_immutable()
    {
        await using var db =
            CreateDb();

        var output =
            new ArtimationEvidenceOutput
            {
                MaterializationId =
                    Guid.NewGuid(),

                OutputKey =
                    "primary",

                Kind =
                    "Structured",

                IsPrimary =
                    true,

                ArtifactId =
                    Guid.NewGuid(),

                ArtifactVersionId =
                    Guid.NewGuid(),

                FileName =
                    "evidence.json",

                ContentType =
                    "application/json",

                ExpectedBytes =
                    10,

                ExpectedSha256 =
                    new string('a', 64),

                ObservedAtUtc =
                    DateTime.UtcNow,

                SourceMetadataJson =
                    "{}"
            };

        db.ArtimationEvidenceOutputs.Add(
            output);

        await db.SaveChangesAsync();

        output.FileName =
            "changed.json";

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    db.SaveChangesAsync());
    }

    private static ArtimationEvidenceMaterialization
        MinimalMaterialization()
    {
        return new ArtimationEvidenceMaterialization
        {
            JobId =
                Guid.NewGuid(),

            AttemptId =
                Guid.NewGuid(),

            ExecutionBindingId =
                Guid.NewGuid(),

            ExecutionId =
                Guid.NewGuid(),

            CorrelationId =
                Guid.NewGuid(),

            JobIdempotencyKey =
                "test-key",

            AttemptNumber =
                1,

            RequestedByUserId =
                Guid.NewGuid(),

            ActorOrganizationId =
                Guid.NewGuid(),

            TargetOrganizationId =
                Guid.NewGuid(),

            AccessPath =
                "DirectMember",

            AssessmentId =
                Guid.NewGuid(),

            AssessmentArtifactRequirementId =
                Guid.NewGuid(),

            ArtifactDefinitionId =
                Guid.NewGuid(),

            ArtifactDefinitionVersionId =
                Guid.NewGuid(),

            ArtifactDefinitionFingerprint =
                new string('a', 64),

            ArtifactMappingFingerprint =
                new string('b', 64),

            ArtimationDefinitionId =
                Guid.NewGuid(),

            ArtimationVersionId =
                Guid.NewGuid(),

            RecipeFingerprint =
                new string('c', 64),

            RecipeSourceType =
                "Organization",

            ConnectionId =
                Guid.NewGuid(),

            ConnectionVersionId =
                Guid.NewGuid(),

            ConnectionFingerprint =
                new string('d', 64),

            DestinationProfileFingerprint =
                new string('e', 64),

            CloudEnvironment =
                "Commercial",

            RunnerType =
                "Web",

            RunnerInstanceId =
                Guid.NewGuid(),

            RunnerApplicationVersion =
                "1.0.0",

            RunnerBuildSha256 =
                new string('f', 64),

            CollectionVersionNumber =
                1,

            OutputManifestFingerprint =
                new string('1', 64),

            OutputCount =
                1,

            State =
                "Preparing",

            AuthorizedAtUtc =
                DateTime.UtcNow,

            QueuedAtUtc =
                DateTime.UtcNow,

            ExecutionCompletedAtUtc =
                DateTime.UtcNow
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid()
                        .ToString())
                .Options;

        return new TenantDbContext(
            options);
    }
}