using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests;

public sealed class ArtifactUploadModelTests
{
    [Fact]
    public void UploadSessionConcurrencyToken_IsConfigured()
    {
        using var db =
            CreateDb();

        var property =
            db.Model
                .FindEntityType(
                    typeof(ArtifactUploadSession))!
                .FindProperty(
                    nameof(
                        ArtifactUploadSession
                            .ConcurrencyToken))!;

        Assert.True(
            property.IsConcurrencyToken);
    }

    [Fact]
    public void
        UploadOperationIdentity_IsUniqueWithoutNullableAssessment()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(ArtifactUploadSession))!;

        Assert.Contains(
            entity.GetIndexes(),
            index =>
                index.IsUnique &&
                index.Properties
                    .Select(
                        property =>
                            property.Name)
                    .SequenceEqual(
                        new[]
                        {
                            nameof(
                                ArtifactUploadSession
                                    .OrganizationId),

                            nameof(
                                ArtifactUploadSession
                                    .ArtifactId),

                            nameof(
                                ArtifactUploadSession
                                    .OperationId)
                        }));

        Assert.DoesNotContain(
            entity.GetIndexes()
                .Where(
                    index =>
                        index.IsUnique),
            index =>
                index.Properties
                    .Any(
                        property =>
                            property.Name ==
                                nameof(
                                    ArtifactUploadSession
                                        .AssessmentId)) &&
                index.Properties
                    .Any(
                        property =>
                            property.Name ==
                                nameof(
                                    ArtifactUploadSession
                                        .OperationId)));
    }

    [Fact]
    public void StorageObjectKey_IsUnique()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(ArtifactUploadSession))!;

        Assert.Contains(
            entity.GetIndexes(),
            x =>
                x.IsUnique &&
                x.Properties.Count == 1 &&
                x.Properties[0].Name ==
                    nameof(
                        ArtifactUploadSession
                            .StorageObjectKey));
    }

    [Fact]
    public void UploadPartIdentity_IsUnique()
    {
        using var db =
            CreateDb();

        var entity =
            db.Model.FindEntityType(
                typeof(ArtifactUploadPart))!;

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
                                ArtifactUploadPart
                                    .ArtifactUploadSessionId),

                            nameof(
                                ArtifactUploadPart
                                    .PartNumber)
                        }));
    }

    [Fact]
    public void CompletedUploadPart_IsImmutable()
    {
        using var db =
            CreateDb();

        var session =
            Session();

        var part =
            new ArtifactUploadPart
            {
                ArtifactUploadSessionId =
                    session.Id,

                PartNumber =
                    1,

                ExpectedBytes =
                    10,

                ReportedBytes =
                    10,

                Sha256 =
                    new string('a', 64),

                ProviderETag =
                    "etag"
            };

        db.AddRange(
            session,
            part);

        db.SaveChanges();

        part.ProviderETag =
            "changed";

        Assert.Throws<InvalidOperationException>(
            () => db.SaveChanges());
    }

    private static ArtifactUploadSession Session()
    {
        return new ArtifactUploadSession
        {
            OrganizationId =
                Guid.NewGuid(),

            AssessmentId =
                Guid.NewGuid(),

            ArtifactId =
                Guid.NewGuid(),

            OperationId =
                Guid.NewGuid(),

            Status =
                "Uploading",

            OriginalFileName =
                "evidence.pdf",

            NormalizedExtension =
                ".pdf",

            ContentType =
                "application/pdf",

            ExpectedBytes =
                10,

            ExpectedSha256 =
                new string('a', 64),

            PartSizeBytes =
                10,

            PartCount =
                1,

            StorageObjectKey =
                $"quarantine/{Guid.NewGuid():N}",

            ProviderSessionId =
                "provider",

            ExpiresAtUtc =
                DateTime.UtcNow.AddHours(1)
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

        return new TenantDbContext(
            options);
    }
}