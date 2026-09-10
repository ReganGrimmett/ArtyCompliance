using System.Text.Json;

namespace Arty.Application.RichText;

public sealed record GovernedRichTextValue(
    int SchemaVersion,
    string ContentJson);

public static partial class GovernedRichTextRules
{
    public const int CurrentSchemaVersion =
        1;

    public const int MaximumContentLength =
        65_536;

    public const int MaximumImageCount =
        50;

    public const int MaximumAttachmentCount =
        25;
    public const int MaximumImageCaptionLength =
        1000;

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
                    "embed",
                    "src",
                    "srcset",
                    "style"
                },
                StringComparer.OrdinalIgnoreCase);

    private static readonly
        IReadOnlySet<string>
        UrlPropertyNames =
            new HashSet<string>(
                new[]
                {
                    "href",
                    "url"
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
                    "strike",
                    "textStyle",
                    "highlight",
                    "link",
                    "code",
                    "codeBlock",
                    "governedImage",
                    "governedAttachment",
                    "artyCommentAnchor",
                    "artyReference",
                    "artyInternalLink"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        ImageAttributeNames =
            new HashSet<string>(
                new[]
                {
                    "assetId",
                    "alt",
                    "widthPct",
                    "alignment",
                    "caption"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        AttachmentAttributeNames =
            new HashSet<string>(
                new[]
                {
                    "attachmentId"
                },
                StringComparer.Ordinal);
    private static readonly
        IReadOnlySet<string>
        ImageAlignments =
            new HashSet<string>(
                new[]
                {
                    "left",
                    "center",
                    "right"
                },
                StringComparer.Ordinal);

    private const int MaximumIndentLevel =
        6;

    private static readonly
        IReadOnlySet<string>
        ApprovedFontFamilies =
            new HashSet<string>(
                new[]
                {
                    "aptos",
                    "arial",
                    "calibri",
                    "georgia",
                    "times-new-roman",
                    "verdana"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<int>
        ApprovedFontSizes =
            new HashSet<int>(
                new[]
                {
                    10,
                    11,
                    12,
                    14,
                    16,
                    18,
                    20,
                    24,
                    28,
                    32
                });

    private static readonly
        IReadOnlySet<string>
        ApprovedTextColors =
            new HashSet<string>(
                new[]
                {
                    "black",
                    "dark-gray",
                    "gray",
                    "red",
                    "orange",
                    "yellow",
                    "green",
                    "blue",
                    "purple"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        ApprovedHighlightColors =
            new HashSet<string>(
                new[]
                {
                    "yellow",
                    "green",
                    "blue",
                    "pink",
                    "orange",
                    "gray"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        ApprovedTextAlignments =
            new HashSet<string>(
                new[]
                {
                    "left",
                    "center",
                    "right",
                    "justify"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        ApprovedListStyles =
            new HashSet<string>(
                new[]
                {
                    "disc",
                    "circle",
                    "square",
                    "decimal",
                    "lower-alpha",
                    "upper-alpha",
                    "lower-roman",
                    "upper-roman"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        ApprovedParagraphStyles =
            new HashSet<string>(
                new[]
                {
                    "normal",
                    "emphasis"
                },
                StringComparer.Ordinal);
    public static GovernedRichTextValue?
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
            schemaVersion !=
                CurrentSchemaVersion)
        {
            throw new ArgumentOutOfRangeException(
                nameof(schemaVersion),
                schemaVersion,
                "Unsupported governed rich-text schema version.");
        }

        if (
            contentJson.Length >
                MaximumContentLength)
        {
            throw new ArgumentException(
                $"Governed rich-text content cannot exceed {MaximumContentLength} characters.",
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
                            JsonCommentHandling.Disallow,

                        MaxDepth =
                            MaximumDepth
                    });
        }
        catch (JsonException exception)
        {
            throw new ArgumentException(
                "Governed rich-text content is not valid JSON.",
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
                    "Governed rich-text root must be an object.",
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
                    "Governed rich-text root must use type 'doc'.",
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
                    "Governed rich-text root must contain a content array.",
                    nameof(contentJson));
            }

            var imageCount =
                0;

            ValidateElement(
                root,
                depth:
                    0,
                ref imageCount);

            if (
                imageCount >
                    MaximumImageCount)
            {
                throw new ArgumentException(
                    $"Governed rich-text content cannot contain more than {MaximumImageCount} images.",
                    nameof(contentJson));
            }

            var attachmentCount =
                CountNodesByType(
                    root,
                    "governedAttachment");

            if (
                attachmentCount >
                    MaximumAttachmentCount)
            {
                throw new ArgumentException(
                    $"Governed rich-text content cannot contain more than {MaximumAttachmentCount} attachments.",
                    nameof(contentJson));
            }
            ValidateCommentAnchors(root);

            return new GovernedRichTextValue(
                schemaVersion,
                JsonSerializer.Serialize(
                    root));
        }
    }

    public static GovernedRichTextValue?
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

    public static IReadOnlySet<Guid>
        ExtractImageAssetIds(
            int schemaVersion,
            string? contentJson)
    {
        var normalized =
            Normalize(
                schemaVersion,
                contentJson);

        if (normalized is null)
        {
            return new HashSet<Guid>();
        }

        using var document =
            JsonDocument.Parse(
                normalized.ContentJson);

        var result =
            new HashSet<Guid>();

        CollectImageAssetIds(
            document.RootElement,
            result);

        return result;
    }

    public static IReadOnlyList<
        GovernedRichTextReferenceIdentity>
        ExtractReferences(
            int schemaVersion,
            string? contentJson)
    {
        var normalized =
            Normalize(
                schemaVersion,
                contentJson);

        return normalized is null
            ? Array.Empty<
                GovernedRichTextReferenceIdentity>()
            : GovernedRichTextReferenceRules
                .ExtractFromNormalizedJson(
                    normalized.ContentJson);
    }

    public static bool ContainsReferences(
        int schemaVersion,
        string? contentJson)
    {
        return ExtractReferences(
                schemaVersion,
                contentJson)
            .Count >
            0;
    }
    public static bool ContainsImageNodes(
        int schemaVersion,
        string? contentJson)
    {
        return ExtractImageAssetIds(
                schemaVersion,
                contentJson)
            .Count >
            0;
    }

    public static IReadOnlySet<Guid>
        ExtractAttachmentIds(
            int schemaVersion,
            string? contentJson)
    {
        var normalized =
            Normalize(
                schemaVersion,
                contentJson);

        if (normalized is null)
        {
            return new HashSet<Guid>();
        }

        using var document =
            JsonDocument.Parse(
                normalized.ContentJson);

        var result =
            new HashSet<Guid>();

        CollectAttachmentIds(
            document.RootElement,
            result);

        return result;
    }

    public static bool ContainsAttachmentNodes(
        int schemaVersion,
        string? contentJson)
    {
        return ExtractAttachmentIds(
                schemaVersion,
                contentJson)
            .Count >
            0;
    }
    private static void ValidateElement(
        JsonElement element,
        int depth,
        ref int imageCount)
    {
        if (
            depth >
                MaximumDepth)
        {
            throw new ArgumentException(
                "Governed rich-text content exceeds the maximum nesting depth.");
        }

        if (
            element.ValueKind ==
                JsonValueKind.Object)
        {
            ValidateObject(
                element,
                depth,
                ref imageCount);

            return;
        }

        if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var child
                in element.EnumerateArray())
            {
                ValidateElement(
                    child,
                    depth + 1,
                    ref imageCount);
            }

            return;
        }

        if (
            element.ValueKind ==
                JsonValueKind.String ||
            element.ValueKind ==
                JsonValueKind.Number ||
            element.ValueKind ==
                JsonValueKind.True ||
            element.ValueKind ==
                JsonValueKind.False ||
            element.ValueKind ==
                JsonValueKind.Null)
        {
            return;
        }

        throw new ArgumentException(
            "Governed rich-text content contains an unsupported JSON value.");
    }

    private static void ValidateObject(
        JsonElement element,
        int depth,
        ref int imageCount)
    {
        string? nodeType =
            null;

        if (
            element.TryGetProperty(
                "type",
                out var typeProperty))
        {
            if (
                typeProperty.ValueKind !=
                    JsonValueKind.String)
            {
                throw new ArgumentException(
                    "Governed rich-text type values must be strings.");
            }

            nodeType =
                typeProperty.GetString();

            if (
                string.IsNullOrWhiteSpace(
                    nodeType) ||
                !AllowedTypeValues.Contains(
                    nodeType))
            {
                throw new ArgumentException(
                    $"Governed rich-text type '{nodeType}' is not allowed.");
            }
        }

        if (
            string.Equals(
                nodeType,
                "governedImage",
                StringComparison.Ordinal))
        {
            imageCount++;

            ValidateImageNode(
                element);
        }

        if (
            string.Equals(
                nodeType,
                "governedAttachment",
                StringComparison.Ordinal))
        {
            ValidateAttachmentNode(
                element);
        }
        if (
            nodeType is
                "artyReference" or
                "artyInternalLink")
        {
            GovernedRichTextReferenceRules
                .ValidateReferenceObject(
                    element,
                    nodeType);
        }

        foreach (
            var property
            in element.EnumerateObject())
        {
            ValidateProperty(
                property,
                depth,
                ref imageCount);
        }
    }

    private static void ValidateProperty(
        JsonProperty property,
        int depth,
        ref int imageCount)
    {
        var name =
            property.Name.Trim();

        if (
            ForbiddenPropertyNames.Contains(
                name))
        {
            throw new ArgumentException(
                $"Governed rich-text property '{property.Name}' is not allowed.");
        }

        if (
            name.Length > 2 &&
            name.StartsWith(
                "on",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                $"Governed rich-text event property '{property.Name}' is not allowed.");
        }

        if (
            UrlPropertyNames.Contains(
                name) &&
            property.Value.ValueKind ==
                JsonValueKind.String)
        {
            ValidateUrl(
                property.Value.GetString());
        }

        ValidateGovernedPresentationProperty(
            name,
            property.Value);

        ValidateElement(
            property.Value,
            depth + 1,
            ref imageCount);
    }

    private static void
        ValidateGovernedPresentationProperty(
            string name,
            JsonElement value)
    {
        if (
            string.Equals(
                name,
                "fontFamily",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.Null &&
                (
                    value.ValueKind !=
                        JsonValueKind.String ||
                    !ApprovedFontFamilies.Contains(
                        value.GetString() ??
                        string.Empty)
                ))
            {
                throw new ArgumentException(
                    "Governed rich-text fontFamily is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "fontSize",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.Null &&
                (
                    value.ValueKind !=
                        JsonValueKind.Number ||
                    !value.TryGetInt32(
                        out var fontSize) ||
                    !ApprovedFontSizes.Contains(
                        fontSize)
                ))
            {
                throw new ArgumentException(
                    "Governed rich-text fontSize is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "textColor",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.Null &&
                (
                    value.ValueKind !=
                        JsonValueKind.String ||
                    !ApprovedTextColors.Contains(
                        value.GetString() ??
                        string.Empty)
                ))
            {
                throw new ArgumentException(
                    "Governed rich-text textColor is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "highlightColor",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.Null &&
                (
                    value.ValueKind !=
                        JsonValueKind.String ||
                    !ApprovedHighlightColors.Contains(
                        value.GetString() ??
                        string.Empty)
                ))
            {
                throw new ArgumentException(
                    "Governed rich-text highlightColor is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "textAlign",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.String ||
                !ApprovedTextAlignments.Contains(
                    value.GetString() ??
                    string.Empty))
            {
                throw new ArgumentException(
                    "Governed rich-text textAlign is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "indentLevel",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.Number ||
                !value.TryGetInt32(
                    out var indentLevel) ||
                indentLevel <
                    0 ||
                indentLevel >
                    MaximumIndentLevel)
            {
                throw new ArgumentException(
                    $"Governed rich-text indentLevel must be from 0 through {MaximumIndentLevel}.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "listStyleType",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.String ||
                !ApprovedListStyles.Contains(
                    value.GetString() ??
                    string.Empty))
            {
                throw new ArgumentException(
                    "Governed rich-text listStyleType is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "paragraphStyle",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.String ||
                !ApprovedParagraphStyles.Contains(
                    value.GetString() ??
                    string.Empty))
            {
                throw new ArgumentException(
                    "Governed rich-text paragraphStyle is not approved.");
            }

            return;
        }

        if (
            string.Equals(
                name,
                "level",
                StringComparison.Ordinal))
        {
            if (
                value.ValueKind !=
                    JsonValueKind.Number ||
                !value.TryGetInt32(
                    out var headingLevel) ||
                headingLevel <
                    1 ||
                headingLevel >
                    3)
            {
                throw new ArgumentException(
                    "Governed rich-text heading level must be from 1 through 3.");
            }
        }
    }
    private static void ValidateAttachmentNode(
        JsonElement element)
    {
        if (
            element.TryGetProperty(
                "content",
                out var content) &&
            (
                content.ValueKind !=
                    JsonValueKind.Array ||
                content.GetArrayLength() !=
                    0
            ))
        {
            throw new ArgumentException(
                "Governed attachment nodes cannot contain child content.");
        }

        if (
            !element.TryGetProperty(
                "attrs",
                out var attrs) ||
            attrs.ValueKind !=
                JsonValueKind.Object)
        {
            throw new ArgumentException(
                "Governed attachment nodes require an attrs object.");
        }

        foreach (
            var property
            in attrs.EnumerateObject())
        {
            if (
                !AttachmentAttributeNames.Contains(
                    property.Name))
            {
                throw new ArgumentException(
                    $"Governed attachment attribute '{property.Name}' is not allowed.");
            }
        }

        if (
            !attrs.TryGetProperty(
                "attachmentId",
                out var attachmentId) ||
            attachmentId.ValueKind !=
                JsonValueKind.String ||
            !Guid.TryParse(
                attachmentId.GetString(),
                out var parsedAttachmentId) ||
            parsedAttachmentId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Governed attachment attachmentId must be a non-empty GUID.");
        }
    }
    private static void ValidateImageNode(
        JsonElement element)
    {
        if (
            element.TryGetProperty(
                "content",
                out var content) &&
            (
                content.ValueKind !=
                    JsonValueKind.Array ||
                content.GetArrayLength() != 0
            ))
        {
            throw new ArgumentException(
                "Governed image nodes cannot contain child content.");
        }

        if (
            !element.TryGetProperty(
                "attrs",
                out var attrs) ||
            attrs.ValueKind !=
                JsonValueKind.Object)
        {
            throw new ArgumentException(
                "Governed image nodes require an attrs object.");
        }

        foreach (
            var property
            in attrs.EnumerateObject())
        {
            if (
                !ImageAttributeNames.Contains(
                    property.Name))
            {
                throw new ArgumentException(
                    $"Governed image attribute '{property.Name}' is not allowed.");
            }
        }

        if (
            !attrs.TryGetProperty(
                "assetId",
                out var assetId) ||
            assetId.ValueKind !=
                JsonValueKind.String ||
            !Guid.TryParse(
                assetId.GetString(),
                out var parsedAssetId) ||
            parsedAssetId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Governed image assetId must be a non-empty GUID.");
        }

        if (
            attrs.TryGetProperty(
                "alt",
                out var alt) &&
            alt.ValueKind !=
                JsonValueKind.Null)
        {
            if (
                alt.ValueKind !=
                    JsonValueKind.String)
            {
                throw new ArgumentException(
                    "Governed image alt text must be a string.");
            }

            var value =
                alt.GetString() ??
                string.Empty;

            if (
                value.Length >
                    500 ||
                value.Any(
                    char.IsControl))
            {
                throw new ArgumentException(
                    "Governed image alt text is invalid.");
            }
        }

        if (
            attrs.TryGetProperty(
                "caption",
                out var caption) &&
            caption.ValueKind !=
                JsonValueKind.Null)
        {
            if (
                caption.ValueKind !=
                    JsonValueKind.String)
            {
                throw new ArgumentException(
                    "Governed image caption must be a string.");
            }

            var value =
                caption.GetString() ??
                string.Empty;

            if (
                value.Length >
                    MaximumImageCaptionLength ||
                value.Any(
                    char.IsControl))
            {
                throw new ArgumentException(
                    "Governed image caption is invalid.");
            }
        }
        if (
            !attrs.TryGetProperty(
                "widthPct",
                out var width) ||
            width.ValueKind !=
                JsonValueKind.Number ||
            !width.TryGetInt32(
                out var widthPct) ||
            widthPct < 20 ||
            widthPct > 100)
        {
            throw new ArgumentException(
                "Governed image widthPct must be an integer from 20 through 100.");
        }

        if (
            !attrs.TryGetProperty(
                "alignment",
                out var alignment) ||
            alignment.ValueKind !=
                JsonValueKind.String ||
            !ImageAlignments.Contains(
                alignment.GetString() ??
                string.Empty))
        {
            throw new ArgumentException(
                "Governed image alignment must be left, center, or right.");
        }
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
                "Protocol-relative URLs are not allowed in governed rich-text content.");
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
                    $"URL scheme '{absolute.Scheme}' is not allowed in governed rich-text content.");
            }

            return;
        }

        if (
            normalized.Contains(
                ':',
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Governed rich-text content contains an unsafe URL.");
        }
    }

    private static int CountNodesByType(
        JsonElement element,
        string nodeType)
    {
        var count =
            0;

        if (
            element.ValueKind ==
                JsonValueKind.Object)
        {
            if (
                element.TryGetProperty(
                    "type",
                    out var type) &&
                type.ValueKind ==
                    JsonValueKind.String &&
                string.Equals(
                    type.GetString(),
                    nodeType,
                    StringComparison.Ordinal))
            {
                count++;
            }

            foreach (
                var property
                in element.EnumerateObject())
            {
                count +=
                    CountNodesByType(
                        property.Value,
                        nodeType);
            }

            return count;
        }

        if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var child
                in element.EnumerateArray())
            {
                count +=
                    CountNodesByType(
                        child,
                        nodeType);
            }
        }

        return count;
    }

    private static void CollectAttachmentIds(
        JsonElement element,
        ISet<Guid> result)
    {
        if (
            element.ValueKind ==
                JsonValueKind.Object)
        {
            if (
                element.TryGetProperty(
                    "type",
                    out var type) &&
                type.ValueKind ==
                    JsonValueKind.String &&
                string.Equals(
                    type.GetString(),
                    "governedAttachment",
                    StringComparison.Ordinal) &&
                element.TryGetProperty(
                    "attrs",
                    out var attrs) &&
                attrs.ValueKind ==
                    JsonValueKind.Object &&
                attrs.TryGetProperty(
                    "attachmentId",
                    out var attachmentId) &&
                attachmentId.ValueKind ==
                    JsonValueKind.String &&
                Guid.TryParse(
                    attachmentId.GetString(),
                    out var parsed) &&
                parsed !=
                    Guid.Empty)
            {
                result.Add(
                    parsed);
            }

            foreach (
                var property
                in element.EnumerateObject())
            {
                CollectAttachmentIds(
                    property.Value,
                    result);
            }

            return;
        }

        if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var child
                in element.EnumerateArray())
            {
                CollectAttachmentIds(
                    child,
                    result);
            }
        }
    }
    private static void CollectImageAssetIds(
        JsonElement element,
        ISet<Guid> result)
    {
        if (
            element.ValueKind ==
                JsonValueKind.Object)
        {
            if (
                element.TryGetProperty(
                    "type",
                    out var type) &&
                type.ValueKind ==
                    JsonValueKind.String &&
                string.Equals(
                    type.GetString(),
                    "governedImage",
                    StringComparison.Ordinal) &&
                element.TryGetProperty(
                    "attrs",
                    out var attrs) &&
                attrs.ValueKind ==
                    JsonValueKind.Object &&
                attrs.TryGetProperty(
                    "assetId",
                    out var assetId) &&
                assetId.ValueKind ==
                    JsonValueKind.String &&
                Guid.TryParse(
                    assetId.GetString(),
                    out var parsed) &&
                parsed !=
                    Guid.Empty)
            {
                result.Add(
                    parsed);
            }

            foreach (
                var property
                in element.EnumerateObject())
            {
                CollectImageAssetIds(
                    property.Value,
                    result);
            }

            return;
        }

        if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var child
                in element.EnumerateArray())
            {
                CollectImageAssetIds(
                    child,
                    result);
            }
        }
    }
}
