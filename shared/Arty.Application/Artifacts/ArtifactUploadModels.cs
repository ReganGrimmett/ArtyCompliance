using System.Text.RegularExpressions;

namespace Arty.Application.Artifacts;

public static class ArtifactUploadSessionStates
{
    public const string Created =
        "Created";

    public const string Uploading =
        "Uploading";

    public const string Completing =
        "Completing";

    public const string Quarantined =
        "Quarantined";

    public const string Aborted =
        "Aborted";

    public const string Failed =
        "Failed";

    public const string Expired =
        "Expired";

    public static IReadOnlySet<string> Terminal { get; } =
        new HashSet<string>(
            new[]
            {
                Quarantined,
                Aborted,
                Failed,
                Expired
            },
            StringComparer.Ordinal);
}

public static class ArtifactStorageStates
{
    /*
     * Released is intentionally the default for evidence
     * predating the Step 162 quarantine pipeline so the
     * migration preserves established historical behavior.
     *
     * All new direct uploads are created as Quarantined.
     */
    public const string Released =
        "Released";

    public const string Quarantined =
        "Quarantined";

    public const string Rejected =
        "Rejected";

    public const string PurgePending =
        "PurgePending";

    public const string Purged =
        "Purged";}

public sealed record ArtifactUploadLimits(
    long MaxFileBytes,
    long TenantQuotaBytes,
    long MaxBatchBytes,
    int PartSizeBytes,
    int MaximumPartCount,
    TimeSpan SessionLifetime)
{
    public static ArtifactUploadLimits Default { get; } =
        new(
            MaxFileBytes:
                2L * 1024 * 1024 * 1024,

            TenantQuotaBytes:
                50L * 1024 * 1024 * 1024,

            MaxBatchBytes:
                8L * 1024 * 1024 * 1024,

            PartSizeBytes:
                8 * 1024 * 1024,

            MaximumPartCount:
                10_000,

            SessionLifetime:
                TimeSpan.FromHours(24));
}

public sealed record ArtifactUploadValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors);

public sealed record ArtifactUploadPartPlan(
    int PartNumber,
    long ExpectedBytes);

public sealed record ArtifactUploadPlan(
    string NormalizedExtension,
    string NormalizedContentType,
    string NormalizedSha256,
    int PartSizeBytes,
    int PartCount,
    IReadOnlyList<ArtifactUploadPartPlan> Parts);

