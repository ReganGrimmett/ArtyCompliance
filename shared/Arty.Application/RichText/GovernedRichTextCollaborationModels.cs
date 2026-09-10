namespace Arty.Application.RichText;

public static class
    GovernedRichTextCommentThreadStatuses
{
    public const string Open =
        "Open";

    public const string Resolved =
        "Resolved";
}

public static class
    GovernedRichTextCollaborationLimits
{
    public const int MaximumResourceTypeLength =
        80;

    public const int MaximumFieldKeyLength =
        100;

    public const int MaximumAnchorTextSnapshotLength =
        2000;

    public const int MaximumCommentBodyLength =
        12000;

    public const int MaximumAuditMetadataLength =
        16000;
}
