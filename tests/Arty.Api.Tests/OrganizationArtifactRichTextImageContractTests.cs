using System.IO;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactRichTextImageContractTests
{
    [Fact]
    public void RichTextGrammar_UsesStableAssetIdentityWithoutSrc()
    {
        var source =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "RichText",
                "GovernedRichTextRules.cs");

        Assert.Contains(
            "\"governedImage\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"assetId\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"widthPct\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"alignment\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"src\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ForbiddenPropertyNames",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AssetPersistence_IsSeparateFromArtifactVersion()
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
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.cs");

        Assert.Contains(
            "OrganizationArtifactRichTextAsset",
            entity,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ArtifactVersionId",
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
    }

    [Fact]
    public void AssetUpload_ReusesAuthorityAwareObjectStorage()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.cs");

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
            "AuthorizeDownloadAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void AssetSecurity_IsFailClosedAndSignatureVerified()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.cs");

        Assert.Contains(
            "SignatureVerified",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "image/png",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "image/jpeg",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "image/webp",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactMalwareScanStates.Clean",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextAssetSecurityStates",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void NarrativeSave_RequiresReleasedAssetReferences()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichTextAssets.cs");

        Assert.Contains(
            "ExtractImageAssetIds",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Released",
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
    }

    [Fact]
    public void DefaultSupportsHighResolutionInstructionScreenshots()
    {
        var limits =
            Arty.Application.Artifacts
                .OrganizationArtifactRichTextAssetLimits
                .Default;

        Assert.Equal(
            50L * 1024 * 1024,
            limits.MaxFileBytes);

        Assert.Equal(
            8 * 1024 * 1024,
            limits.PartSizeBytes);

        Assert.Equal(
            8,
            limits.MaximumPartCount);

        Assert.True(
            limits.MultipartCapacityBytes >=
                limits.MaxFileBytes);
    }

    [Fact]
    public void Service_UsesConfiguredFileLimitInsteadOfStaticDefault()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.cs");

        Assert.Contains(
            "_limits.MaxFileBytes",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "OrganizationArtifactRichTextAssetLimits" +
            Environment.NewLine +
            "                    .Default" +
            Environment.NewLine +
            "                    .MaxFileBytes",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_AllowsDeploymentConfigurationOfImageLimits()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "Artifacts:RichTextImages:MaxFileBytes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Artifacts:RichTextImages:PartSizeBytes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Artifacts:RichTextImages:MaximumPartCount",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Artifacts:RichTextImages:SessionLifetimeMinutes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AddSingleton",
            source,
            StringComparison.Ordinal);
    }
    [Fact]
    public void Endpoint_PreservesOrganizationArtifactSecurityBoundary()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactRichTextAssetEndpoints.cs");

        Assert.Contains(
            "EnforceTargetOrganizationBoundary",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.Upload",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ProviderDelegated",
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactIngestionEndpoints.cs"),
            StringComparison.Ordinal);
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
                        "tests"))
            )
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
