using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactRelationshipMaterializationTests
{
    [Fact]
    public async Task Materialization_CopiesPinnedRelationshipExactly()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreatePublishedDefinitionAsync(
                db,
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Document,
                    Guid.NewGuid(),
                    ArtifactReferenceModes.Pinned,
                    Guid.NewGuid()));

        var service =
            new ArtifactDefinitionTenantService(
                db);

        await service.MaterializeAssessmentRequirementsAsync(
            new MaterializeArtifactRequirementsCommand(
                setup.AssessmentId,
                setup.FrameworkVersionId,
                DateTime.UtcNow,
                Actor(
                    setup.OrganizationId),
                setup.OrganizationId));

        var relationship =
            await db.AssessmentArtifactRelationships
                .SingleAsync();

        Assert.Equal(
            ArtifactReferenceModes.Pinned,
            relationship.ReferenceMode);

        Assert.Equal(
            relationship.TargetId,
            relationship.ResolvedTargetId);

        Assert.Equal(
            relationship.TargetVersionId,
            relationship.ResolvedTargetVersionId);
    }

    [Fact]
    public async Task Materialization_ResolvesLiveReplacement()
    {
        await using var db =
            CreateDb();

        var originalTargetId =
            Guid.NewGuid();

        var replacementTargetId =
            Guid.NewGuid();

        var setup =
            await CreatePublishedDefinitionAsync(
                db,
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Technology,
                    originalTargetId));

        db.ArtifactRelationshipReplacements.Add(
            new ArtifactRelationshipReplacement
            {
                RelationshipType =
                    ArtifactDefinitionRelationshipTypes.Technology,

                ReplacedTargetId =
                    originalTargetId,

                ReplacementTargetId =
                    replacementTargetId,

                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(-1)
            });

        await db.SaveChangesAsync();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        await service.MaterializeAssessmentRequirementsAsync(
            new MaterializeArtifactRequirementsCommand(
                setup.AssessmentId,
                setup.FrameworkVersionId,
                DateTime.UtcNow,
                Actor(
                    setup.OrganizationId),
                setup.OrganizationId));

        var relationship =
            await db.AssessmentArtifactRelationships
                .SingleAsync();

        Assert.Equal(
            originalTargetId,
            relationship.TargetId);

        Assert.Equal(
            replacementTargetId,
            relationship.ResolvedTargetId);

        Assert.True(
            relationship.WasReplacementResolved);
    }

    [Fact]
    public async Task ReMaterialization_DoesNotDuplicateRelationships()
    {
        await using var db =
            CreateDb();

        var setup =
            await CreatePublishedDefinitionAsync(
                db,
                new ArtifactDefinitionRelationshipInput(
                    ArtifactDefinitionRelationshipTypes.Technology,
                    Guid.NewGuid()));

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var command =
            new MaterializeArtifactRequirementsCommand(
                setup.AssessmentId,
                setup.FrameworkVersionId,
                DateTime.UtcNow,
                Actor(
                    setup.OrganizationId),
                setup.OrganizationId);

        await service.MaterializeAssessmentRequirementsAsync(
            command);

        await service.MaterializeAssessmentRequirementsAsync(
            command);

        Assert.Single(
            db.AssessmentArtifactRelationships);
    }

    private static async Task<SetupResult>
        CreatePublishedDefinitionAsync(
            TenantDbContext db,
            ArtifactDefinitionRelationshipInput relationship)
    {
        var organizationId =
            Guid.NewGuid();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await service.CreateAsync(
                new CreateArtifactDefinitionCommand(
                    organizationId,
                    $"step160.{Guid.NewGuid():N}",
                    ArtifactDefinitionSourceTypes.Customer,
                    organizationId,
                    Actor(
                        organizationId)));

        var assessment =
            new Assessment
            {
                Name =
                    "Step 160 Assessment",

                Framework =
                    "CMMC",

                Level =
                    "2",

                Revision =
                    "2",

                AssessmentType =
                    "Self",

                Status =
                    "In Progress"
            };

        db.Assessments.Add(
            assessment);

        var frameworkId =
            Guid.NewGuid();

        var frameworkVersionId =
            Guid.NewGuid();

        var logicalNodeId =
            Guid.NewGuid();

        await SeedPublishedRequirementAsync(
            db,
            organizationId,
            frameworkId,
            frameworkVersionId,
            logicalNodeId,
            assessment);

        var draft =
            new ArtifactDefinitionDraft(
                Name:
                    "Step 160 Definition",

                Description:
                    null,

                ArtifactType:
                    "step160.relationship",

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
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            frameworkVersionId,
                            logicalNodeId,
                            ArtifactDefinitionMappingScopes.Node)
                    },

                Relationships:
                    new[]
                    {
                        relationship
                    });

        var saved =
            await service.SaveDraftAsync(
                new SaveArtifactDefinitionDraftCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    draft,
                    Actor(
                        organizationId)));

        await service.PublishAsync(
            new PublishArtifactDefinitionCommand(
                created.Id,
                saved.ConcurrencyToken,
                Actor(
                    organizationId),
                organizationId));

        return new SetupResult(
            organizationId,
            assessment.Id,
            frameworkVersionId);
    }
    private static async Task
        SeedPublishedRequirementAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid frameworkId,
            Guid frameworkVersionId,
            Guid logicalNodeId,
            Assessment? assessment)
    {
        var now =
            DateTime.UtcNow;

        var userId =
            Guid.NewGuid();

        var framework =
            new FrameworkDefinition
            {
                Id =
                    frameworkId,

                Code =
                    $"TEST-{frameworkId:N}",

                Name =
                    "Artifact Definition Test Framework",

                Layer =
                    Arty.Application.Frameworks
                        .FrameworkLayers
                        .OrganizationConfiguration,

                OriginOrganizationId =
                    organizationId,

                CurrentPublishedVersionId =
                    frameworkVersionId,

                CreatedByUserId =
                    userId,

                CreatedAtUtc =
                    now
            };

        var version =
            new FrameworkVersion
            {
                Id =
                    frameworkVersionId,

                FrameworkId =
                    frameworkId,

                VersionLabel =
                    "1.0",

                Revision =
                    "1",

                Status =
                    Arty.Application.Frameworks
                        .FrameworkVersionStatuses
                        .Published,

                CreatedByUserId =
                    userId,

                PublishedByUserId =
                    userId,

                CreatedAtUtc =
                    now,

                PublishedAtUtc =
                    now
            };

        var node =
            new FrameworkNode
            {
                Id =
                    Guid.NewGuid(),

                LogicalNodeId =
                    logicalNodeId,

                FrameworkVersionId =
                    frameworkVersionId,

                Key =
                    $"requirement:{logicalNodeId:N}",

                CanonicalType =
                    Arty.Application.Frameworks
                        .FrameworkNodeTypes
                        .Requirement,

                DisplayType =
                    "Requirement",

                Code =
                    "TEST.1",

                Title =
                    "Test Requirement",

                SortOrder =
                    1,

                IsAssessable =
                    true,

                IsScoreBearing =
                    false,

                AllowNotApplicable =
                    true,

                RollupFromChildren =
                    false,

                InheritanceAllowed =
                    true,

                IsSupplemental =
                    false
            };

        version.Nodes.Add(
            node);

        framework.Versions.Add(
            version);

        db.Frameworks.Add(
            framework);

        if (assessment is not null)
        {
            assessment.FrameworkId =
                frameworkId;

            assessment.FrameworkVersionId =
                frameworkVersionId;

            Arty.Api.Services
                .AssessmentFrameworkMaterializer
                .Materialize(
                    assessment,
                    version,
                    now);
        }

        await db.SaveChangesAsync();
    }
    private static DefinitionActorContext Actor(
        Guid organizationId)
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            organizationId,
            "DirectMember",
            null,
            null);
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

    private sealed record SetupResult(
        Guid OrganizationId,
        Guid AssessmentId,
        Guid FrameworkVersionId);
}