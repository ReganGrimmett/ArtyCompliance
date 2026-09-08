namespace Arty.Application.Artifacts;

public static class
    OrganizationArtifactRichTextAssetPreviewStatuses
{
    public const string Generating =
        "Generating";

    public const string Ready =
        "Ready";

    public const string Failed =
        "Failed";
}

public sealed record
    OrganizationArtifactRichTextAssetPreviewLimits(
        int MaxWidth,
        int MaxHeight,
        long MaxDecodedPixels,
        int WebpQuality,
        long MaxPreviewBytes,
        TimeSpan GenerationLease)
{
    public const int
        DefaultMaxWidth =
            1920;

    public const int
        DefaultMaxHeight =
            1440;

    public const long
        DefaultMaxDecodedPixels =
            100_000_000L;

    public const int
        DefaultWebpQuality =
            90;

    public const long
        DefaultMaxPreviewBytes =
            12L *
            1024 *
            1024;

    public static readonly TimeSpan
        DefaultGenerationLease =
            TimeSpan.FromMinutes(
                5);

    public OrganizationArtifactRichTextAssetPreviewLimits
        Validate()
    {
        if (
            MaxWidth <= 0 ||
            MaxWidth > 8192)
        {
            throw new InvalidOperationException(
                "Rich-text image preview maximum width is invalid.");
        }

        if (
            MaxHeight <= 0 ||
            MaxHeight > 8192)
        {
            throw new InvalidOperationException(
                "Rich-text image preview maximum height is invalid.");
        }

        if (
            MaxDecodedPixels <= 0 ||
            MaxDecodedPixels >
                250_000_000L)
        {
            throw new InvalidOperationException(
                "Rich-text image preview decoded-pixel limit is invalid.");
        }

        if (
            WebpQuality < 50 ||
            WebpQuality > 100)
        {
            throw new InvalidOperationException(
                "Rich-text image preview WebP quality must be from 50 through 100.");
        }

        if (
            MaxPreviewBytes <= 0 ||
            MaxPreviewBytes >
                50L *
                1024 *
                1024)
        {
            throw new InvalidOperationException(
                "Rich-text image preview maximum byte size is invalid.");
        }

        if (
            GenerationLease <
                TimeSpan.FromSeconds(
                    30) ||
            GenerationLease >
                TimeSpan.FromMinutes(
                    30))
        {
            throw new InvalidOperationException(
                "Rich-text image preview generation lease is invalid.");
        }

        return this;
    }

    public static
        OrganizationArtifactRichTextAssetPreviewLimits
        Default { get; } =
            new OrganizationArtifactRichTextAssetPreviewLimits(
                MaxWidth:
                    DefaultMaxWidth,

                MaxHeight:
                    DefaultMaxHeight,

                MaxDecodedPixels:
                    DefaultMaxDecodedPixels,

                WebpQuality:
                    DefaultWebpQuality,

                MaxPreviewBytes:
                    DefaultMaxPreviewBytes,

                GenerationLease:
                    DefaultGenerationLease)
            .Validate();
}
