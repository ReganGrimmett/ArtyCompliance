using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Findings;
using Arty.Api.Data.Tenant.RichText;
using Arty.Application.Frameworks;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    GovernedRichTextReferenceTenantServiceTests
{
    [Fact]
    public async Task
        Search_RejectsWrongTargetOrganization()
    {
        await using var db =
            CreateDb();

        var currentOrganizationId =
            Guid.NewGuid();

        var service =
            CreateService(
                currentOrganizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Assessment
                            .View
                    });

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextReferenceTenantException>(
                    () =>
                        service.SearchAsync(
                            db,
                            Guid.NewGuid(),
                            Search()));

        Assert.Equal(
            403,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Search_OmitsDomainsWithoutViewPermission()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Visible assessment");

        var artifact =
            NewArtifact(
                organizationId,
                "Hidden artifact");

        db.Assessments.Add(
            assessment);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Assessment
                            .View
                    });

        var results =
            await service.SearchAsync(
                db,
                organizationId,
                Search());

        Assert.Contains(
            results,
            result =>
                result.TargetObjectType ==
                    GovernedRichTextReferenceTargetTypes
                        .Assessment &&
                result.TargetObjectId ==
                    assessment.Id);

        Assert.DoesNotContain(
            results,
            result =>
                result.TargetObjectType ==
                    GovernedRichTextReferenceTargetTypes
                        .Artifact);
    }

    [Fact]
    public async Task
        Search_AssessmentSecurityScopeDoesNotLeakOtherAssessments()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var scoped =
            NewAssessment(
                "Scoped assessment");

        var other =
            NewAssessment(
                "Other assessment");

        db.Assessments.AddRange(
            scoped,
            other);

        db.Set<AssessmentFinding>()
            .AddRange(
                NewFinding(
                    scoped.Id,
                    "F-SCOPED",
                    "Scoped finding"),
                NewFinding(
                    other.Id,
                    "F-OTHER",
                    "Other finding"));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                assessmentId:
                    scoped.Id,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Assessment
                            .View,
                        ArtyPermissions
                            .Finding
                            .View
                    });

        var results =
            await service.SearchAsync(
                db,
                organizationId,
                Search());

        Assert.NotEmpty(
            results);

        Assert.All(
            results,
            result =>
                Assert.Equal(
                    scoped.Id,
                    result.AssessmentId));
    }

    [Fact]
    public async Task
        Search_AssessmentScopedArtifactsRequireCanonicalActiveAssociation()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Scoped assessment");

        var linked =
            NewArtifact(
                organizationId,
                "Linked artifact");

        var unlinked =
            NewArtifact(
                organizationId,
                "Unlinked artifact");

        db.Assessments.Add(
            assessment);

        db.Artifacts.AddRange(
            linked,
            unlinked);

        db.AssessmentArtifactAssociations
            .Add(
                NewAssociation(
                    organizationId,
                    assessment.Id,
                    linked));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                assessmentId:
                    assessment.Id,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Artifact
                            .View
                    });

        var results =
            await service.SearchAsync(
                db,
                organizationId,
                Search(
                    targetTypes:
                        new[]
                        {
                            GovernedRichTextReferenceTargetTypes
                                .Artifact
                        }));

        var result =
            Assert.Single(
                results);

        Assert.Equal(
            linked.Id,
            result.TargetObjectId);
    }

    [Fact]
    public async Task
        Resolve_MissingDomainPermissionReturnsNotFound()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Hidden assessment");

        db.Assessments.Add(
            assessment);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId);

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextReferenceTenantException>(
                    () =>
                        service.ResolveAsync(
                            db,
                            organizationId,
                            Resolve(
                                GovernedRichTextReferenceTargetTypes
                                    .Assessment,
                                assessment.Id)));

        Assert.Equal(
            404,
            exception.StatusCode);

        Assert.Equal(
            "rich_text.reference.not_found",
            exception.Code);
    }

    [Fact]
    public async Task
        Resolve_ArtifactVersionRejectsVersionFromDifferentArtifact()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var first =
            NewArtifact(
                organizationId,
                "Artifact A");

        var second =
            NewArtifact(
                organizationId,
                "Artifact B");

        var firstVersion =
            NewVersion(
                first.Id,
                1);

        var secondVersion =
            NewVersion(
                second.Id,
                1);

        db.Artifacts.AddRange(
            first,
            second);

        db.ArtifactVersions.AddRange(
            firstVersion,
            secondVersion);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Artifact
                            .View
                    });

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextReferenceTenantException>(
                    () =>
                        service.ResolveAsync(
                            db,
                            organizationId,
                            Resolve(
                                GovernedRichTextReferenceTargetTypes
                                    .ArtifactVersion,
                                first.Id,
                                secondVersion.Id)));

        Assert.Equal(
            404,
            exception.StatusCode);
    }

    [Fact]
    public async Task
        Resolve_EvidenceRequiresFinalizedReleasedPinnedVersion()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId,
                "Finalized evidence");

        var draftVersion =
            NewVersion(
                artifact.Id,
                1);

        draftVersion.LifecycleState =
            "Draft";

        draftVersion.StorageState =
            "Quarantined";

        var finalizedVersion =
            NewVersion(
                artifact.Id,
                2);

        artifact.CurrentVersionId =
            finalizedVersion.Id;

        artifact.CurrentFinalizedVersionId =
            finalizedVersion.Id;

        db.Artifacts.Add(
            artifact);

        db.ArtifactVersions.AddRange(
            draftVersion,
            finalizedVersion);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Artifact
                            .View
                    });

        await Assert.ThrowsAsync<
            GovernedRichTextReferenceTenantException>(
                () =>
                    service.ResolveAsync(
                        db,
                        organizationId,
                        Resolve(
                            GovernedRichTextReferenceTargetTypes
                                .Evidence,
                            artifact.Id,
                            draftVersion.Id)));

        var resolved =
            await service.ResolveAsync(
                db,
                organizationId,
                Resolve(
                    GovernedRichTextReferenceTargetTypes
                        .Evidence,
                    artifact.Id,
                    finalizedVersion.Id));

        Assert.Equal(
            finalizedVersion.Id,
            resolved.TargetVersionId);
    }

    [Fact]
    public async Task
        Resolve_EvidencePinnedFinalizedVersionRemainsResolvableAfterNewerFinalization()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            NewArtifact(
                organizationId,
                "Historical evidence");

        var historicalVersion =
            NewVersion(
                artifact.Id,
                1);

        var currentVersion =
            NewVersion(
                artifact.Id,
                2);

        artifact.CurrentVersionId =
            currentVersion.Id;

        artifact.CurrentFinalizedVersionId =
            currentVersion.Id;

        db.Artifacts.Add(
            artifact);

        db.ArtifactVersions.AddRange(
            historicalVersion,
            currentVersion);

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Artifact
                            .View
                    });

        var resolved =
            await service.ResolveAsync(
                db,
                organizationId,
                Resolve(
                    GovernedRichTextReferenceTargetTypes
                        .Evidence,
                    artifact.Id,
                    historicalVersion.Id));

        Assert.Equal(
            historicalVersion.Id,
            resolved.TargetVersionId);

        Assert.NotEqual(
            artifact.CurrentFinalizedVersionId,
            resolved.TargetVersionId);
    }

    [Fact]
    public async Task
        Resolve_FrameworkRequirementUsesLogicalIdentityAndPinnedVersion()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var logicalId =
            Guid.NewGuid();

        var versionOne =
            Guid.NewGuid();

        var versionTwo =
            Guid.NewGuid();

        db.FrameworkNodes.AddRange(
            NewFrameworkRequirement(
                logicalId,
                versionOne,
                "AC.1",
                "Version one"),
            NewFrameworkRequirement(
                logicalId,
                versionTwo,
                "AC.1",
                "Version two"));

        await db.SaveChangesAsync();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Framework
                            .View
                    });

        var resolved =
            await service.ResolveAsync(
                db,
                organizationId,
                Resolve(
                    GovernedRichTextReferenceTargetTypes
                        .FrameworkRequirement,
                    logicalId,
                    versionTwo));

        Assert.Equal(
            logicalId,
            resolved.TargetObjectId);

        Assert.Equal(
            versionTwo,
            resolved.TargetVersionId);

        Assert.Contains(
            "Version two",
            resolved.DisplayLabel,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task
        Resolve_ObjectiveRequiresAssessmentAndObjectivePermissions()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessment =
            NewAssessment(
                "Objective assessment");

        var node =
            NewObjective(
                assessment.Id,
                "AC.L2-3.1.1[a]",
                "Authorized users");

        db.Assessments.Add(
            assessment);

        db.AssessmentFrameworkNodes.Add(
            node);

        await db.SaveChangesAsync();

        var insufficient =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Assessment
                            .View
                    });

        var hidden =
            await Assert.ThrowsAsync<
                GovernedRichTextReferenceTenantException>(
                    () =>
                        insufficient.ResolveAsync(
                            db,
                            organizationId,
                            Resolve(
                                GovernedRichTextReferenceTargetTypes
                                    .Objective,
                                node.Id,
                                node.FrameworkVersionId)));

        Assert.Equal(
            404,
            hidden.StatusCode);

        var allowed =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Assessment
                            .View,
                        ArtyPermissions
                            .AssessmentObjective
                            .View
                    });

        var resolved =
            await allowed.ResolveAsync(
                db,
                organizationId,
                Resolve(
                    GovernedRichTextReferenceTargetTypes
                        .Objective,
                    node.Id,
                    node.FrameworkVersionId));

        Assert.Equal(
            node.Id,
            resolved.TargetObjectId);
    }

    [Fact]
    public async Task
        Resolve_DocumentSectionFailsClosedUntilStableSectionIdentityExists()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Document
                            .View
                    });

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextReferenceTenantException>(
                    () =>
                        service.ResolveAsync(
                            db,
                            organizationId,
                            new
                                GovernedRichTextReferenceResolveRequest(
                                    GovernedRichTextReferenceTargetTypes
                                        .DocumentSection,
                                    Guid.NewGuid(),
                                    null,
                                    "section-1",
                                    "Section")));

        Assert.Equal(
            404,
            exception.StatusCode);

        Assert.Equal(
            "rich_text.reference.document_section_unavailable",
            exception.Code);
    }

    [Fact]
    public async Task
        Search_RejectsUnknownTargetType()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var service =
            CreateService(
                organizationId,
                permissions:
                    new[]
                    {
                        ArtyPermissions
                            .Assessment
                            .View
                    });

        var exception =
            await Assert.ThrowsAsync<
                GovernedRichTextReferenceTenantException>(
                    () =>
                        service.SearchAsync(
                            db,
                            organizationId,
                            Search(
                                targetTypes:
                                    new[]
                                    {
                                        "NotARealArtyObject"
                                    })));

        Assert.Equal(
            400,
            exception.StatusCode);
    }

    private static
        GovernedRichTextReferenceSearchRequest
        Search(
            IReadOnlyList<string>? targetTypes =
                null) =>
        new(
            Search:
                null,
            TargetTypes:
                targetTypes,
            CurrentAssessmentId:
                null,
            Take:
                20);

    private static
        GovernedRichTextReferenceResolveRequest
        Resolve(
            string targetType,
            Guid targetId,
            Guid? versionId =
                null) =>
        new(
            targetType,
            targetId,
            versionId,
            null,
            "Reference");

    private static
        GovernedRichTextReferenceTenantService
        CreateService(
            Guid organizationId,
            Guid? assessmentId =
                null,
            IEnumerable<string>? permissions =
                null)
    {
        var current =
            new ActiveSecurityContext(
                UserId:
                    Guid.NewGuid(),
                TargetOrganizationId:
                    organizationId,
                ActorOrganizationId:
                    organizationId,
                AssessmentId:
                    assessmentId,
                AccessPath:
                    AccessPath.DirectMember,
                Designation:
                    null,
                AccessGrantId:
                    null,
                Permissions:
                    new HashSet<string>(
                        permissions ??
                            Array.Empty<string>(),
                        StringComparer.Ordinal));

        return new
            GovernedRichTextReferenceTenantService(
                new StaticSecurityContext(
                    current));
    }

    private static TenantDbContext
        CreateDb()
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

    private static Assessment
        NewAssessment(
            string name)
    {
        return new Assessment
        {
            Id =
                Guid.NewGuid(),
            Name =
                name,
            Framework =
                "CMMC",
            Level =
                "2",
            Revision =
                "2",
            AssessmentType =
                "Certification",
            Status =
                "In Progress",
            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private static Artifact
        NewArtifact(
            Guid organizationId,
            string name)
    {
        return new Artifact
        {
            Id =
                Guid.NewGuid(),
            AssessmentId =
                null,
            OwnerOrganizationId =
                organizationId,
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
                name,
            Status =
                "Pending",
            MetadataJson =
                "{}",
            ProvenanceJson =
                "{}",
            IsDeleted =
                false,
            IsArchived =
                false,
            CreatedAtUtc =
                DateTime.UtcNow,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static ArtifactVersion
        NewVersion(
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
                $"tests/{Guid.NewGuid():N}",
            ContentType =
                "text/plain",
            FileSizeBytes =
                10,
            Sha256Hash =
                new string(
                    'a',
                    64),
            LifecycleState =
                "Finalized",
            StorageState =
                "Released",
            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private static
        AssessmentArtifactAssociation
        NewAssociation(
            Guid organizationId,
            Guid assessmentId,
            Artifact artifact)
    {
        return new AssessmentArtifactAssociation
        {
            AssessmentId =
                assessmentId,
            ArtifactId =
                artifact.Id,
            ArtifactVersionId =
                null,
            ArtifactOwnerOrganizationId =
                organizationId,
            ArtifactSourceDataInstanceId =
                artifact.SourceDataInstanceId,
            OwnershipKindSnapshot =
                artifact.OwnershipKind,
            ArtifactNameSnapshot =
                artifact.Name,
            RelationshipType =
                "AssessmentEvidence",
            IsActive =
                true,
            LinkedByUserId =
                Guid.NewGuid(),
            ActorOrganizationId =
                organizationId,
            AccessPath =
                AccessPath.DirectMember
                    .ToString(),
            LinkedAtUtc =
                DateTime.UtcNow,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static AssessmentFinding
        NewFinding(
            Guid assessmentId,
            string referenceCode,
            string title)
    {
        return new AssessmentFinding
        {
            AssessmentId =
                assessmentId,
            ReferenceCode =
                referenceCode,
            Title =
                title,
            Statement =
                title,
            FindingTypeKey =
                "Gap",
            LifecycleState =
                "Open",
            CreatedByUserId =
                Guid.NewGuid(),
            CreatedAtUtc =
                DateTime.UtcNow,
            ConcurrencyToken =
                Guid.NewGuid()
        };
    }

    private static FrameworkNode
        NewFrameworkRequirement(
            Guid logicalNodeId,
            Guid frameworkVersionId,
            string code,
            string title)
    {
        return new FrameworkNode
        {
            Id =
                Guid.NewGuid(),
            LogicalNodeId =
                logicalNodeId,
            FrameworkVersionId =
                frameworkVersionId,
            Key =
                code,
            CanonicalType =
                FrameworkNodeTypes.Requirement,
            DisplayType =
                "Requirement",
            Code =
                code,
            Title =
                title,
            IsAssessable =
                true
        };
    }

    private static
        AssessmentFrameworkNode
        NewObjective(
            Guid assessmentId,
            string code,
            string title)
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
            NodeKey =
                code,
            CanonicalType =
                FrameworkNodeTypes.Objective,
            DisplayType =
                "Objective",
            Code =
                code,
            Title =
                title,
            IsAssessable =
                true,
            WorkflowState =
                "NeedsEvidence",
            CreatedAtUtc =
                DateTime.UtcNow
        };
    }

    private sealed class
        StaticSecurityContext
        : ICurrentSecurityContext
    {
        private readonly ActiveSecurityContext
            _current;

        public StaticSecurityContext(
            ActiveSecurityContext current)
        {
            _current =
                current;
        }

        public Task<ActiveSecurityContext?>
            GetCurrentAsync(
                CancellationToken cancellationToken =
                    default) =>
            Task.FromResult<
                ActiveSecurityContext?>(
                    _current);
    }
}
