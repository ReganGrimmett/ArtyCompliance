using System.IO;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactRichTextImageSecurityContractTests
{
    [Fact]
    public void UploadMutations_RecheckArtifactLifecycleBeforeAcceptingContent()
    {
        var source =
            Service();

        AssertMutableGuard(
            source,
            "AuthorizePartAsync");

        AssertMutableGuard(
            source,
            "RecordPartAsync");

        AssertMutableGuard(
            source,
            "CompleteAsync");
    }

    [Fact]
    public void Abort_RemainsAvailableForIncompleteSessionCleanup()
    {
        var source =
            Service();

        var region =
            MethodRegion(
                source,
                "AbortAsync");

        Assert.Contains(
            "RequireAssetAsync",
            region,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "RequireArtifactAsync",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "_storage.AbortAsync",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedConcurrencyToken",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ExactAssetLookup_RequiresOrganizationArtifactAndAssetIdentity()
    {
        var source =
            Service();

        var region =
            PrivateMethodRegion(
                source,
                "RequireAssetAsync");

        Assert.Matches(
            @"\b[A-Za-z_][A-Za-z0-9_]*\.Id\s*==\s*assetId\b",
            region);

        Assert.Matches(
            @"\b[A-Za-z_][A-Za-z0-9_]*\.OrganizationId\s*==\s*organizationId\b",
            region);

        Assert.Matches(
            @"\b[A-Za-z_][A-Za-z0-9_]*\.ArtifactId\s*==\s*artifactId\b",
            region);

        Assert.Contains(
            "exact Organization Artifact scope",
            region,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ArtifactOwnership_IsCheckedAgainstCanonicalOwnerOrganization()
    {
        var source =
            Service();

        var region =
            PrivateMethodRegion(
                source,
                "RequireArtifactAsync");

        Assert.Matches(
            @"\b[A-Za-z_][A-Za-z0-9_]*\.OwnerOrganizationId\s*==\s*organizationId\b",
            region);

        Assert.Contains(
            "IsDeleted",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsArchived",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "requireMutable",
            region,
            StringComparison.Ordinal);
    }

    [Fact]
    public void NarrativePersistence_RejectsCrossArtifactOrUnreleasedMedia()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artifacts",
                "OrganizationArtifactTenantService.RichTextAssets.cs");

        foreach (
            var marker
            in new[]
            {
                "asset.OrganizationId ==",
                "asset.ArtifactId ==",
                "OrganizationArtifactRichTextAssetStatuses",
                "OrganizationArtifactRichTextAssetSecurityStates",
                "ArtifactMalwareScanStates",
                "SignatureVerified",
                "SignatureVerifiedAtUtc"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "missing, belongs to another Artifact, or has not completed governed security release",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RenderAuthorization_IsReleasedCleanAndSignatureVerifiedOnly()
    {
        var source =
            Service();

        var region =
            MethodRegion(
                source,
                "AuthorizeViewAsync");

        Assert.Contains(
            "OrganizationArtifactRichTextAssetStatuses",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationArtifactRichTextAssetSecurityStates",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactMalwareScanStates.Clean",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "SignatureVerified",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "SignatureVerifiedAtUtc",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "not_released",
            region,
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewAuthorization_UsesExactScopeAndReleasedOriginal()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "asset.OrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.ArtifactId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RequireReleasedOriginal",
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
    public void ArtifactMediaEndpoints_BlockAssessmentExternalGrantScope()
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
            "AccessPath.ExternalGrant",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "current.AssessmentId.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Results.Forbid()",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void ArtifactMediaEndpoints_RequireUploadOrViewPermission()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Endpoints",
                "OrganizationArtifactRichTextAssetEndpoints.cs");

        Assert.Contains(
            "ArtyPermissions.Artifact.Upload",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtyPermissions.Artifact.View",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/preview-authorization",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "/view-authorization",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void CompletionAndAbort_UseOptimisticConcurrencyTokens()
    {
        var source =
            Service();

        Assert.Contains(
            "EnsureToken(",
            MethodRegion(
                source,
                "CompleteAsync"),
            StringComparison.Ordinal);

        Assert.Contains(
            "EnsureToken(",
            MethodRegion(
                source,
                "AbortAsync"),
            StringComparison.Ordinal);

        Assert.Contains(
            "IsConcurrencyToken()",
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "OrganizationArtifactRichTextAssetModelConfiguration.cs"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void PreviewGeneration_UsesPersistedLeaseForConcurrentGeneration()
    {
        var source =
            PreviewService();

        Assert.Contains(
            "PreviewGenerationToken",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "PreviewGenerationStartedAtUtc",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "GenerationLease",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "preview generation is already in progress",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void GovernedMedia_DoesNotCreateArtifactEvidenceVersions()
    {
        var mediaService =
            Service();

        var previewService =
            PreviewService();

        Assert.DoesNotContain(
            "new ArtifactVersion",
            mediaService,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CurrentVersionId =",
            mediaService,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "new ArtifactVersion",
            previewService,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "CurrentVersionId =",
            previewService,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactVersionId =",
            mediaService,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactVersionId =",
            previewService,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RichTextGrammar_StoresStableAssetIdentityAndRejectsSourceUrls()
    {
        var source =
            ReadRepositoryFile(
                "shared",
                "Arty.Application",
                "RichText",
                "GovernedRichTextRules.cs");

        Assert.Contains(
            "\"assetId\"",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "\"governedImage\"",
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

        Assert.Contains(
            "ImageAttributeNames",
            source,
            StringComparison.Ordinal);
    }

    private static void AssertMutableGuard(
        string source,
        string methodName)
    {
        var region =
            MethodRegion(
                source,
                methodName);

        Assert.Contains(
            "RequireArtifactAsync(",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "requireMutable:",
            region,
            StringComparison.Ordinal);

        Assert.Contains(
            "true",
            region,
            StringComparison.Ordinal);

        var mutableIndex =
            region.IndexOf(
                "RequireArtifactAsync(",
                StringComparison.Ordinal);

        var assetIndex =
            region.IndexOf(
                "RequireAssetAsync(",
                StringComparison.Ordinal);

        Assert.True(
            mutableIndex >= 0 &&
            assetIndex >
                mutableIndex,
            $"{methodName} must validate mutable Artifact ownership before loading the media asset.");
    }

    private static string Service()
    {
        return ReadRepositoryFile(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "Artifacts",
            "OrganizationArtifactRichTextAssetTenantService.cs");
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

    private static string PrivateMethodRegion(
        string source,
        string methodName)
    {
        var escapedMethodName =
            System.Text.RegularExpressions.Regex.Escape(
                methodName);

        /*
         * Match a real private method declaration rather than an
         * invocation. The return type may span multiple lines.
         *
         * Exclude braces and semicolons so the expression cannot
         * cross a completed member while looking for the name.
         */
        var declarationPattern =
            $@"(?ms)^[ \t]*private\s+" +
            $@"(?:static\s+)?" +
            $@"(?:async\s+)?" +
            $@"(?:(?!\{{|;).)*?" +
            $@"\b{escapedMethodName}\s*\(";

        var declaration =
            System.Text.RegularExpressions.Regex.Match(
                source,
                declarationPattern,
                System.Text.RegularExpressions.RegexOptions
                    .CultureInvariant);

        if (!declaration.Success)
        {
            throw new InvalidOperationException(
                $"Private method declaration was not found: {methodName}");
        }

        var followingSource =
            source[
                (declaration.Index +
                    declaration.Length)..];

        var nextMember =
            System.Text.RegularExpressions.Regex.Match(
                followingSource,
                @"(?m)^[ \t]{4}(?:public|private|internal|protected)\s+",
                System.Text.RegularExpressions.RegexOptions
                    .CultureInvariant);

        var end =
            nextMember.Success
                ? declaration.Index +
                    declaration.Length +
                    nextMember.Index
                : source.Length;

        return source[
            declaration.Index..
            end];
    }
    private static string MethodRegion(
        string source,
        string methodName)
    {
        var marker =
            $"{methodName}(";

        var start =
            source.IndexOf(
                marker,
                StringComparison.Ordinal);

        if (start < 0)
        {
            throw new InvalidOperationException(
                $"Method marker was not found: {methodName}");
        }

        var next =
            source.IndexOf(
                "    public async Task<",
                start +
                marker.Length,
                StringComparison.Ordinal);

        if (next < 0)
        {
            next =
                source.IndexOf(
                    "    private ",
                    start +
                    marker.Length,
                    StringComparison.Ordinal);
        }

        if (next < 0)
        {
            next =
                source.Length;
        }

        return source[
            start..
            next];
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
