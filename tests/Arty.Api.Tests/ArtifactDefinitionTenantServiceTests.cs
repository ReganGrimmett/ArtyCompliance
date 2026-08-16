using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactDefinitionTenantServiceTests
{
    [Fact]
    public async Task CustomerDefinition_CanBeCreatedForTargetOrganization()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var organizationId =
            Guid.NewGuid();

        var result =
            await service.CreateAsync(
                new CreateArtifactDefinitionCommand(
                    organizationId,
                    "identity.conditional_access",
                    ArtifactDefinitionSourceTypes.Customer,
                    organizationId,
                    DirectActor(
                        organizationId)));

        Assert.Equal(
            ArtifactDefinitionSourceTypes.Customer,
            result.SourceType);

        Assert.Single(
            db.ArtifactDefinitionAuditEvents);
    }

    [Fact]
    public async Task CustomerDefinition_CannotSpoofAnotherOrganization()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        await Assert.ThrowsAsync<
            ArtifactDefinitionOperationValidationException>(
                () =>
                    service.CreateAsync(
                        new CreateArtifactDefinitionCommand(
                            Guid.NewGuid(),
                            "identity.test",
                            ArtifactDefinitionSourceTypes.Customer,
                            Guid.NewGuid(),
                            DirectActor(
                                Guid.NewGuid()))));
    }

    [Fact]
    public async Task TenantApi_CannotCreateArtyDefinition()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        await Assert.ThrowsAsync<
            ArtifactDefinitionOperationValidationException>(
                () =>
                    service.CreateAsync(
                        new CreateArtifactDefinitionCommand(
                            Guid.NewGuid(),
                            "arty.system.definition",
                            ArtifactDefinitionSourceTypes.Arty,
                            null,
                            DirectActor(
                                Guid.NewGuid()))));
    }

    [Fact]
    public async Task ProviderDefinition_RequiresMatchingDelegatedActor()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var providerId =
            Guid.NewGuid();

        var targetId =
            Guid.NewGuid();

        var result =
            await service.CreateAsync(
                new CreateArtifactDefinitionCommand(
                    targetId,
                    "provider.identity.definition",
                    ArtifactDefinitionSourceTypes.Provider,
                    providerId,
                    ProviderActor(
                        providerId)));

        Assert.Equal(
            providerId,
            result.SourceOrganizationId);
    }

    [Fact]
    public async Task SaveDraft_RotatesConcurrencyToken()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateCustomerAsync(
                service);

        var saved =
            await service.SaveDraftAsync(
                new SaveArtifactDefinitionDraftCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    Draft(),
                    DirectActor(
                        created.SourceOrganizationId!.Value)));

        Assert.NotEqual(
            created.ConcurrencyToken,
            saved.ConcurrencyToken);
    }

    [Fact]
    public async Task
        Publish_CreatesVersionMappingsRelationshipsAndAudit()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateCustomerAsync(
                service);

        var targetOrganizationId =
            created.SourceOrganizationId!.Value;

        var frameworkId =
            Guid.NewGuid();

        var frameworkVersionId =
            Guid.NewGuid();

        var logicalNodeId =
            Guid.NewGuid();

        await SeedPublishedRequirementAsync(
            db,
            targetOrganizationId,
            frameworkId,
            frameworkVersionId,
            logicalNodeId,
            null);

        var draft =
            Draft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            frameworkVersionId,
                            logicalNodeId,
                            ArtifactDefinitionMappingScopes.Node)
                    },

                Relationships =
                    new[]
                    {
                        new ArtifactDefinitionRelationshipInput(
                            ArtifactDefinitionRelationshipTypes.Technology,
                            Guid.NewGuid())
                    }
            };

        var saved =
            await service.SaveDraftAsync(
                new SaveArtifactDefinitionDraftCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    draft,
                    DirectActor(
                        targetOrganizationId)));

        var published =
            await service.PublishAsync(
                new PublishArtifactDefinitionCommand(
                    created.Id,
                    saved.ConcurrencyToken,
                    DirectActor(
                        targetOrganizationId),
                    targetOrganizationId));

        Assert.Equal(
            1,
            published.VersionNumber);

        Assert.Single(
            db.ArtifactDefinitionFrameworkMappings);

        Assert.Single(
            db.ArtifactDefinitionRelationships);

        Assert.Contains(
            db.ArtifactDefinitionAuditEvents,
            x =>
                x.EventType ==
                    "artifact_definition.published");
    }

    [Fact]
    public async Task RetiredDefinition_IsReadOnly()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateCustomerAsync(
                service);

        var retired =
            await service.RetireAsync(
                new RetireArtifactDefinitionCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    DirectActor(
                        created.SourceOrganizationId!.Value)));

        await Assert.ThrowsAsync<
            InvalidOperationException>(
                () =>
                    service.SaveDraftAsync(
                        new SaveArtifactDefinitionDraftCommand(
                            created.Id,
                            retired.ConcurrencyToken,
                            Draft(),
                            DirectActor(
                                created.SourceOrganizationId!.Value))));
    }

    [Fact]
    public async Task
        Materialization_UsesExactPublishedVersionSnapshot()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateCustomerAsync(
                service);

        var targetOrganizationId =
            created.SourceOrganizationId!.Value;

        var assessment =
            CreateAssessment();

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
            targetOrganizationId,
            frameworkId,
            frameworkVersionId,
            logicalNodeId,
            assessment);

        var draft =
            Draft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            frameworkVersionId,
                            logicalNodeId,
                            ArtifactDefinitionMappingScopes.Node)
                    }
            };

        var saved =
            await service.SaveDraftAsync(
                new SaveArtifactDefinitionDraftCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    draft,
                    DirectActor(
                        targetOrganizationId)));

        var published =
            await service.PublishAsync(
                new PublishArtifactDefinitionCommand(
                    created.Id,
                    saved.ConcurrencyToken,
                    DirectActor(
                        targetOrganizationId),
                    targetOrganizationId));

        var materialized =
            await service.MaterializeAssessmentRequirementsAsync(
                new MaterializeArtifactRequirementsCommand(
                    assessment.Id,
                    frameworkVersionId,
                    DateTime.UtcNow,
                    DirectActor(
                        targetOrganizationId),
                    targetOrganizationId));

        Assert.Equal(
            1,
            materialized.CreatedCount);

        var requirement =
            await db.AssessmentArtifactRequirements
                .SingleAsync();

        Assert.Equal(
            published.VersionId,
            requirement.ArtifactDefinitionVersionId);

        Assert.Equal(
            draft.Name,
            requirement.Name);

        Assert.Equal(
            draft.CollectionMethod,
            requirement.CollectionMethod);
    }

    [Fact]
    public async Task
        Materialization_IsIdempotent()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateCustomerAsync(
                service);

        var targetOrganizationId =
            created.SourceOrganizationId!.Value;

        var assessment =
            CreateAssessment();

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
            targetOrganizationId,
            frameworkId,
            frameworkVersionId,
            logicalNodeId,
            assessment);

        var draft =
            Draft() with
            {
                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            frameworkVersionId,
                            logicalNodeId,
                            ArtifactDefinitionMappingScopes.Node)
                    }
            };

        var saved =
            await service.SaveDraftAsync(
                new SaveArtifactDefinitionDraftCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    draft,
                    DirectActor(
                        targetOrganizationId)));

        await service.PublishAsync(
            new PublishArtifactDefinitionCommand(
                created.Id,
                saved.ConcurrencyToken,
                DirectActor(
                    targetOrganizationId),
                targetOrganizationId));

        var first =
            await service.MaterializeAssessmentRequirementsAsync(
                new MaterializeArtifactRequirementsCommand(
                    assessment.Id,
                    frameworkVersionId,
                    DateTime.UtcNow,
                    DirectActor(
                        targetOrganizationId),
                    targetOrganizationId));

        var second =
            await service.MaterializeAssessmentRequirementsAsync(
                new MaterializeArtifactRequirementsCommand(
                    assessment.Id,
                    frameworkVersionId,
                    DateTime.UtcNow,
                    DirectActor(
                        targetOrganizationId),
                    targetOrganizationId));

        Assert.Equal(
            1,
            first.CreatedCount);

        Assert.Equal(
            0,
            second.CreatedCount);

        Assert.Equal(
            1,
            second.ExistingCount);

        Assert.Single(
            db.AssessmentArtifactRequirements);
    }

    [Fact]
    public async Task
        FutureDefinition_IsNotMaterializedEarly()
    {
        await using var db =
            CreateDb();

        var service =
            new ArtifactDefinitionTenantService(
                db);

        var created =
            await CreateCustomerAsync(
                service);

        var targetOrganizationId =
            created.SourceOrganizationId!.Value;

        var assessment =
            CreateAssessment();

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
            targetOrganizationId,
            frameworkId,
            frameworkVersionId,
            logicalNodeId,
            assessment);

        var draft =
            Draft() with
            {
                EffectiveFromUtc =
                    DateTime.UtcNow.AddDays(2),

                FrameworkMappings =
                    new[]
                    {
                        new ArtifactDefinitionFrameworkMappingInput(
                            frameworkId,
                            frameworkVersionId,
                            logicalNodeId,
                            ArtifactDefinitionMappingScopes.Node)
                    }
            };

        var saved =
            await service.SaveDraftAsync(
                new SaveArtifactDefinitionDraftCommand(
                    created.Id,
                    created.ConcurrencyToken,
                    draft,
                    DirectActor(
                        targetOrganizationId)));

        await service.PublishAsync(
            new PublishArtifactDefinitionCommand(
                created.Id,
                saved.ConcurrencyToken,
                DirectActor(
                    targetOrganizationId),
                targetOrganizationId));

        var result =
            await service.MaterializeAssessmentRequirementsAsync(
                new MaterializeArtifactRequirementsCommand(
                    assessment.Id,
                    frameworkVersionId,
                    DateTime.UtcNow,
                    DirectActor(
                        targetOrganizationId),
                    targetOrganizationId));

        Assert.Equal(
            0,
            result.CreatedCount);
    }

    [Fact]
    public void AuditEvents_CannotBeModified()
    {
        using var db =
            CreateDb();

        var audit =
            new ArtifactDefinitionAuditEvent
            {
                EventType =
                    "test",
                MetadataJson =
                    "{}"
            };

        db.Add(
            audit);

        db.SaveChanges();

        audit.EventType =
            "rewritten";

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    private static async Task<
        ArtifactDefinitionRegistryState>
        CreateCustomerAsync(
            ArtifactDefinitionTenantService service)
    {
        var organizationId =
            Guid.NewGuid();

        return
            await service.CreateAsync(
                new CreateArtifactDefinitionCommand(
                    organizationId,
                    $"customer.definition.{Guid.NewGuid():N}",
                    ArtifactDefinitionSourceTypes.Customer,
                    organizationId,
                    DirectActor(
                        organizationId)));
    }

    private static ArtifactDefinitionDraft Draft()
    {
        return new ArtifactDefinitionDraft(
            Name:
                "Conditional Access Configuration",

            Description:
                "Expected Conditional Access evidence.",

            ArtifactType:
                "identity.conditional_access",

            RequirementLevel:
                ArtifactRequirementLevels.Required,

            CollectionMethod:
                ArtifactCollectionMethods.Manual,

            CollectionInstructions:
                "Capture the applicable configuration.",

            ExpectedEvidenceMetadataJson:
                """
                {
                  "formats": ["pdf", "png", "json"]
                }
                """,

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
                Array.Empty<
                    ArtifactDefinitionRelationshipInput>());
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
    private static DefinitionActorContext
        DirectActor(
            Guid organizationId)
    {
        return
            new DefinitionActorContext(
                Guid.NewGuid(),
                organizationId,
                "DirectMember",
                null,
                null);
    }

    private static DefinitionActorContext
        ProviderActor(
            Guid providerId)
    {
        return
            new DefinitionActorContext(
                Guid.NewGuid(),
                providerId,
                "ProviderDelegated",
                "Consultant",
                Guid.NewGuid());
    }

    private static Assessment CreateAssessment()
    {
        return new Assessment
        {
            Name =
                "Step 159 Test Assessment",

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