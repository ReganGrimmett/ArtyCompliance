using System.Security.Cryptography;
using System.Text;

namespace Arty.Application.Integrations.SharePoint;

public sealed record SharePointManagedDocumentImportRequest(
    Guid ManagedDocumentId,
    Guid ExpectedDocumentConcurrencyToken,
    Guid IdempotencyKey,
    string? FileNameOverride = null);

public sealed record SharePointManagedDocumentImportResult(
    Guid ImportId,
    Guid ManagedDocumentId,
    Guid ManagedDocumentVersionId,
    int VersionNumber,
    string SecurityState,
    string ImportedFileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256,
    string SourceItemId,
    string SourceETag,
    string SourceFingerprint,
    DateTime ImportedAtUtc,
    bool WasReplay);

public static class SharePointManagedDocumentImportRules
{
    public const long MaximumImportBytes =
        2L * 1024 * 1024 * 1024;

    public static void ValidateSource(
        SharePointItemDescriptor item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (
            !string.Equals(
                item.ItemType,
                "File",
                StringComparison.Ordinal))
        {
            throw Validation(
                "sharepoint.import.file_required",
                "Only SharePoint files can be imported into a governed document.");
        }

        if (
            !item.Size.HasValue ||
            item.Size.Value <= 0)
        {
            throw Validation(
                "sharepoint.import.size_invalid",
                "SharePoint file size must be greater than zero.");
        }

        if (
            item.Size.Value >
                MaximumImportBytes)
        {
            throw Validation(
                "sharepoint.import.size_exceeded",
                "SharePoint file exceeds the maximum governed import size.");
        }

        if (
            string.IsNullOrWhiteSpace(
                item.ETag))
        {
            throw Validation(
                "sharepoint.import.etag_required",
                "SharePoint file ETag is required for a consistent governed import.");
        }

        _ =
            ResolveFileName(
                item.Name,
                null);
    }

    public static string ResolveFileName(
        string sourceName,
        string? overrideName)
    {
        var selected =
            string.IsNullOrWhiteSpace(
                overrideName)
                ? sourceName
                : overrideName.Trim();

        if (
            string.IsNullOrWhiteSpace(
                selected) ||
            selected.Length > 260 ||
            selected.Any(char.IsControl) ||
            selected.Contains('/') ||
            selected.Contains('\\') ||
            selected == "." ||
            selected == "..")
        {
            throw Validation(
                "sharepoint.import.filename_invalid",
                "SharePoint import file name is invalid.");
        }

        return selected;
    }

    public static string ResolveContentType(
        string? mimeType)
    {
        if (
            string.IsNullOrWhiteSpace(
                mimeType))
        {
            return "application/octet-stream";
        }

        var normalized =
            mimeType.Trim();

        if (
            normalized.Length > 255 ||
            normalized.Any(char.IsControl))
        {
            throw Validation(
                "sharepoint.import.content_type_invalid",
                "SharePoint file content type is invalid.");
        }

        return normalized;
    }

    public static string ComputeSourceFingerprint(
        SharePointConnectionProfile profile,
        SharePointItemDescriptor item)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(item);

        ValidateSource(item);

        var canonical =
            string.Join(
                "\n",
                profile.ConnectionId.ToString("D"),
                profile.ConnectionVersionId.ToString("D"),
                profile.ConnectionFingerprint,
                profile.SiteId,
                profile.DriveId,
                item.StableItemId,
                item.ETag,
                item.Size!.Value.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                item.LastModifiedAtUtc?
                    .ToUniversalTime()
                    .ToString("O") ??
                    string.Empty);

        var hash =
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    canonical));

        return Convert
            .ToHexString(hash)
            .ToLowerInvariant();
    }

    public static void RequireSourceUnchanged(
        SharePointConnectionProfile profile,
        SharePointItemDescriptor before,
        SharePointItemDescriptor after)
    {
        var beforeFingerprint =
            ComputeSourceFingerprint(
                profile,
                before);

        var afterFingerprint =
            ComputeSourceFingerprint(
                profile,
                after);

        if (
            !string.Equals(
                beforeFingerprint,
                afterFingerprint,
                StringComparison.Ordinal))
        {
            throw Validation(
                "sharepoint.import.source_changed",
                "The SharePoint source changed during import. Retry with a new import attempt.");
        }
    }

    public static string CreateStorageObjectKey(
        Guid organizationId,
        Guid managedDocumentId,
        Guid idempotencyKey,
        string sourceFingerprint)
    {
        if (
            organizationId == Guid.Empty ||
            managedDocumentId == Guid.Empty ||
            idempotencyKey == Guid.Empty ||
            string.IsNullOrWhiteSpace(
                sourceFingerprint) ||
            sourceFingerprint.Length != 64)
        {
            throw Validation(
                "sharepoint.import.storage_identity_invalid",
                "SharePoint import storage identity is invalid.");
        }

        return string.Join(
            "/",
            $"organizations/{organizationId:D}/documents",
            "imports",
            "sharepoint",
            managedDocumentId.ToString("N"),
            idempotencyKey.ToString("N"),
            sourceFingerprint);
    }

    public static Guid CreateTransferId(
        Guid organizationId,
        Guid managedDocumentId,
        Guid idempotencyKey)
    {
        if (
            organizationId == Guid.Empty ||
            managedDocumentId == Guid.Empty ||
            idempotencyKey == Guid.Empty)
        {
            throw Validation(
                "sharepoint.import.transfer_identity_invalid",
                "SharePoint import transfer identity is invalid.");
        }

        var bytes =
            Encoding.UTF8.GetBytes(
                string.Join(
                    ":",
                    organizationId.ToString("D"),
                    managedDocumentId.ToString("D"),
                    idempotencyKey.ToString("D")));

        var hash =
            SHA256.HashData(bytes);

        return new Guid(
            hash.AsSpan(
                0,
                16));
    }

    private static SharePointIntegrationValidationException
        Validation(
            string code,
            string message)
    {
        return new SharePointIntegrationValidationException(
            code,
            message);
    }
}