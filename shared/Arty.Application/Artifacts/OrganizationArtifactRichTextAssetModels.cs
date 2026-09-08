namespace Arty.Application.Artifacts;

public static class
    OrganizationArtifactRichTextAssetStatuses
{
    public const string Created =
        "Created";

    public const string Uploading =
        "Uploading";

    public const string Quarantined =
        "Quarantined";

    public const string Released =
        "Released";

    public const string Rejected =
        "Rejected";

    public const string Failed =
        "Failed";

    public const string Aborted =
        "Aborted";
}

public static class
    OrganizationArtifactRichTextAssetSecurityStates
{
    public const string Quarantined =
        "Quarantined";

    public const string Released =
        "Released";

    public const string Rejected =
        "Rejected";
}

public sealed record
    OrganizationArtifactRichTextAssetLimits(
        long MaxFileBytes,
        int PartSizeBytes,
        int MaximumPartCount,
        TimeSpan SessionLifetime)
{
    public const long
        DefaultMaxFileBytes =
            50L *
            1024 *
            1024;

    public const int
        DefaultPartSizeBytes =
            8 *
            1024 *
            1024;

    public const int
        DefaultMaximumPartCount =
            8;

    public static readonly TimeSpan
        DefaultSessionLifetime =
            TimeSpan.FromHours(
                2);

    public long MultipartCapacityBytes =>
        checked(
            (long)PartSizeBytes *
            MaximumPartCount);

    public OrganizationArtifactRichTextAssetLimits
        Validate()
    {
        if (MaxFileBytes <= 0)
        {
            throw new InvalidOperationException(
                "Rich-text image maximum file size must be greater than zero.");
        }

        if (PartSizeBytes <= 0)
        {
            throw new InvalidOperationException(
                "Rich-text image multipart part size must be greater than zero.");
        }

        if (MaximumPartCount <= 0)
        {
            throw new InvalidOperationException(
                "Rich-text image maximum multipart part count must be greater than zero.");
        }

        if (SessionLifetime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                "Rich-text image upload session lifetime must be greater than zero.");
        }

        if (
            MultipartCapacityBytes <
                MaxFileBytes)
        {
            throw new InvalidOperationException(
                "Rich-text image multipart capacity must be greater than or equal to the maximum file size.");
        }

        return this;
    }

    public static
        OrganizationArtifactRichTextAssetLimits
        Default { get; } =
            new OrganizationArtifactRichTextAssetLimits(
                MaxFileBytes:
                    DefaultMaxFileBytes,

                PartSizeBytes:
                    DefaultPartSizeBytes,

                MaximumPartCount:
                    DefaultMaximumPartCount,

                SessionLifetime:
                    DefaultSessionLifetime)
            .Validate();
}
