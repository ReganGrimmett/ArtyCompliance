using Arty.Application.Artifacts;

namespace Arty.Api.Tests;

public sealed class ArtifactUploadValidationTests
{
    [Fact]
    public void ValidPdf_IsAccepted()
    {
        var result =
            ArtifactUploadValidator.Validate(
                "evidence.pdf",
                "application/pdf",
                100,
                new string('a', 64),
                ArtifactUploadLimits.Default);

        Assert.True(result.IsValid);
    }

    [Fact]
    public void PathTraversalFileName_IsRejected()
    {
        var result =
            ArtifactUploadValidator.Validate(
                "../evidence.pdf",
                "application/pdf",
                100,
                new string('a', 64),
                ArtifactUploadLimits.Default);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void UnsupportedExtension_IsRejected()
    {
        var result =
            ArtifactUploadValidator.Validate(
                "evidence.exe",
                "application/octet-stream",
                100,
                new string('a', 64),
                ArtifactUploadLimits.Default);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ContentTypeMismatch_IsRejected()
    {
        var result =
            ArtifactUploadValidator.Validate(
                "evidence.pdf",
                "application/x-msdownload",
                100,
                new string('a', 64),
                ArtifactUploadLimits.Default);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void InvalidSha256_IsRejected()
    {
        var result =
            ArtifactUploadValidator.Validate(
                "evidence.pdf",
                "application/pdf",
                100,
                "bad",
                ArtifactUploadLimits.Default);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void FileAboveTwoGigabytes_IsRejectedByDefault()
    {
        var result =
            ArtifactUploadValidator.Validate(
                "evidence.pdf",
                "application/pdf",
                ArtifactUploadLimits.Default.MaxFileBytes + 1,
                new string('a', 64),
                ArtifactUploadLimits.Default);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void StorageKey_DoesNotContainOriginalFileName()
    {
        var key =
            ArtifactUploadValidator.CreateOpaqueStorageKey(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid());

        Assert.DoesNotContain(
            "evidence",
            key,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MultipartPlan_CoversExactFileLength()
    {
        var limits =
            ArtifactUploadLimits.Default with
            {
                PartSizeBytes =
                    10
            };

        var plan =
            ArtifactUploadValidator.CreatePlan(
                "evidence.pdf",
                "application/pdf",
                25,
                new string('a', 64),
                limits);

        Assert.Equal(3, plan.PartCount);
        Assert.Equal(
            25,
            plan.Parts.Sum(x => x.ExpectedBytes));
    }
}