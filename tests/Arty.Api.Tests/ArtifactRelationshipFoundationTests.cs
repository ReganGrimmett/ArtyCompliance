using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactRelationshipFoundationTests
{
    [Fact]
    public void ControlRelationship_RequiresLogicalNodeId()
    {
        var draft =
            Draft(
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Control,
                    Guid.NewGuid()));

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.relationship.logical_node_required");
    }

    [Fact]
    public void TechnologyRelationship_RejectsLogicalNodeId()
    {
        var draft =
            Draft(
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Technology,
                    Guid.NewGuid(),
                    ArtifactReferenceModes.Live,
                    null,
                    Guid.NewGuid()));

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.relationship.logical_node_forbidden");
    }

    [Fact]
    public void PinnedRelationship_RequiresExactVersion()
    {
        var draft =
            Draft(
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Document,
                    Guid.NewGuid(),
                    ArtifactReferenceModes.Pinned));

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.relationship.pinned_version_required");
    }

    [Fact]
    public void LiveRelationship_RejectsPinnedVersion()
    {
        var draft =
            Draft(
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Technology,
                    Guid.NewGuid(),
                    ArtifactReferenceModes.Live,
                    Guid.NewGuid()));

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.Contains(
            result.Errors,
            x =>
                x.Code ==
                "artifact_definition.relationship.live_version_forbidden");
    }

    [Theory]
    [InlineData("Document")]
    [InlineData("Policy")]
    [InlineData("Procedure")]
    [InlineData("Finding")]
    [InlineData("POAM")]
    [InlineData("Technology")]
    [InlineData("CRM")]
    [InlineData("SRM")]
    [InlineData("Inheritance")]
    public void NonFrameworkRelationshipTypes_AreSupported(
        string relationshipType)
    {
        var draft =
            Draft(
                new ArtifactDefinitionRelationshipInput(
                    relationshipType,
                    Guid.NewGuid()));

        var result =
            ArtifactDefinitionValidator.Validate(
                draft);

        Assert.True(
            result.IsValid);
    }

    [Fact]
    public async Task LiveReference_FollowsReplacementChain()
    {
        await using var db =
            CreateDb();

        var first =
            Guid.NewGuid();

        var second =
            Guid.NewGuid();

        var third =
            Guid.NewGuid();

        db.ArtifactRelationshipReplacements.AddRange(
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Technology,

                ReplacedTargetId =
                    first,

                ReplacementTargetId =
                    second,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(-10)
            },
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Technology,

                ReplacedTargetId =
                    second,

                ReplacementTargetId =
                    third,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(-5)
            });

        await db.SaveChangesAsync();

        var resolver =
            new ArtifactRelationshipResolver(
                db);

        var result =
            await resolver.ResolveAsync(
                ArtifactDefinitionRelationshipTypes.Technology,
                first,
                ArtifactReferenceModes.Live,
                null,
                DateTime.UtcNow);

        Assert.Equal(
            third,
            result.ResolvedTargetId);

        Assert.True(
            result.WasReplacementResolved);
    }

    [Fact]
    public async Task PinnedReference_DoesNotFollowReplacement()
    {
        await using var db =
            CreateDb();

        var targetId =
            Guid.NewGuid();

        var versionId =
            Guid.NewGuid();

        db.ArtifactRelationshipReplacements.Add(
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Document,

                ReplacedTargetId =
                    targetId,

                ReplacementTargetId =
                    Guid.NewGuid(),

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(-1)
            });

        await db.SaveChangesAsync();

        var resolver =
            new ArtifactRelationshipResolver(
                db);

        var result =
            await resolver.ResolveAsync(
                ArtifactDefinitionRelationshipTypes.Document,
                targetId,
                ArtifactReferenceModes.Pinned,
                versionId,
                DateTime.UtcNow);

        Assert.Equal(
            targetId,
            result.ResolvedTargetId);

        Assert.Equal(
            versionId,
            result.ResolvedTargetVersionId);

        Assert.False(
            result.WasReplacementResolved);
    }

    [Fact]
    public async Task FutureReplacement_IsNotAppliedEarly()
    {
        await using var db =
            CreateDb();

        var original =
            Guid.NewGuid();

        db.ArtifactRelationshipReplacements.Add(
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Finding,

                ReplacedTargetId =
                    original,

                ReplacementTargetId =
                    Guid.NewGuid(),

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(2)
            });

        await db.SaveChangesAsync();

        var resolver =
            new ArtifactRelationshipResolver(
                db);

        var result =
            await resolver.ResolveAsync(
                ArtifactDefinitionRelationshipTypes.Finding,
                original,
                ArtifactReferenceModes.Live,
                null,
                DateTime.UtcNow);

        Assert.Equal(
            original,
            result.ResolvedTargetId);
    }

    [Fact]
    public async Task ReplacementCycle_FailsClosed()
    {
        await using var db =
            CreateDb();

        var first =
            Guid.NewGuid();

        var second =
            Guid.NewGuid();

        db.ArtifactRelationshipReplacements.AddRange(
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Technology,

                ReplacedTargetId =
                    first,

                ReplacementTargetId =
                    second,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(-2)
            },
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Technology,

                ReplacedTargetId =
                    second,

                ReplacementTargetId =
                    first,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(-1)
            });

        await db.SaveChangesAsync();

        var resolver =
            new ArtifactRelationshipResolver(
                db);

        await Assert.ThrowsAsync<
            ArtifactRelationshipResolutionException>(
                () =>
                    resolver.ResolveAsync(
                        ArtifactDefinitionRelationshipTypes.Technology,
                        first,
                        ArtifactReferenceModes.Live,
                        null,
                        DateTime.UtcNow));
    }

    [Fact]
    public void AssessmentRelationship_IsImmutable()
    {
        using var db =
            CreateDb();

        var relationship =
            new AssessmentArtifactRelationship
            {
                AssessmentId =
                    Guid.NewGuid(),

                AssessmentArtifactRequirementId =
                    Guid.NewGuid(),

                ArtifactDefinitionVersionId =
                    Guid.NewGuid(),

                SourceDefinitionRelationshipId =
                    Guid.NewGuid(),

                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Document,

                ReferenceMode =
                    ArtifactReferenceModes.Live,

                TargetId =
                    Guid.NewGuid(),

                ResolvedTargetId =
                    Guid.NewGuid()
            };

        db.Add(
            relationship);

        db.SaveChanges();

        relationship.ResolvedTargetId =
            Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    [Fact]
    public void ReplacementHistory_IsAppendOnly()
    {
        using var db =
            CreateDb();

        var replacement =
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Technology,

                ReplacedTargetId =
                    Guid.NewGuid(),

                ReplacementTargetId =
                    Guid.NewGuid(),

                EffectiveFromUtc =
                    DateTime.UtcNow
            };

        db.Add(
            replacement);

        db.SaveChanges();

        replacement.ReplacementTargetId =
            Guid.NewGuid();

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    private static ArtifactDefinitionDraft Draft(
        ArtifactDefinitionRelationshipInput relationship)
    {
        return new ArtifactDefinitionDraft(
            Name:
                "Relationship Test",

            Description:
                null,

            ArtifactType:
                "test.relationship",

            RequirementLevel:
                ArtifactRequirementLevels.Required,

            CollectionMethod:
                ArtifactCollectionMethods.Manual,

            CollectionInstructions:
                null,

            ExpectedEvidenceMetadataJson:
                "{}",

            CustomFieldSchemaRegistryId:
                null,

            CustomFieldSchemaVersionNumber:
                null,

            ArtimationDefinitionId:
                null,

            ArtimationVersionId:
                null,

            EffectiveFromUtc:
                null,

            EffectiveToUtc:
                null,

            FrameworkMappings:
                Array.Empty<
                    ArtifactDefinitionFrameworkMappingInput>(),

            Relationships:
                new[]
                {
                    relationship
                });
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