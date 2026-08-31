using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class OrganizationArtifactTenantServiceTests
{
    [Fact]
    public async Task
        CreateAsync_CreatesOrganizationOwnedArtifactWithoutAssessmentAnchor()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var created =
            await service.CreateAsync(
                NewCreateCommand(
                    targetOrganizationId,
                    Guid.NewGuid(),
                    Actor(
                        targetOrganizationId)));

        var stored =
            await db.Artifacts
                .SingleAsync(
                    artifact =>
                        artifact.Id ==
                            created.ArtifactId);

        Assert.Null(
            stored.AssessmentId);

        Assert.Equal(
            targetOrganizationId,
            stored.OwnerOrganizationId!.Value);

        Assert.Equal(
            "Organization",
            stored.OwnershipKind);

        Assert.Equal(
            "Standard",
            stored.AccessClassification);
    }

    [Fact]
    public async Task
        CreateAsync_OriginOperationRetryIsIdempotent()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var operationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var command =
            NewCreateCommand(
                targetOrganizationId,
                operationId,
                Actor(
                    targetOrganizationId));

        var first =
            await service.CreateAsync(
                command);

        var second =
            await service.CreateAsync(
                command);

        Assert.Equal(
            first.ArtifactId,
            second.ArtifactId);

        Assert.Equal(
            1,
            await db.Artifacts.CountAsync());

        Assert.Equal(
            1,
            await db.Set<
                    ArtifactEvidenceGovernanceAuditEvent>()
                .CountAsync(
                    audit =>
                        audit.EventType ==
                            "artifact.organization.created"));
    }

    [Fact]
    public async Task
        CreateAsync_ProviderDelegationDoesNotTransferOwnership()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var providerOrganizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var created =
            await service.CreateAsync(
                NewCreateCommand(
                    targetOrganizationId,
                    Guid.NewGuid(),
                    Actor(
                        providerOrganizationId,
                        "ProviderDelegated")));

        var stored =
            await db.Artifacts
                .SingleAsync(
                    artifact =>
                        artifact.Id ==
                            created.ArtifactId);

        Assert.Equal(
            targetOrganizationId,
            stored.OwnerOrganizationId!.Value);

        Assert.NotEqual(
            providerOrganizationId,
            stored.OwnerOrganizationId.Value);
    }

    [Fact]
    public async Task
        LinkToAssessmentAsync_LinksExistingArtifactWithoutClone()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var artifact =
            NewOrganizationArtifact(
                targetOrganizationId);

        await using var db =
            CreateDb();

        db.Assessments.Add(
            assessment);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var result =
            await service.LinkToAssessmentAsync(
                NewLinkCommand(
                    targetOrganizationId,
                    assessment.Id,
                    artifact.Id,
                    Actor(
                        targetOrganizationId)));

        Assert.True(
            result.CreatedAssociation);

        Assert.Equal(
            1,
            await db.Artifacts.CountAsync());

        var association =
            await db
                .AssessmentArtifactAssociations
                .SingleAsync();

        Assert.Equal(
            artifact.Id,
            association.ArtifactId);

        Assert.Equal(
            targetOrganizationId,
            association
                .ArtifactOwnerOrganizationId);
    }

    [Fact]
    public async Task
        LinkToAssessmentAsync_RetryIsIdempotent()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var artifact =
            NewOrganizationArtifact(
                targetOrganizationId);

        await using var db =
            CreateDb();

        db.AddRange(
            assessment,
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var command =
            NewLinkCommand(
                targetOrganizationId,
                assessment.Id,
                artifact.Id,
                Actor(
                    targetOrganizationId));

        var first =
            await service.LinkToAssessmentAsync(
                command);

        var second =
            await service.LinkToAssessmentAsync(
                command);

        Assert.True(
            first.CreatedAssociation);

        Assert.False(
            second.CreatedAssociation);

        Assert.False(
            second.ReactivatedAssociation);

        Assert.Equal(
            0,
            second.CreatedObjectiveLinks);

        Assert.Equal(
            1,
            await db
                .AssessmentArtifactAssociations
                .CountAsync());
    }

    [Fact]
    public async Task
        LinkToAssessmentAsync_WrongOwnerFailsClosed()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var artifact =
            NewOrganizationArtifact(
                Guid.NewGuid());

        await using var db =
            CreateDb();

        db.AddRange(
            assessment,
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.LinkToAssessmentAsync(
                        NewLinkCommand(
                            targetOrganizationId,
                            assessment.Id,
                            artifact.Id,
                            Actor(
                                targetOrganizationId))));

        Assert.Equal(
            StatusCodes.Status404NotFound,
            exception.StatusCode);

        Assert.Equal(
            "artifact.association.artifact_not_found",
            exception.Code);
    }

    [Fact]
    public async Task
        LinkToAssessmentAsync_ValidatesAndSnapshotsObjectiveContext()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var requirement =
            NewAssessmentNode(
                assessment.Id,
                "Requirement",
                "AC.L2-3.1.1",
                parentId:
                    null,
                isAssessable:
                    true);

        var objective =
            NewAssessmentNode(
                assessment.Id,
                "Objective",
                "AC.L2-3.1.1[a]",
                requirement.Id,
                isAssessable:
                    true);

        var artifact =
            NewOrganizationArtifact(
                targetOrganizationId);

        await using var db =
            CreateDb();

        db.AddRange(
            assessment,
            requirement,
            objective,
            artifact);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var result =
            await service.LinkToAssessmentAsync(
                new LinkOrganizationArtifactToAssessmentCommand(
                    targetOrganizationId,
                    assessment.Id,
                    artifact.Id,
                    null,
                    new[]
                    {
                        objective.Id
                    },
                    "Objective evidence",
                    Actor(
                        targetOrganizationId)));

        Assert.Equal(
            1,
            result.CreatedObjectiveLinks);

        var association =
            await db
                .AssessmentObjectiveArtifactAssociations
                .SingleAsync();

        Assert.Equal(
            objective.Id,
            association.AssessmentFrameworkNodeId);

        Assert.Equal(
            objective.Code,
            association.ObjectiveCodeSnapshot);

        Assert.Equal(
            requirement.Code,
            association.RequirementCodeSnapshot);

        Assert.Equal(
            requirement.Id,
            association.ParentRequirementNodeId);
    }

    [Fact]
    public async Task
        ArtifactAssessmentScopeQuery_ResolvesCanonicalAssociation()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var artifact =
            NewOrganizationArtifact(
                targetOrganizationId);

        await using var db =
            CreateDb();

        db.AddRange(
            assessment,
            artifact);

        db.AssessmentArtifactAssociations.Add(
            new AssessmentArtifactAssociation
            {
                AssessmentId =
                    assessment.Id,

                ArtifactId =
                    artifact.Id,

                ArtifactVersionId =
                    null,

                ArtifactOwnerOrganizationId =
                    targetOrganizationId,

                OwnershipKindSnapshot =
                    "Organization",

                ArtifactNameSnapshot =
                    artifact.Name,

                RelationshipType =
                    "AssessmentEvidence",

                IsActive =
                    true,

                LinkedByUserId =
                    Guid.NewGuid(),

                ActorOrganizationId =
                    targetOrganizationId,

                AccessPath =
                    "DirectMember",

                LinkedAtUtc =
                    DateTime.UtcNow,

                ConcurrencyToken =
                    Guid.NewGuid()
            });

        await db.SaveChangesAsync();

        var resolved =
            await db.Artifacts
                .AsNoTracking()
                .ForAssessment(
                    db,
                    assessment.Id)
                .SingleAsync();

        Assert.Equal(
            artifact.Id,
            resolved.Id);

        Assert.Null(
            resolved.AssessmentId);
    }

    [Fact]
    public async Task
        LinkToAssessmentAsync_RejectsSilentVersionRepin()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment();

        var artifact =
            NewOrganizationArtifact(
                targetOrganizationId);

        var firstVersion =
            NewVersion(
                artifact.Id,
                1);

        var secondVersion =
            NewVersion(
                artifact.Id,
                2);

        await using var db =
            CreateDb();

        db.AddRange(
            assessment,
            artifact,
            firstVersion,
            secondVersion);

        await db.SaveChangesAsync();

        var service =
            new OrganizationArtifactTenantService(
                db);

        await service.LinkToAssessmentAsync(
            new LinkOrganizationArtifactToAssessmentCommand(
                targetOrganizationId,
                assessment.Id,
                artifact.Id,
                firstVersion.Id,
                Array.Empty<Guid>(),
                null,
                Actor(
                    targetOrganizationId)));

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.LinkToAssessmentAsync(
                        new LinkOrganizationArtifactToAssessmentCommand(
                            targetOrganizationId,
                            assessment.Id,
                            artifact.Id,
                            secondVersion.Id,
                            Array.Empty<Guid>(),
                            null,
                            Actor(
                                targetOrganizationId))));

        Assert.Equal(
            StatusCodes.Status409Conflict,
            exception.StatusCode);

        Assert.Equal(
            "artifact.association.version_conflict",
            exception.Code);
    }

    [Fact]
    public async Task
        CreateAsync_ExternalGrantCannotOperateOrganizationLibrary()
    {
        var targetOrganizationId =
            Guid.NewGuid();

        await using var db =
            CreateDb();

        var service =
            new OrganizationArtifactTenantService(
                db);

        var exception =
            await Assert.ThrowsAsync<
                OrganizationArtifactTenantException>(
                () =>
                    service.CreateAsync(
                        NewCreateCommand(
                            targetOrganizationId,
                            Guid.NewGuid(),
                            Actor(
                                targetOrganizationId,
                                "ExternalGrant"))));

        Assert.Equal(
            StatusCodes.Status403Forbidden,
            exception.StatusCode);

        Assert.Equal(
            "artifact.library.external_grant_denied",
            exception.Code);
    }

    private static CreateOrganizationArtifactCommand
        NewCreateCommand(
            Guid targetOrganizationId,
            Guid operationId,
            DefinitionActorContext actor)
    {
        return new CreateOrganizationArtifactCommand(
            targetOrganizationId,
            "Quarterly Access Review",
            "Canonical Organization evidence.",
            "Evidence",
            "Manual",
            "Manual",
            null,
            null,
            null,
            operationId,
            "{}",
            "{}",
            actor);
    }

    private static LinkOrganizationArtifactToAssessmentCommand
        NewLinkCommand(
            Guid targetOrganizationId,
            Guid assessmentId,
            Guid artifactId,
            DefinitionActorContext actor)
    {
        return new LinkOrganizationArtifactToAssessmentCommand(
            targetOrganizationId,
            assessmentId,
            artifactId,
            null,
            Array.Empty<Guid>(),
            null,
            actor);
    }

    private static DefinitionActorContext Actor(
        Guid actorOrganizationId,
        string accessPath = "DirectMember")
    {
        return new DefinitionActorContext(
            Guid.NewGuid(),
            actorOrganizationId,
            accessPath,
            null,
            null);
    }

    private static Assessment NewAssessment()
    {
        return new Assessment
        {
            Id =
                Guid.NewGuid(),

            Name =
                "CMMC Level 2 Assessment",

            Framework =
                "CMMC",

            Level =
                "Level 2",

            Revision =
                "2.0",

            AssessmentType =
                "Readiness",

            Status =
                "In Progress",

            IsFinalized =
                false
        };
    }

    private static Artifact NewOrganizationArtifact(
        Guid ownerOrganizationId)
    {
        return new Artifact
        {
            Id =
                Guid.NewGuid(),

            AssessmentId =
                null,

            OwnerOrganizationId =
                ownerOrganizationId,

            OwnershipKind =
                "Organization",

            AccessClassification =
                "Standard",

            ArtifactType =
                "Evidence",

            SourceType =
                "Manual",

            CollectionMethod =
                "Manual",

            Name =
                "Existing Organization Artifact",

            Status =
                "Pending",

            MetadataJson =
                "{}",

            ProvenanceJson =
                "{}",

            IsDeleted =
                false,

            CreatedAtUtc =
                DateTime.UtcNow,

            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static AssessmentFrameworkNode
        NewAssessmentNode(
            Guid assessmentId,
            string canonicalType,
            string code,
            Guid? parentId,
            bool isAssessable)
    {
        return new AssessmentFrameworkNode
        {
            Id =
                Guid.NewGuid(),

            AssessmentId =
                assessmentId,

            FrameworkVersionId =
                Guid.NewGuid(),

            FrameworkNodeId =
                Guid.NewGuid(),

            LogicalNodeId =
                Guid.NewGuid(),

            ParentAssessmentNodeId =
                parentId,

            NodeKey =
                code,

            CanonicalType =
                canonicalType,

            DisplayType =
                canonicalType,

            Code =
                code,

            Title =
                code,

            IsAssessable =
                isAssessable,

            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private static ArtifactVersion NewVersion(
        Guid artifactId,
        int versionNumber)
    {
        return new ArtifactVersion
        {
            Id =
                Guid.NewGuid(),

            ArtifactId =
                artifactId,

            VersionNumber =
                versionNumber,

            FileName =
                $"artifact-v{versionNumber}.txt",

            StorageObjectKey =
                $"test/{Guid.NewGuid():N}",

            ContentType =
                "text/plain",

            FileSizeBytes =
                10,

            Sha256Hash =
                new string(
                    'a',
                    64),

            LifecycleState =
                "Draft",

            StorageState =
                "Released",

            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    "step234d1t-b1-" +
                    Guid.NewGuid())
                .Options;

        return new TenantDbContext(
            options);
    }
}