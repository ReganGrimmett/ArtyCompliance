using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactQuarantineModelTests
{
    [Fact]
    public void ScanAttempt_IsUniquePerArtifactVersion()
    {
        using var db = CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(ArtifactMalwareScan))!;

        Assert.Contains(
            entity.GetIndexes(),
            x =>
                x.IsUnique &&
                x.Properties
                    .Select(p => p.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ArtifactMalwareScan
                                    .ArtifactVersionId),

                            nameof(
                                ArtifactMalwareScan
                                    .AttemptNumber)
                        }));
    }

    [Fact]
    public void TerminalScan_IsImmutable()
    {
        using var db = CreateDb();

        var scan = Scan("Clean");

        db.Add(scan);
        db.SaveChanges();

        scan.DetectionName =
            "Changed";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    [Fact]
    public void StorageTransition_IsImmutable()
    {
        using var db = CreateDb();

        var transition =
            new ArtifactStorageStateTransition
            {
                OrganizationId = Guid.NewGuid(),
                AssessmentId = Guid.NewGuid(),
                ArtifactId = Guid.NewGuid(),
                ArtifactVersionId = Guid.NewGuid(),
                FromState = "Quarantined",
                ToState = "Released",
                ReasonCode = "test"
            };

        db.Add(transition);
        db.SaveChanges();

        transition.ReasonCode =
            "rewritten";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    [Fact]
    public void DirectStorageStateMutation_IsRejected()
    {
        using var db = CreateDb();

        var version =
            Version();

        db.Add(version);
        db.SaveChanges();

        version.StorageState =
            "Released";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    private static ArtifactMalwareScan Scan(
        string status)
    {
        return new ArtifactMalwareScan
        {
            OrganizationId = Guid.NewGuid(),
            AssessmentId = Guid.NewGuid(),
            ArtifactId = Guid.NewGuid(),
            ArtifactVersionId = Guid.NewGuid(),
            AttemptNumber = 1,
            Status = status
        };
    }

    private static ArtifactVersion Version()
    {
        return new ArtifactVersion
        {
            ArtifactId = Guid.NewGuid(),
            VersionNumber = 1,
            FileName = "evidence.pdf",
            StorageObjectKey = "quarantine/test",
            ContentType = "application/pdf",
            FileSizeBytes = 10,
            Sha256Hash = new string('a', 64),
            StorageState = "Quarantined"
        };
    }

    private static TenantDbContext CreateDb()
    {
        var options =
            new DbContextOptionsBuilder<
                TenantDbContext>()
                .UseInMemoryDatabase(
                    Guid.NewGuid().ToString())
                .Options;

        return new TenantDbContext(options);
    }
}