public static class ArtifactUploadValidator
{
    private static readonly Regex Sha256Pattern =
        new(
            "^[a-fA-F0-9]{64}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly IReadOnlyDictionary<
        string,
        IReadOnlySet<string>>
        AllowedTypes =
            new Dictionary<
                string,
                IReadOnlySet<string>>(
                StringComparer.OrdinalIgnoreCase)
            {
                [".pdf"] =
                    Set("application/pdf"),

                [".txt"] =
                    Set(
                        "text/plain",
                        "application/octet-stream"),

                [".csv"] =
                    Set(
                        "text/csv",
                        "application/csv"),

                [".json"] =
                    Set(
                        "application/json",
                        "text/json"),

                [".png"] =
                    Set("image/png"),

                [".jpg"] =
                    Set("image/jpeg"),

                [".jpeg"] =
                    Set("image/jpeg"),

                [".docx"] =
                    Set(
                        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),

                [".xlsx"] =
                    Set(
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"),

                [".pptx"] =
                    Set(
                        "application/vnd.openxmlformats-officedocument.presentationml.presentation")
            };

    public static ArtifactUploadValidationResult Validate(
        string? fileName,
        string? contentType,
        long fileSizeBytes,
        string? expectedSha256,
        ArtifactUploadLimits limits)
    {
        ArgumentNullException.ThrowIfNull(
            limits);

        var errors =
            new List<string>();

        if (string.IsNullOrWhiteSpace(fileName))
        {
            errors.Add(
                "File name is required.");
        }
        else
        {
            if (fileName.Length > 255)
            {
                errors.Add(
                    "File name exceeds 255 characters.");
            }

            if (
                fileName.Contains('/') ||
                fileName.Contains('\\') ||
                fileName.Any(char.IsControl))
            {
                errors.Add(
                    "File name contains an invalid path or control character.");
            }

            if (!string.Equals(
                    Path.GetFileName(fileName),
                    fileName,
                    StringComparison.Ordinal))
            {
                errors.Add(
                    "File name must not contain a path.");
            }
        }

        var extension =
            string.IsNullOrWhiteSpace(fileName)
                ? string.Empty
                : Path.GetExtension(fileName)
                    .ToLowerInvariant();

        if (
            string.IsNullOrWhiteSpace(extension) ||
            !AllowedTypes.ContainsKey(extension))
        {
            errors.Add(
                "File extension is not allowed.");
        }

        var normalizedContentType =
            string.IsNullOrWhiteSpace(contentType)
                ? string.Empty
                : contentType.Trim().ToLowerInvariant();

        if (
            AllowedTypes.TryGetValue(
                extension,
                out var allowedContentTypes) &&
            !allowedContentTypes.Contains(
                normalizedContentType))
        {
            errors.Add(
                "Content type does not match the allowed types for the file extension.");
        }

        if (fileSizeBytes <= 0)
        {
            errors.Add(
                "File size must be greater than zero.");
        }

        if (fileSizeBytes > limits.MaxFileBytes)
        {
            errors.Add(
                "File exceeds the configured maximum upload size.");
        }

        if (
            string.IsNullOrWhiteSpace(expectedSha256) ||
            !Sha256Pattern.IsMatch(
                expectedSha256.Trim()))
        {
            errors.Add(
                "Expected SHA-256 must contain exactly 64 hexadecimal characters.");
        }

        if (limits.PartSizeBytes <= 0)
        {
            errors.Add(
                "Configured upload part size must be positive.");
        }

        if (limits.MaximumPartCount <= 0)
        {
            errors.Add(
                "Configured maximum part count must be positive.");
        }

        return new ArtifactUploadValidationResult(
            errors.Count == 0,
            errors);
    }

    public static ArtifactUploadPlan CreatePlan(
        string fileName,
        string contentType,
        long fileSizeBytes,
        string expectedSha256,
        ArtifactUploadLimits limits)
    {
        var validation =
            Validate(
                fileName,
                contentType,
                fileSizeBytes,
                expectedSha256,
                limits);

        if (!validation.IsValid)
        {
            throw new ArgumentException(
                validation.Errors[0]);
        }

        var partCountLong =
            (
                fileSizeBytes +
                limits.PartSizeBytes -
                1L
            ) /
            limits.PartSizeBytes;

        if (
            partCountLong >
            limits.MaximumPartCount)
        {
            throw new ArgumentException(
                "Upload requires more parts than the configured maximum.");
        }

        var partCount =
            checked(
                (int)partCountLong);

        var parts =
            new List<ArtifactUploadPartPlan>(
                partCount);

        for (
            var partNumber = 1;
            partNumber <= partCount;
            partNumber++)
        {
            var consumedBefore =
                (long)(partNumber - 1) *
                limits.PartSizeBytes;

            var remaining =
                fileSizeBytes -
                consumedBefore;

            var expectedBytes =
                Math.Min(
                    remaining,
                    limits.PartSizeBytes);

            parts.Add(
                new ArtifactUploadPartPlan(
                    partNumber,
                    expectedBytes));
        }

        return new ArtifactUploadPlan(
            Path.GetExtension(fileName)
                .ToLowerInvariant(),
            contentType.Trim()
                .ToLowerInvariant(),
            expectedSha256.Trim()
                .ToLowerInvariant(),
            limits.PartSizeBytes,
            partCount,
            parts);
    }
    public static string CreateOpaqueStorageKey(
        Guid organizationId,
        Guid? assessmentId,
        Guid artifactId,
        Guid uploadSessionId,
        Guid objectId)
    {
        if (
            organizationId == Guid.Empty ||
            artifactId == Guid.Empty ||
            uploadSessionId == Guid.Empty ||
            objectId == Guid.Empty ||
            (
                assessmentId.HasValue &&
                assessmentId.Value == Guid.Empty
            ))
        {
            throw new ArgumentException(
                "Storage key identities must be non-empty.");
        }

        var scopeSegment =
            assessmentId.HasValue
                ? assessmentId.Value.ToString("N")
                : "library";

        return string.Join(
            "/",
            "quarantine",
            organizationId.ToString("N"),
            scopeSegment,
            artifactId.ToString("N"),
            uploadSessionId.ToString("N"),
            objectId.ToString("N"));
    }

    private static IReadOnlySet<string> Set(
        params string[] values)
    {
        return new HashSet<string>(
            values,
            StringComparer.OrdinalIgnoreCase);
    }
}

public sealed record ArtifactObjectStorageSessionRequest(
    Guid OrganizationId,
    Guid UploadSessionId,
    string StorageObjectKey,
    long ExpectedBytes,
    string ExpectedSha256,
    int PartCount);

public sealed record ArtifactObjectStorageSession(
    string ProviderSessionId);

public sealed record ArtifactObjectStoragePartRequest(
    Guid OrganizationId,
    Guid UploadSessionId,
    string ProviderSessionId,
    string StorageObjectKey,
    int PartNumber,
    long ExpectedBytes)
{
    // Providers must mint a capability with actual expiry no later than this UTC deadline.
    // Returned expiry is validated, never relabeled or clipped.
    public DateTime? MaximumExpiresAtUtc { get; init; }
}

public sealed record ArtifactObjectStoragePartDestination(
    string UploadUri,
    DateTime ExpiresAtUtc,
    IReadOnlyDictionary<string, string> RequiredHeaders);

public sealed record ArtifactObjectStorageCompletedPart(
    int PartNumber,
    long Bytes,
    string Sha256,
    string ProviderETag);

public sealed record ArtifactObjectStorageCompletionRequest(
    Guid OrganizationId,
    Guid UploadSessionId,
    string ProviderSessionId,
    string StorageObjectKey,
    IReadOnlyList<ArtifactObjectStorageCompletedPart> Parts);

public sealed record ArtifactStoredObjectInfo(
    string StorageObjectKey,
    long Bytes,
    string Sha256)
{
    public string? ObjectVersion { get; init; }
}

public sealed record ArtifactObjectStorageDownloadRequest(
    Guid OrganizationId,
    string StorageObjectKey,
    string FileName,
    string ContentType,
    long ExpectedBytes,
    string ExpectedSha256,
    TimeSpan Lifetime);

public sealed record ArtifactObjectStorageDownloadAuthorization(
    string DownloadUri,
    DateTime ExpiresAtUtc,
    IReadOnlyDictionary<string, string> RequiredHeaders);
public sealed record ArtifactObjectStorageDeleteRequest(
    Guid OrganizationId,
    string StorageObjectKey,
    long ExpectedBytes,
    string ExpectedSha256);

public sealed record ArtifactObjectStorageDeleteResult(
    string StorageObjectKey,
    bool WasDeleted);
public interface IArtifactObjectStorage
{
    // Begin must return the same session for an identical owner/upload/key/content
    // admission. Repeating Begin after Abort must never reopen that session.
    // Abort must be idempotent, including a session with no uploaded parts,
    // and atomically fence any in-flight completion from committing new bytes.
    Task<ArtifactObjectStorageSession>
        BeginAsync(
            ArtifactObjectStorageSessionRequest request,
            CancellationToken cancellationToken = default);

    Task<ArtifactObjectStoragePartDestination>
        AuthorizePartAsync(
            ArtifactObjectStoragePartRequest request,
            CancellationToken cancellationToken = default);

    /*
     * Implementations MUST make completion idempotent and
     * MUST independently verify the final object byte length
     * and SHA-256 before returning success.
     */
    Task<ArtifactStoredObjectInfo>
        CompleteAsync(
            ArtifactObjectStorageCompletionRequest request,
            CancellationToken cancellationToken = default);

    Task AbortAsync(
        Guid organizationId,
        Guid uploadSessionId,
        string providerSessionId,
        string storageObjectKey,
        CancellationToken cancellationToken = default);

    Task<ArtifactObjectStorageDownloadAuthorization>
        AuthorizeDownloadAsync(
            ArtifactObjectStorageDownloadRequest request,
            CancellationToken cancellationToken = default)
    {
        return Task.FromException<
            ArtifactObjectStorageDownloadAuthorization>(
            new NotSupportedException(
                "Artifact download authorization is not supported by this object storage provider."));
    }
    /*
     * Delete must be idempotent. An already-absent exact
     * object returns a successful result with WasDeleted=false.
     */
    Task<ArtifactObjectStorageDeleteResult>
        DeleteAsync(
            ArtifactObjectStorageDeleteRequest request,
            CancellationToken cancellationToken = default)
    {
        return Task.FromException<
            ArtifactObjectStorageDeleteResult>(
            new NotSupportedException(
                "Artifact object deletion is not supported by this object storage provider."));
    }}
