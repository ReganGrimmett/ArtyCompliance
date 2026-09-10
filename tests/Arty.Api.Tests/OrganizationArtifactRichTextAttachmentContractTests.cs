using Arty.Application.Artifacts;

namespace Arty.Api.Tests;

public sealed class
    OrganizationArtifactRichTextAttachmentContractTests
{
    private static readonly string
        RepositoryRoot =
            FindRepositoryRoot();

    private static string Read(
        string relativePath)
    {
        return File.ReadAllText(
            Path.Combine(
                RepositoryRoot,
                relativePath.Replace(
                    '/',
                    Path.DirectorySeparatorChar)));
    }

    [Fact]
    public void DefaultLimits_SupportLargeEnterpriseAttachments()
    {
        var limits =
            OrganizationArtifactRichTextAttachmentLimits
                .Default;

        Assert.Equal(
            100L *
            1024 *
            1024,
            limits.MaxFileBytes);

        Assert.Equal(
            8 *
            1024 *
            1024,
            limits.PartSizeBytes);

        Assert.Equal(
            16,
            limits.MaximumPartCount);

        Assert.True(
            limits.MultipartCapacityBytes >=
            limits.MaxFileBytes);
    }

    [Fact]
    public void Limits_RejectInsufficientMultipartCapacity()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
            () =>
                new
                    OrganizationArtifactRichTextAttachmentLimits(
                        MaxFileBytes:
                            100L *
                            1024 *
                            1024,

                        PartSizeBytes:
                            1024,

                        MaximumPartCount:
                            1,

                        SessionLifetime:
                            TimeSpan.FromHours(
                                1))
                    .Validate());
    }

    [Fact]
    public void Service_AllowsOnlyPdfAndOpenXmlOfficeAttachments()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "[\".pdf\"]",
                "\"application/pdf\"",
                "[\".docx\"]",
                "wordprocessingml.document",
                "[\".xlsx\"]",
                "spreadsheetml.sheet",
                "[\".pptx\"]",
                "presentationml.presentation"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Service_DoesNotAllowExecutableWebVectorOrGenericZipFormats()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "[\".exe\"]",
                "[\".dll\"]",
                "[\".msi\"]",
                "[\".html\"]",
                "[\".htm\"]",
                "[\".svg\"]",
                "[\".zip\"]",
                "[\".docm\"]",
                "[\".xlsm\"]",
                "[\".pptm\"]"
            })
        {
            Assert.DoesNotContain(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Service_PreservesExactOrganizationArtifactOperationIdempotency()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        Assert.Contains(
            "x.OrganizationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.ArtifactId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "x.OperationId ==",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "EnsureOperationMatches(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Service_VerifiesMultipartAndProviderCompletionIntegrity()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "ExpectedPartBytes(",
                "part.ReportedBytes !=",
                "completedParts.Sum(",
                "stored.StorageObjectKey",
                "stored.Bytes !=",
                "stored.Sha256"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Service_PersistsQuarantineBeforeSecurityInspection()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        var quarantine =
            System.Text.RegularExpressions.Regex.Match(
                source,
                @"OrganizationArtifactRichTextAttachmentStatuses\s*\.Quarantined");

        Assert.True(
            quarantine.Success);

        var save =
            source.IndexOf(
                "await SaveAsync(",
                quarantine.Index +
                    quarantine.Length,
                StringComparison.Ordinal);

        Assert.True(
            save >=
            0);

        var verify =
            source.IndexOf(
                "return await VerifyAndStartScanAsync(",
                save,
                StringComparison.Ordinal);

        Assert.True(
            verify >
            save);
    }

    [Fact]
    public void Service_ReverifiesEntireStoredObjectAndOpenXmlPackageIdentity()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "IncrementalHash.CreateHash(",
                "HashAlgorithmName.SHA256",
                "actualSha256",
                "asset.ExpectedSha256",
                "ZipArchive(",
                "\"[Content_Types].xml\"",
                "\"word/document.xml\"",
                "\"xl/workbook.xml\"",
                "\"ppt/presentation.xml\"",
                "FileOptions.DeleteOnClose"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Service_VerifiesScannerResultAgainstExactQuarantinedObject()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        Assert.Contains(
            "ArtifactMalwareScanResultVerifier",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.StorageObjectKey",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.ExpectedBytes",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "asset.ExpectedSha256",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Service_ReleasesOnlyMalwareCleanAttachments()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        Assert.Contains(
            "ArtifactMalwareScanStates.Clean",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ArtifactMalwareScanStates.Malicious",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"OrganizationArtifactRichTextAttachmentStatuses\s*\.Released",
            source);

        Assert.Matches(
            @"OrganizationArtifactRichTextAttachmentSecurityStates\s*\.Released",
            source);
    }

    [Fact]
    public void Service_AuthorizesDownloadOnlyAfterFullRelease()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        Assert.Contains(
            "AuthorizeViewAsync(",
            source,
            StringComparison.Ordinal);

        Assert.Matches(
            @"OrganizationArtifactRichTextAttachmentStatuses\s*\.Released",
            source);

        Assert.Matches(
            @"OrganizationArtifactRichTextAttachmentSecurityStates\s*\.Released",
            source);

        Assert.Contains(
            "ArtifactMalwareScanStates.Clean",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!asset.SignatureVerified",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "!asset.SignatureVerifiedAtUtc.HasValue",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AuthorizeDownloadAsync(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Service_EnforcesSafeSignedDownloadAuthorization()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        foreach (
            var marker
            in new[]
            {
                "Uri.UriSchemeHttps",
                "uri.UserInfo",
                "uri.Fragment",
                "\"Authorization\"",
                "\"Cookie\"",
                "\"Proxy-Authorization\"",
                "authorization.RequiredHeaders.Count >"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Catalog_ReturnsOnlyExactScopeReleasedCleanVerifiedAttachments()
    {
        var source =
            Read(
                "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.Catalog.cs");

        foreach (
            var marker
            in new[]
            {
                "asset.OrganizationId ==",
                "asset.ArtifactId ==",
                "OrganizationArtifactRichTextAttachmentStatuses",
                ".Released",
                "OrganizationArtifactRichTextAttachmentSecurityStates",
                "ArtifactMalwareScanStates",
                ".Clean",
                "asset.SignatureVerified",
                "asset.SignatureVerifiedAtUtc",
                "asset.ReleasedAtUtc",
                ".AsNoTracking()"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }

        foreach (
            var forbidden
            in new[]
            {
                "StorageObjectKey,",
                "ProviderSessionId,",
                "DownloadUri,",
                "RequiredHeaders,"
            })
        {
            Assert.DoesNotContain(
                forbidden,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Endpoint_UsesArtifactScopedTargetBoundaryAndPermissions()
    {
        var source =
            Read(
                "apps/arty-api/Endpoints/OrganizationArtifactRichTextAttachmentEndpoints.cs");

        Assert.Contains(
            "/rich-text-attachments",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".EnforceTargetOrganizationBoundary()",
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

        Assert.DoesNotContain(
            "AuthorizePreviewAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "PreviewTenantService",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_RegistersConfigurableLimitsAndAttachmentEndpoints()
    {
        var source =
            Read(
                "apps/arty-api/Program.cs");

        foreach (
            var marker
            in new[]
            {
                "Artifacts:RichTextAttachments:MaxFileBytes",
                "Artifacts:RichTextAttachments:PartSizeBytes",
                "Artifacts:RichTextAttachments:MaximumPartCount",
                "Artifacts:RichTextAttachments:SessionLifetimeMinutes",
                "configuredRichTextAttachmentLimits",
                "MapOrganizationArtifactRichTextAttachmentEndpoints"
            })
        {
            Assert.Contains(
                marker,
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AttachmentLifecycle_PreservesEvidenceVersionsAndValidatesGrammar()
    {
        var service = Read(
            "apps/arty-api/Data/Tenant/Artifacts/OrganizationArtifactRichTextAttachmentTenantService.cs");

        Assert.DoesNotContain("new ArtifactVersion", service, StringComparison.Ordinal);
        Assert.DoesNotContain("CurrentVersionId =", service, StringComparison.Ordinal);

        const string json = """
            {
              "type": "doc",
              "content": [
                {
                  "type": "governedAttachment",
                  "attrs": {
                    "attachmentId": "11111111-1111-1111-1111-111111111111"
                  }
                }
              ]
            }
            """;

        var normalized = Arty.Application.RichText.GovernedRichTextRules.Normalize(1, json);
        Assert.NotNull(normalized);

        var ids = Arty.Application.RichText.GovernedRichTextRules.ExtractAttachmentIds(
            normalized!.SchemaVersion, normalized.ContentJson);

        Assert.Equal(
            Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Assert.Single(ids));

        var invalidIdentity = json.Replace(
            "11111111-1111-1111-1111-111111111111",
            "00000000-0000-0000-0000-000000000000",
            StringComparison.Ordinal);

        Assert.Throws<ArgumentException>(() =>
            Arty.Application.RichText.GovernedRichTextRules.Normalize(1, invalidIdentity));

        var invalidAttribute = json.Replace(
            "\"attachmentId\":",
            "\"unapproved\": true, \"attachmentId\":",
            StringComparison.Ordinal);

        Assert.Throws<ArgumentException>(() =>
            Arty.Application.RichText.GovernedRichTextRules.Normalize(1, invalidAttribute));
    }

    private static string
        FindRepositoryRoot()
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
                        "shared")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Arty repository root could not be located.");
    }
}
