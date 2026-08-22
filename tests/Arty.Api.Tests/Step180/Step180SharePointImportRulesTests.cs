using System.Net;
using System.Reflection;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Application.Artimation;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Technologies;

namespace Arty.Api.Tests.Step180;

public sealed class Step180SharePointImportRulesTests
{
    [Fact]
    public void Source_fingerprint_is_deterministic()
    {
        var profile =
            Profile();

        var item =
            Item();

        var first =
            SharePointManagedDocumentImportRules
                .ComputeSourceFingerprint(
                    profile,
                    item);

        var second =
            SharePointManagedDocumentImportRules
                .ComputeSourceFingerprint(
                    profile,
                    item);

        Assert.Equal(
            first,
            second);

        Assert.Equal(
            64,
            first.Length);
    }

    [Fact]
    public void Source_fingerprint_changes_with_etag()
    {
        var profile =
            Profile();

        var first =
            SharePointManagedDocumentImportRules
                .ComputeSourceFingerprint(
                    profile,
                    Item());

        var second =
            SharePointManagedDocumentImportRules
                .ComputeSourceFingerprint(
                    profile,
                    Item() with
                    {
                        ETag = "\"version-2\""
                    });

        Assert.NotEqual(
            first,
            second);
    }

    [Fact]
    public void Storage_key_stays_in_target_document_namespace()
    {
        var organizationId =
            Guid.NewGuid();

        var documentId =
            Guid.NewGuid();

        var key =
            SharePointManagedDocumentImportRules
                .CreateStorageObjectKey(
                    organizationId,
                    documentId,
                    Guid.NewGuid(),
                    new string('a', 64));

        Assert.StartsWith(
            $"organizations/{organizationId:D}/documents/",
            key,
            StringComparison.Ordinal);

        Assert.Contains(
            documentId.ToString("N"),
            key,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Folder_import_is_rejected()
    {
        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointManagedDocumentImportRules
                        .ValidateSource(
                            Item() with
                            {
                                ItemType = "Folder"
                            }));
    }

    [Fact]
    public void Missing_etag_is_rejected()
    {
        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointManagedDocumentImportRules
                        .ValidateSource(
                            Item() with
                            {
                                ETag = null
                            }));
    }

    [Fact]
    public void Oversize_file_is_rejected()
    {
        Assert.Throws<
            SharePointIntegrationValidationException>(
                () =>
                    SharePointManagedDocumentImportRules
                        .ValidateSource(
                            Item() with
                            {
                                Size =
                                    SharePointManagedDocumentImportRules
                                        .MaximumImportBytes +
                                    1
                            }));
    }

    [Fact]
    public void Download_uri_requires_https()
    {
        Assert.Throws<
            SharePointIntegrationRuntimeException>(
                () =>
                    SharePointDownloadNetworkPolicy
                        .ValidateUri(
                            new Uri(
                                "http://example.com/file")));
    }

    [Fact]
    public void Download_uri_rejects_localhost()
    {
        Assert.Throws<
            SharePointIntegrationRuntimeException>(
                () =>
                    SharePointDownloadNetworkPolicy
                        .ValidateUri(
                            new Uri(
                                "https://localhost/file")));
    }

    [Fact]
    public void Download_uri_rejects_private_literal_ip()
    {
        Assert.Throws<
            SharePointIntegrationRuntimeException>(
                () =>
                    SharePointDownloadNetworkPolicy
                        .ValidateUri(
                            new Uri(
                                "https://10.1.2.3/file")));
    }

    [Fact]
    public void Public_https_download_uri_passes_static_validation()
    {
        SharePointDownloadNetworkPolicy
            .ValidateUri(
                new Uri(
                    "https://contoso.sharepoint.com/file"));
    }

    [Fact]
    public void Public_import_result_exposes_no_physical_storage_identity()
    {
        var properties =
            typeof(
                SharePointManagedDocumentImportResult)
                .GetProperties(
                    BindingFlags.Public |
                    BindingFlags.Instance)
                .Select(
                    property =>
                        property.Name)
                .ToArray();

        Assert.DoesNotContain(
            properties,
            name =>
                name.Contains(
                    "StorageObject",
                    StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            properties,
            name =>
                name.Contains(
                    "DownloadUrl",
                    StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            properties,
            name =>
                name.Contains(
                    "Credential",
                    StringComparison.OrdinalIgnoreCase));
    }

    private static SharePointConnectionProfile
        Profile()
    {
        return new SharePointConnectionProfile(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            1,
            TechnologyCloudEnvironments.Commercial,
            ArtimationAuthenticationModes.ApplicationOAuth,
            new Uri(
                "https://graph.microsoft.com"),
            new Uri(
                "https://login.microsoftonline.com"),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "contoso.sharepoint.com,site,web",
            "drive-id",
            "root",
            "Sites.Selected",
            new string('b', 64));
    }

    private static SharePointItemDescriptor
        Item()
    {
        return new SharePointItemDescriptor(
            "item-id",
            "policy.pdf",
            "File",
            1024,
            DateTimeOffset.UtcNow,
            "\"version-1\"",
            "https://contoso.sharepoint.com/policy.pdf",
            "application/pdf");
    }
}