using Arty.Application.RichText;

namespace Arty.Application.AssessmentExecution;

public sealed record
    AssessmentObjectiveRichTextValue(
        int SchemaVersion,
        string ContentJson);

public static class
    AssessmentObjectiveRichTextRules
{
    public const int CurrentSchemaVersion =
        GovernedRichTextRules
            .CurrentSchemaVersion;

    public const int MaximumContentLength =
        GovernedRichTextRules
            .MaximumContentLength;

    public static
        AssessmentObjectiveRichTextValue?
        Normalize(
            int schemaVersion,
            string? contentJson)
    {
        var normalized =
            GovernedRichTextRules
                .Normalize(
                    schemaVersion,
                    contentJson);

        if (normalized is null)
        {
            return null;
        }

        /*
         * Objective rich-text has no governed media asset
         * ownership model yet. Reject image references here
         * rather than permitting unresolvable asset IDs.
         */
        if (
            GovernedRichTextRules
                .ContainsImageNodes(
                    normalized.SchemaVersion,
                    normalized.ContentJson))
        {
            throw new ArgumentException(
                "Objective rich-text does not support governed image assets.");
        }

        /*
         * Objective narratives do not yet own governed attachment
         * sidecars. Reject attachment identities rather than
         * accepting references that cannot be reauthorized.
         */
        if (
            GovernedRichTextRules
                .ContainsAttachmentNodes(
                    normalized.SchemaVersion,
                    normalized.ContentJson))
        {
            throw new ArgumentException(
                "Objective rich-text does not support governed attachments.");
        }
        return new
            AssessmentObjectiveRichTextValue(
                normalized.SchemaVersion,
                normalized.ContentJson);
    }

    public static
        AssessmentObjectiveRichTextValue?
        FromPlainText(
            string? value)
    {
        var normalized =
            GovernedRichTextRules
                .FromPlainText(
                    value);

        return normalized is null
            ? null
            : new
                AssessmentObjectiveRichTextValue(
                    normalized.SchemaVersion,
                    normalized.ContentJson);
    }
}
