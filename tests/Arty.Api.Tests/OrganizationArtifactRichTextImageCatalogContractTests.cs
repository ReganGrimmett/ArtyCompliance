namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactRichTextImageCatalogContractTests
{
    [Fact]
    public void
        Endpoint_UsesArtifactScopedReadPermission()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactRichTextAssetEndpoints.cs");

        Assert.Matches(
            @"MapGet\(\s*""""\s*,\s*ListReleasedAsync\)",
            source);

        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Catalog_RequiresExactOrganizationAndArtifactOwnership()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.Catalog.cs");

        Assert.Contains(
            "asset.OrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "command.OrganizationId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.ArtifactId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "command.ArtifactId",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireArtifactAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Catalog_ReturnsOnlyFullyReleasedCleanVerifiedAssets()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.Catalog.cs");

        Assert.Contains(
            "OrganizationArtifactRichTextAssetStatuses",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Released",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactMalwareScanStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Clean",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.SignatureVerified",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.SignatureVerifiedAtUtc",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Catalog_IsReadOnlyPagedAndBounded()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.Catalog.cs");

        Assert.Contains(
            ".AsNoTracking()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "pageSize >",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "50)",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Skip(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Take(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Catalog_DoesNotExposeStorageOrAuthorizationSecrets()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactRichTextAssetTenantService.Catalog.cs");

        Assert.DoesNotContain(
            "StorageObjectKey",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ProviderSessionId",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "DownloadUri",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "RequiredHeaders",
            source,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepoFile(
            params string[] segments)
    {
        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    FindRepositoryRoot()
                }
                .Concat(
                    segments)
                .ToArray()));
    }

    private static string
        FindRepositoryRoot()
    {
        DirectoryInfo? directory =
            new(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var apiProject =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api",
                    "Arty.Api.csproj");

            var testProject =
                Path.Combine(
                    directory.FullName,
                    "tests",
                    "Arty.Api.Tests",
                    "Arty.Api.Tests.csproj");

            if (
                File.Exists(
                    apiProject) &&
                File.Exists(
                    testProject))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new
            DirectoryNotFoundException(
                "Arty repository root could not be located.");
    }
}
