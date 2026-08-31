using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class
    CanonicalArtifactMigrationSynchronizerTests
{
    [Fact]
    public async Task
        Synchronize_BackfillsCanonicalLegacyArtifactState()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Legacy Assessment"
            };

        var version =
            new ArtifactVersion
            {
                Id =
                    Guid.NewGuid(),

                VersionNumber =
                    1,

                FileName =
                    "legacy-evidence.json",

                StorageObjectKey =
                    "trusted/legacy-evidence.json",

                ContentType =
                    "application/json",

                FileSizeBytes =
                    128,

                Sha256Hash =
                    new string(
                        'a',
                        64),

                StorageState =
                    "Released",

                AuthorityEpoch =
                    0,

                CreatedBy =
                    Guid.NewGuid()
                        .ToString(),

                CreatedAtUtc =
                    DateTime.UtcNow
                        .AddDays(-1)
            };

        var artifact =
            new Artifact
            {
                Id =
                    Guid.NewGuid(),

                AssessmentId =
                    assessment.Id,

                OwnerOrganizationId =
                    null,

                OwnershipKind =
                    "Organization",

                SourceType =
                    "Legacy",

                CollectionMethod =
                    "Manual",

                AuthorityEpoch =
                    0,

                Name =
                    "Legacy Evidence",

                Status =
                    "Pending",

                CreatedAtUtc =
                    DateTime.UtcNow
                        .AddDays(-2)
            };

        version.ArtifactId =
            artifact.Id;

        artifact.Versions.Add(
            version);

        db.Assessments.Add(
            assessment);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        var result =
            await CanonicalArtifactMigrationSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId);

        var persistedArtifact =
            await db.Artifacts
                .SingleAsync(
                    x =>
                        x.Id ==
                            artifact.Id);

        var persistedVersion =
            await db.ArtifactVersions
                .SingleAsync(
                    x =>
                        x.Id ==
                            version.Id);

        var file =
            await db.ArtifactFiles
                .SingleAsync(
                    x =>
                        x.ArtifactVersionId ==
                            version.Id);

        var association =
            await db.AssessmentArtifactAssociations
                .SingleAsync(
                    x =>
                        x.AssessmentId ==
                            assessment.Id &&
                        x.ArtifactId ==
                            artifact.Id);

        Assert.Equal(
            organizationId,
            persistedArtifact
                .OwnerOrganizationId);

        Assert.Equal(
            "Organization",
            persistedArtifact
                .OwnershipKind);

        Assert.Equal(
            1,
            persistedArtifact
                .AuthorityEpoch);

        Assert.Equal(
            1,
            persistedVersion
                .AuthorityEpoch);

        Assert.Equal(
            version.StorageObjectKey,
            file.StorageObjectKey);

        Assert.Equal(
            version.Sha256Hash,
            file.Sha256Hash);

        Assert.Equal(
            organizationId,
            association
                .ArtifactOwnerOrganizationId);

        Assert.Equal(
            artifact.CurrentFinalizedVersionId ??
                artifact.CurrentVersionId,
            association
                .ArtifactVersionId);

        Assert.Equal(
            1,
            result.ArtifactsUpdated);

        Assert.Equal(
            1,
            result.VersionsUpdated);

        Assert.Equal(
            1,
            result.FilesCreated);

        Assert.Equal(
            1,
            result.AssociationsCreated);
    }

    [Fact]
    public async Task
        Synchronize_ClassifiesKnownLegacyArtimationEvidence()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var artifact =
            new Artifact
            {
                Id =
                    Guid.NewGuid(),

                OwnerOrganizationId =
                    null,

                OwnershipKind =
                    "Organization",

                SourceType =
                    "Legacy",

                CollectionMethod =
                    "Manual",

                AuthorityEpoch =
                    0,

                Name =
                    "Generated Evidence",

                Status =
                    "Pending"
            };

        db.Artifacts.Add(
            artifact);

        db.Set<ArtimationEvidenceOutput>()
            .Add(
                new ArtimationEvidenceOutput
                {
                    Id =
                        Guid.NewGuid(),

                    MaterializationId =
                        Guid.NewGuid(),

                    ArtifactId =
                        artifact.Id,

                    OutputKey =
                        "primary",

                    Kind =
                        "json",

                    FileName =
                        "generated.json",

                    ContentType =
                        "application/json",

                    ExpectedSha256 =
                        new string(
                            'b',
                            64),

                    SourceMetadataJson =
                        "{}"
                });

        await db.SaveChangesAsync();

        var result =
            await CanonicalArtifactMigrationSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId);

        var persisted =
            await db.Artifacts
                .SingleAsync(
                    x =>
                        x.Id ==
                            artifact.Id);

        Assert.Equal(
            "Artimation",
            persisted.SourceType);

        Assert.Equal(
            "Artimation",
            persisted.CollectionMethod);

        Assert.Equal(
            "Artimation",
            persisted.SourceSystem);

        Assert.Equal(
            1,
            result
                .ArtimationArtifactsClassified);
    }

    [Fact]
    public async Task
        Synchronize_IsIdempotent()
    {
        await using var db =
            CreateDb();

        var organizationId =
            Guid.NewGuid();

        var assessment =
            new Assessment
            {
                Id =
                    Guid.NewGuid(),

                Name =
                    "Assessment"
            };

        var artifact =
            new Artifact
            {
                Id =
                    Guid.NewGuid(),

                AssessmentId =
                    assessment.Id,

                OwnerOrganizationId =
                    null,

                OwnershipKind =
                    "Organization",

                AuthorityEpoch =
                    0,

                Name =
                    "Evidence",

                Status =
                    "Pending"
            };

        var version =
            new ArtifactVersion
            {
                ArtifactId =
                    artifact.Id,

                VersionNumber =
                    1,

                FileName =
                    "evidence.txt",

                StorageObjectKey =
                    "trusted/evidence.txt",

                ContentType =
                    "text/plain",

                FileSizeBytes =
                    10,

                Sha256Hash =
                    new string(
                        'c',
                        64),

                StorageState =
                    "Released",

                AuthorityEpoch =
                    0
            };

        artifact.Versions.Add(
            version);

        db.Assessments.Add(
            assessment);

        db.Artifacts.Add(
            artifact);

        await db.SaveChangesAsync();

        _ =
            await CanonicalArtifactMigrationSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId);

        var second =
            await CanonicalArtifactMigrationSynchronizer
                .SynchronizeAsync(
                    db,
                    organizationId);

        Assert.Equal(
            0,
            second.ArtifactsUpdated);

        Assert.Equal(
            0,
            second.VersionsUpdated);

        Assert.Equal(
            0,
            second.FilesCreated);

        Assert.Equal(
            0,
            second.AssociationsCreated);

        Assert.Single(
            db.ArtifactFiles);

        Assert.Single(
            db.AssessmentArtifactAssociations);
    }

    [Fact]
    public async Task
        Synchronize_FailsClosedOnOrganizationOwnershipDrift()
    {
        await using var db =
            CreateDb();

        var targetOrganizationId =
            Guid.NewGuid();

        db.Artifacts.Add(
            new Artifact
            {
                OwnerOrganizationId =
                    Guid.NewGuid(),

                OwnershipKind =
                    "Organization",

                Name =
                    "Wrong owner",

                Status =
                    "Pending"
            });

        await db.SaveChangesAsync();

        var exception =
            await Assert.ThrowsAsync<
                InvalidOperationException>(
                    () =>
                        CanonicalArtifactMigrationSynchronizer
                            .SynchronizeAsync(
                                db,
                                targetOrganizationId));

        Assert.Contains(
            "attributed to Organization",
            exception.Message,
            StringComparison.Ordinal);
    }

    private static TenantDbContext
        CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                    TenantDbContext>()
                .UseInMemoryDatabase(
                    $"canonical-artifact-migration-{Guid.NewGuid():N}")
                .Options;

        return new TenantDbContext(
            options);
    }
}