using System.IO;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactRichTextImagePreviewContractTests
{
    [Fact]
    public void PreviewProcessor_UsesPinnedMitLicensedCrossPlatformSkia()
    {
        var project =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Arty.Api.csproj");

        Assert.Contains(
            "SkiaSharp",
            project,
            StringComparison.Ordinal);

        Assert.Contains(
            "4.151.2",
            project,
            StringComparison.Ordinal);

        Assert.Contains(
            "SkiaSharp.NativeAssets.Linux.NoDependencies",
            project,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewPersistence_RemainsSeparateFromArtifactVersionEvidence()
    {
        var entity =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Entities",
                "OrganizationArtifactRichTextAsset.cs");

        var service =
            PreviewService();

        Assert.Contains(
            "PreviewStorageObjectKey",
            entity,
            StringComparison.Ordinal);

        Assert.Contains(
            "PreviewSha256",
            entity,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new ArtifactVersion",
            service,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CurrentVersionId =",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactVersionId =",
            service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewGeneration_RequiresReleasedCleanVerifiedOriginal()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "RequireReleasedOriginal",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextAssetStatuses",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactMalwareScanStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SignatureVerified",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SignatureVerifiedAtUtc",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewGeneration_IsBoundedBeforeDecode()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "codec.Info",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MaxDecodedPixels",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GetScaledDimensions",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SKCodecResult.Success",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SKCubicResampler",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewGeneration_NormalizesOrientationAndProducesBoundedWebp()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "EncodedOrigin",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ApplyEncodedOrientation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SKEncodedImageFormat.Webp",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "WebpQuality",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "MaxPreviewBytes",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewOrientationRendering_UsesSamplingAwareSkiaApi()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "new SKSamplingOptions(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "SKFilterMode.Nearest",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotMatch(
            @"canvas\.DrawBitmap\(\s*source,\s*0,\s*0\s*\);",
            source);
    }
    [Fact]
    public void PreviewStorage_ReusesAuthorityAwareGovernedObjectStorage()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "IArtifactObjectStorage",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactObjectStorageSessionRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AuthorizePartAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactObjectStorageCompletionRequest",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactObjectStorageDeleteRequest",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewDownload_ReverifiesOriginalIntegrityBeforeDecode()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "IncrementalHash",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedBytes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedSha256",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "preview_original_sha256_mismatch",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewEndpoint_PreservesArtifactViewAndTargetBoundary()
    {
        var endpoint =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactRichTextAssetEndpoints.cs");

        Assert.Contains(
            "/preview-authorization",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "ResolveActorAsync",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextAssetPreviewTenantService",
            endpoint,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewLimits_AreDeploymentConfigurable()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        foreach (
            var marker
            in new[]
            {
                "PreviewMaxWidth",
                "PreviewMaxHeight",
                "PreviewMaxDecodedPixels",
                "PreviewWebpQuality",
                "PreviewMaxBytes",
                "PreviewGenerationLeaseSeconds"
            })
        {
            Assert.Contains(
                marker,
                program,
                StringComparison.Ordinal);
        }
    }

    private static string PreviewService()
    {
        return ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactRichTextAssetPreviewTenantService.cs");
    }

    private static string ReadRepositoryFile(
        params string[] segments)
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                var path =
                    segments.Aggregate(
                        directory.FullName,
                        Path.Combine);

                return File.ReadAllText(
                    path);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}
