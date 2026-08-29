using System.Text.Json;

namespace Arty.Application.AssessmentExecution;

public sealed record
    AssessmentObjectiveRichTextValue(
        int SchemaVersion,
        string ContentJson);

public static class
    AssessmentObjectiveRichTextRules
{
    public const int CurrentSchemaVersion =
        1;

    public const int MaximumContentLength =
        65_536;

    private const int MaximumDepth =
        32;

    private static readonly
        IReadOnlySet<string>
        ForbiddenPropertyNames =
            new HashSet<string>(
                new[]
                {
                    "html",
                    "rawhtml",
                    "innerhtml",
                    "outerhtml",
                    "srcdoc",
                    "script",
                    "iframe",
                    "object",
                    "embed"
                },
                StringComparer.OrdinalIgnoreCase);

    private static readonly
        IReadOnlySet<string>
        UrlPropertyNames =
            new HashSet<string>(
                new[]
                {
                    "href",
                    "url",
                    "src"
                },
                StringComparer.OrdinalIgnoreCase);

    private static readonly
        IReadOnlySet<string>
        AllowedTypeValues =
            new HashSet<string>(
                new[]
                {
                    "doc",
                    "paragraph",
                    "text",
                    "heading",
                    "blockquote",
                    "bulletList",
                    "orderedList",
                    "listItem",
                    "hardBreak",
                    "horizontalRule",
                    "table",
                    "tableRow",
                    "tableHeader",
                    "tableCell",
                    "bold",
                    "strong",
                    "italic",
                    "em",
                    "underline",
                    "link",
                    "code",
                    "codeBlock",
                    "mention",
                    "reference"
                },
                StringComparer.Ordinal);
    public static
        AssessmentObjectiveRichTextValue?
        Normalize(
            int schemaVersion,
            string? contentJson)
    {
        if (
            string.IsNullOrWhiteSpace(
                contentJson))
        {
            return null;
        }

        if (
            schemaVersion <= 0 ||
            schemaVersion > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(schemaVersion),
                schemaVersion,
                "Unsupported Objective rich-text schema version.");
        }

        if (
            contentJson.Length >
                MaximumContentLength)
        {
            throw new ArgumentException(
                $"Objective rich-text content cannot exceed {MaximumContentLength} characters.",
                nameof(contentJson));
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    contentJson,
                    new JsonDocumentOptions
                    {
                        AllowTrailingCommas =
                            false,

                        CommentHandling =
                            JsonCommentHandling
                                .Disallow,

                        MaxDepth =
                            MaximumDepth
                    });
        }
        catch (
            JsonException exception)
        {
            throw new ArgumentException(
                "Objective rich-text content is not valid JSON.",
                nameof(contentJson),
                exception);
        }

        using (document)
        {
            var root =
                document.RootElement;

            if (
                root.ValueKind !=
                    JsonValueKind.Object)
            {
                throw new ArgumentException(
                    "Objective rich-text root must be an object.",
                    nameof(contentJson));
            }

            if (
                !root.TryGetProperty(
                    "type",
                    out var type) ||
                type.ValueKind !=
                    JsonValueKind.String ||
                !string.Equals(
                    type.GetString(),
                    "doc",
                    StringComparison.Ordinal))
            {
                throw new ArgumentException(
                    "Objective rich-text root must use type 'doc'.",
                    nameof(contentJson));
            }

            if (
                !root.TryGetProperty(
                    "content",
                    out var content) ||
                content.ValueKind !=
                    JsonValueKind.Array)
            {
                throw new ArgumentException(
                    "Objective rich-text root must contain a content array.",
                    nameof(contentJson));
            }

            ValidateElement(
                root,
                depth: 0);

            var canonical =
                JsonSerializer.Serialize(
                    root);

            return new(
                schemaVersion,
                canonical);
        }
    }

    public static
        AssessmentObjectiveRichTextValue?
        FromPlainText(
            string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return null;
        }

        var json =
            JsonSerializer.Serialize(
                new
                {
                    type =
                        "doc",

                    content =
                        new object[]
                        {
                            new
                            {
                                type =
                                    "paragraph",

                                content =
                                    new object[]
                                    {
                                        new
                                        {
                                            type =
                                                "text",

                                            text =
                                                value
                                        }
                                    }
                            }
                        }
                });

        return Normalize(
            CurrentSchemaVersion,
            json);
    }

    private static void ValidateElement(
        JsonElement element,
        int depth)
    {
        if (depth > MaximumDepth)
        {
            throw new ArgumentException(
                "Objective rich-text content exceeds the maximum nesting depth.");
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (
                    var property
                    in element.EnumerateObject())
                {
                    ValidateProperty(
                        property,
                        depth);
                }

                break;

            case JsonValueKind.Array:
                foreach (
                    var child
                    in element.EnumerateArray())
                {
                    ValidateElement(
                        child,
                        depth + 1);
                }

                break;

            case JsonValueKind.String:
            case JsonValueKind.Number:
            case JsonValueKind.True:
            case JsonValueKind.False:
            case JsonValueKind.Null:
                break;

            default:
                throw new ArgumentException(
                    "Objective rich-text content contains an unsupported JSON value.");
        }
    }

    private static void ValidateProperty(
        JsonProperty property,
        int depth)
    {
        var name =
            property.Name.Trim();

        if (
            string.Equals(
                name,
                "type",
                StringComparison.OrdinalIgnoreCase))
        {
            if (
                property.Value.ValueKind !=
                    JsonValueKind.String)
            {
                throw new ArgumentException(
                    "Objective rich-text type values must be strings.");
            }

            var type =
                property.Value
                    .GetString();

            if (
                string.IsNullOrWhiteSpace(
                    type) ||
                !AllowedTypeValues.Contains(
                    type))
            {
                throw new ArgumentException(
                    $"Objective rich-text type '{type}' is not allowed.");
            }
        }

        if (
            ForbiddenPropertyNames.Contains(
                name))
        {
            throw new ArgumentException(
                $"Objective rich-text property '{property.Name}' is not allowed.");
        }

        if (
            name.Length > 2 &&
            name.StartsWith(
                "on",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Objective rich-text event property '{property.Name}' is not allowed.");
        }

        if (
            UrlPropertyNames.Contains(
                name) &&
            property.Value.ValueKind ==
                JsonValueKind.String)
        {
            ValidateUrl(
                property.Value
                    .GetString());
        }

        ValidateElement(
            property.Value,
            depth + 1);
    }

    private static void ValidateUrl(
        string? value)
    {
        if (
            string.IsNullOrWhiteSpace(
                value))
        {
            return;
        }

        var normalized =
            value.Trim();

        if (
            normalized.StartsWith(
                "//",
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Protocol-relative URLs are not allowed in Objective rich-text content.");
        }

        if (
            normalized.StartsWith(
                "#",
                StringComparison.Ordinal) ||
            normalized.StartsWith(
                "/",
                StringComparison.Ordinal) ||
            normalized.StartsWith(
                "./",
                StringComparison.Ordinal) ||
            normalized.StartsWith(
                "../",
                StringComparison.Ordinal))
        {
            return;
        }

        if (
            Uri.TryCreate(
                normalized,
                UriKind.Absolute,
                out var absolute))
        {
            if (
                !string.Equals(
                    absolute.Scheme,
                    Uri.UriSchemeHttp,
                    StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(
                    absolute.Scheme,
                    Uri.UriSchemeHttps,
                    StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(
                    absolute.Scheme,
                    Uri.UriSchemeMailto,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    $"URL scheme '{absolute.Scheme}' is not allowed in Objective rich-text content.");
            }

            return;
        }

        if (
            normalized.Contains(
                ':',
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Objective rich-text content contains an unsafe URL.");
        }
    }
}