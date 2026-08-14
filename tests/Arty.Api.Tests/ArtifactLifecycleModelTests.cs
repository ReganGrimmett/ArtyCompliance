using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactLifecycleModelTests
{
    [Fact]
    public void ArtifactConcurrencyToken_IsConfigured()
    {
        using var db =
            CreateDb();

        var property =
            db.Model
                .FindEntityType(
                    typeof(Artifact))!
                .FindProperty(
                    nameof(
                        Artifact.ConcurrencyToken))!;

        Assert.True(
            property.IsConcurrencyToken);
    }

    [Fact]
    public void LifecycleEvent_IsImmutable()
    {
        using var db =
            CreateDb();

        var entity =
            new ArtifactLifecycleEvent
            {
                AssessmentId =
                    Guid.NewGuid(),

                ArtifactId =
                    Guid.NewGuid(),

                EventType =
                    "test",

                MetadataJson =
                    "{}"
            };

        db.Add(
            entity);

        db.SaveChanges();

        entity.EventType =
            "rewritten";

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    [Fact]
    public void AssessmentVersionBinding_IsImmutable()
    {
        using var db =
            CreateDb();

        var binding =
            new AssessmentArtifactVersionBinding
            {
                AssessmentId =
                    Guid.NewGuid(),

                ArtifactId =
                    Guid.NewGuid(),

                ArtifactVersionId =
                    Guid.NewGuid(),

                BindingType =
                    "AssessmentEvidence"
            };

        db.Add(
            binding);

        db.SaveChanges();

        binding.BindingType =
            "RequirementSatisfaction";

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    [Fact]
    public void FinalizedVersion_CannotBeModified()
    {
        using var db =
            CreateDb();

        var assessment =
            Assessment();

        var artifact =
            CreateArtifact(
                assessment.Id);

        var version =
            Version(
                artifact.Id);

        version.LifecycleState =
            "Finalized";

        version.FinalizedAtUtc =
            DateTime.UtcNow;

        db.AddRange(
            assessment,
            artifact,
            version);

        db.SaveChanges();

        version.Notes =
            "Changed";

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    [Fact]
    public void ArtifactVersion_CannotBeDeleted()
    {
        using var db =
            CreateDb();

        var assessment =
            Assessment();

        var artifact =
            CreateArtifact(
                assessment.Id);

        var version =
            Version(
                artifact.Id);

        db.AddRange(
            assessment,
            artifact,
            version);

        db.SaveChanges();

        db.Remove(
            version);

        Assert.Throws<InvalidOperationException>(
            () =>
                db.SaveChanges());
    }

    private static Assessment Assessment()
    {
        return new Assessment
        {
            Name =
                "Lifecycle Assessment",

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

    private static Artifact CreateArtifact(
        Guid assessmentId)
    {
        return new Artifact
        {
            AssessmentId =
                assessmentId,

            Name =
                "Lifecycle Artifact",

            Status =
                "Pending"
        };
    }

    private static ArtifactVersion Version(
        Guid artifactId)
    {
        return new ArtifactVersion
        {
            ArtifactId =
                artifactId,

            VersionNumber =
                1,

            FileName =
                "evidence.json",

            StorageObjectKey =
                "evidence/test.json",

            ContentType =
                "application/json",

            FileSizeBytes =
                10,

            Sha256Hash =
                new string(
                    'a',
                    64)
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