using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Evidence;

public sealed class
    ArtifactEvidenceReuseCandidateTenantServiceTests
{
    [Fact]
    public async Task
        EligibleFinalizedSource_IsReturnedForMatchingEmptyTargetRequirement()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                matchingTargetDefinition:
                    true);

        var service =
            new
                ArtifactEvidenceReuseCandidateTenantService(
                    db);

        var candidates =
            await service.ListAsync(
                setup.OrganizationId,
                setup.TargetAssessment.Id,
                setup.NowUtc);

        var candidate =
            Assert.Single(
                candidates);

        Assert.Equal(
            setup.TargetRequirement.Id,
            candidate
                .TargetAssessmentArtifactRequirementId);

        Assert.Equal(
            setup.SourceAssessment.Id,
            candidate.SourceAssessmentId);

        Assert.Equal(
            setup.SourceArtifact.Id,
            candidate.SourceArtifactId);

        Assert.Equal(
            setup.SourceVersion.Id,
            candidate.SourceArtifactVersionId);

        Assert.Equal(
            setup.SourceVersion.Sha256Hash,
            candidate.SourceSha256Hash);
    }

    [Fact]
    public async Task
        DifferentArtifactDefinitionVersion_IsNotOfferedForReuse()
    {
        await using var db =
            CreateDb();

        var setup =
            await SeedAsync(
                db,
                matchingTargetDefinition:
                    false);

        var service =
            new
                ArtifactEvidenceReuseCandidateTenantService(
                    db);

        var candidates =
            await service.ListAsync(
                setup.OrganizationId,
                setup.TargetAssessment.Id,
                setup.NowUtc);

        Assert.Empty(
            candidates);
    }

    private static async Task<Setup>
        SeedAsync(
            TenantDbContext db,
            bool matchingTargetDefinition)
    {
        var nowUtc =
            new DateTime(
                2026,
                8,
                16,
                22,
                0,
                0,
                DateTimeKind.Utc);

        var organizationId =
            Guid.NewGuid();

        var sourceAssessment =
            Assessment(
                "Prior Assessment");

        var targetAssessment =
            Assessment(
                "Current Assessment");

        var artifactDefinitionId =
            Guid.NewGuid();

        var sourceDefinitionVersionId =
            Guid.NewGuid();

        var targetDefinitionVersionId =
            matchingTargetDefinition
                ? sourceDefinitionVersionId
                : Guid.NewGuid();

        var sourceArtifact =
            new Artifact
            {
                AssessmentId =
                    sourceAssessment.Id,

                Name =
                    "Prior finalized evidence",

                Status =
                    ArtifactLifecycleStates.Finalized
            };

        var sourceVersion =
            new ArtifactVersion
            {
                ArtifactId =
                    sourceArtifact.Id,

                VersionNumber =
                    3,

                FileName =
                    "prior-evidence.pdf",

                StorageObjectKey =
                    $"evidence/{Guid.NewGuid():N}",

                ContentType =
                    "application/pdf",

                FileSizeBytes =
                    4096,

                Sha256Hash =
                    new string(
                        'b',
                        64),

                LifecycleState =
                    ArtifactVersionLifecycleStates.Finalized,

                StorageState =
                    ArtifactStorageStates.Released,

                EvidenceObservedAtUtc =
                    nowUtc.AddDays(-2),

                FreshUntilUtc =
                    nowUtc.AddDays(30),

                ExpiresAtUtc =
                    nowUtc.AddDays(30),

                FinalizedAtUtc =
                    nowUtc.AddDays(-1),

                CreatedAtUtc =
                    nowUtc.AddDays(-2)
            };

        sourceArtifact.CurrentVersionId =
            sourceVersion.Id;

        sourceArtifact.CurrentFinalizedVersionId =
            sourceVersion.Id;

        var sourceRequirement =
            new AssessmentArtifactRequirement
            {
                AssessmentId =
                    sourceAssessment.Id,

                ArtifactDefinitionId =
                    artifactDefinitionId,

                ArtifactDefinitionVersionId =
                    sourceDefinitionVersionId,

                ArtifactId =
                    sourceArtifact.Id,

                DefinitionKey =
                    "access-control-evidence",

                Name =
                    "Access control evidence",

                ArtifactType =
                    "Document",

                RequirementLevel =
                    "Required",

                CollectionMethod =
                    "Manual"
            };

        var targetRequirement =
            new AssessmentArtifactRequirement
            {
                AssessmentId =
                    targetAssessment.Id,

                ArtifactDefinitionId =
                    artifactDefinitionId,

                ArtifactDefinitionVersionId =
                    targetDefinitionVersionId,

                ArtifactId =
                    null,

                DefinitionKey =
                    "access-control-evidence",

                Name =
                    "Access control evidence",

                ArtifactType =
                    "Document",

                RequirementLevel =
                    "Required",

                CollectionMethod =
                    "Manual"
            };

        db.AddRange(
            sourceAssessment,
            targetAssessment,
            sourceArtifact,
            sourceVersion,
            sourceRequirement,
            targetRequirement);

        db.ArtifactMalwareScans.Add(
            new ArtifactMalwareScan
            {
                OrganizationId =
                    organizationId,

                AssessmentId =
                    sourceAssessment.Id,

                ArtifactId =
                    sourceArtifact.Id,

                ArtifactVersionId =
                    sourceVersion.Id,

                AttemptNumber =
                    1,

                Status =
                    ArtifactMalwareScanStates.Clean,

                VerifiedStorageObjectKey =
                    sourceVersion.StorageObjectKey,

                VerifiedBytes =
                    sourceVersion.FileSizeBytes,

                VerifiedSha256 =
                    sourceVersion.Sha256Hash,

                CompletedAtUtc =
                    nowUtc.AddHours(-1)
            });

        await db.SaveChangesAsync();

        return new Setup(
            organizationId,
            sourceAssessment,
            targetAssessment,
            sourceArtifact,
            sourceVersion,
            targetRequirement,
            nowUtc);
    }

    private static Assessment Assessment(
        string name)
    {
        return new Assessment
        {
            Name =
                name,

            Framework =
                "CMMC",

            Level =
                "2",

            Revision =
                "Rev. 2",

            AssessmentType =
                "Internal",

            CreationMode =
                "StartClean",

            RequireArtifactQaApproval =
                true
        };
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

    private sealed record Setup(
        Guid OrganizationId,
        Assessment SourceAssessment,
        Assessment TargetAssessment,
        Artifact SourceArtifact,
        ArtifactVersion SourceVersion,
        AssessmentArtifactRequirement TargetRequirement,
        DateTime NowUtc);
}
