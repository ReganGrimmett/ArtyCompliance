namespace Arty.Application.Artifacts;

public static class
    OrganizationArtifactRichTextAttachmentStatuses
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
    OrganizationArtifactRichTextAttachmentSecurityStates
{
    public const string Quarantined =
        "Quarantined";

    public const string Released =
        "Released";

    public const string Rejected =
        "Rejected";
}

public sealed record
    OrganizationArtifactRichTextAttachmentLimits(
        long MaxFileBytes,
        int PartSizeBytes,
        int MaximumPartCount,
        TimeSpan SessionLifetime)
{
    public const long
        DefaultMaxFileBytes =
            100L *
            1024 *
            1024;

    public const int
        DefaultPartSizeBytes =
            8 *
            1024 *
            1024;

    public const int
        DefaultMaximumPartCount =
            16;

    public static readonly TimeSpan
        DefaultSessionLifetime =
            TimeSpan.FromHours(
                2);

    public long MultipartCapacityBytes =>
        checked(
            (long)PartSizeBytes *
            MaximumPartCount);

    public OrganizationArtifactRichTextAttachmentLimits
        Validate()
    {
        if (
            MaxFileBytes <=
                0 ||
            MaxFileBytes >
                1024L *
                1024 *
                1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaxFileBytes),
                MaxFileBytes,
                "Rich-text attachment maximum file size must be between 1 byte and 1 GB.");
        }

        if (
            PartSizeBytes <=
                0 ||
            PartSizeBytes >
                64 *
                1024 *
                1024)
        {
            throw new ArgumentOutOfRangeException(
                nameof(PartSizeBytes),
                PartSizeBytes,
                "Rich-text attachment multipart part size must be between 1 byte and 64 MB.");
        }

        if (
            MaximumPartCount <=
                0 ||
            MaximumPartCount >
                1000)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumPartCount),
                MaximumPartCount,
                "Rich-text attachment maximum part count must be between 1 and 1000.");
        }

        if (
            MultipartCapacityBytes <
                MaxFileBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumPartCount),
                MaximumPartCount,
                "Rich-text attachment multipart capacity must cover the configured maximum file size.");
        }

        if (
            SessionLifetime <
                TimeSpan.FromMinutes(
                    5) ||
            SessionLifetime >
                TimeSpan.FromHours(
                    24))
        {
            throw new ArgumentOutOfRangeException(
                nameof(SessionLifetime),
                SessionLifetime,
                "Rich-text attachment upload session lifetime must be from 5 minutes through 24 hours.");
        }

        return this;
    }

    public static
        OrganizationArtifactRichTextAttachmentLimits
        Default { get; } =
            new
                OrganizationArtifactRichTextAttachmentLimits(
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
