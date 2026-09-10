using System.Text.Json;

namespace Arty.Application.RichText;

public static partial class GovernedRichTextRules
{
    public const int MaximumCommentThreadReferences =
        500;

    private const string CommentAnchorType =
        "artyCommentAnchor";

    private static void ValidateCommentAnchors(
        JsonElement root)
    {
        var threadIds =
            new HashSet<Guid>();

        ValidateCommentAnchorElement(
            root,
            parentPropertyName:
                null,
            threadIds);

        if (
            threadIds.Count >
                MaximumCommentThreadReferences
        )
        {
            throw new ArgumentException(
                $"Governed rich-text content cannot reference more than {MaximumCommentThreadReferences} comment threads.");
        }
    }

    private static void ValidateCommentAnchorElement(
        JsonElement element,
        string? parentPropertyName,
        ISet<Guid> threadIds)
    {
        if (
            element.ValueKind ==
                JsonValueKind.Array
        )
        {
            foreach (
                var child
                in element.EnumerateArray()
            )
            {
                ValidateCommentAnchorElement(
                    child,
                    parentPropertyName,
                    threadIds);
            }

            return;
        }

        if (
            element.ValueKind !=
                JsonValueKind.Object
        )
        {
            return;
        }

        string? type =
            null;

        foreach (
            var property
            in element.EnumerateObject()
        )
        {
            if (
                string.Equals(
                    property.Name,
                    "type",
                    StringComparison.Ordinal) &&
                property.Value.ValueKind ==
                    JsonValueKind.String
            )
            {
                type =
                    property.Value
                        .GetString();
            }
        }

        if (
            string.Equals(
                type,
                CommentAnchorType,
                StringComparison.Ordinal)
        )
        {
            ValidateCommentAnchorMark(
                element,
                parentPropertyName,
                threadIds);
        }

        foreach (
            var property
            in element.EnumerateObject()
        )
        {
            ValidateCommentAnchorElement(
                property.Value,
                property.Name,
                threadIds);
        }
    }

    private static void ValidateCommentAnchorMark(
        JsonElement element,
        string? parentPropertyName,
        ISet<Guid> threadIds)
    {
        if (
            !string.Equals(
                parentPropertyName,
                "marks",
                StringComparison.Ordinal)
        )
        {
            throw new ArgumentException(
                "artyCommentAnchor is a governed rich-text mark and cannot be used as a document node.");
        }

        var propertyNames =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (
            var property
            in element.EnumerateObject()
        )
        {
            if (
                !propertyNames.Add(
                    property.Name)
            )
            {
                throw new ArgumentException(
                    $"artyCommentAnchor contains duplicate property '{property.Name}'.");
            }

            if (
                !string.Equals(
                    property.Name,
                    "type",
                    StringComparison.Ordinal) &&
                !string.Equals(
                    property.Name,
                    "attrs",
                    StringComparison.Ordinal)
            )
            {
                throw new ArgumentException(
                    $"artyCommentAnchor property '{property.Name}' is not allowed.");
            }
        }

        if (
            propertyNames.Count !=
                2 ||
            !propertyNames.Contains(
                "type") ||
            !propertyNames.Contains(
                "attrs")
        )
        {
            throw new ArgumentException(
                "artyCommentAnchor must contain exactly type and attrs.");
        }

        if (
            !element.TryGetProperty(
                "attrs",
                out var attrs) ||
            attrs.ValueKind !=
                JsonValueKind.Object
        )
        {
            throw new ArgumentException(
                "artyCommentAnchor must contain an attrs object.");
        }

        var attributeNames =
            new HashSet<string>(
                StringComparer.Ordinal);

        string? threadIdText =
            null;

        foreach (
            var attribute
            in attrs.EnumerateObject()
        )
        {
            if (
                !attributeNames.Add(
                    attribute.Name)
            )
            {
                throw new ArgumentException(
                    $"artyCommentAnchor contains duplicate attribute '{attribute.Name}'.");
            }

            if (
                !string.Equals(
                    attribute.Name,
                    "threadId",
                    StringComparison.Ordinal)
            )
            {
                throw new ArgumentException(
                    $"artyCommentAnchor attribute '{attribute.Name}' is not allowed.");
            }

            if (
                attribute.Value.ValueKind !=
                    JsonValueKind.String
            )
            {
                throw new ArgumentException(
                    "artyCommentAnchor threadId must be a string.");
            }

            threadIdText =
                attribute.Value
                    .GetString();
        }

        if (
            attributeNames.Count !=
                1 ||
            !attributeNames.Contains(
                "threadId") ||
            string.IsNullOrWhiteSpace(
                threadIdText) ||
            !Guid.TryParseExact(
                threadIdText,
                "D",
                out var threadId) ||
            threadId ==
                Guid.Empty
        )
        {
            throw new ArgumentException(
                "artyCommentAnchor must contain one non-empty D-format threadId.");
        }

        threadIds.Add(
            threadId);
    }

    public static IReadOnlyList<Guid>
        ExtractCommentThreadIds(
            int schemaVersion,
            string? contentJson)
    {
        var normalized =
            Normalize(
                schemaVersion,
                contentJson);

        if (normalized is null)
        {
            return Array.Empty<Guid>();
        }

        using var document =
            JsonDocument.Parse(
                normalized.ContentJson);

        var threadIds =
            new HashSet<Guid>();

        CollectCommentThreadIds(
            document.RootElement,
            threadIds);

        return threadIds
            .OrderBy(
                value => value)
            .ToArray();
    }

    public static bool ContainsCommentAnchors(
        int schemaVersion,
        string? contentJson) =>
        ExtractCommentThreadIds(
            schemaVersion,
            contentJson)
        .Count >
            0;

    private static void CollectCommentThreadIds(
        JsonElement element,
        ISet<Guid> threadIds)
    {
        if (
            element.ValueKind ==
                JsonValueKind.Array
        )
        {
            foreach (
                var child
                in element.EnumerateArray()
            )
            {
                CollectCommentThreadIds(
                    child,
                    threadIds);
            }

            return;
        }

        if (
            element.ValueKind !=
                JsonValueKind.Object
        )
        {
            return;
        }

        if (
            element.TryGetProperty(
                "type",
                out var type) &&
            type.ValueKind ==
                JsonValueKind.String &&
            string.Equals(
                type.GetString(),
                CommentAnchorType,
                StringComparison.Ordinal) &&
            element.TryGetProperty(
                "attrs",
                out var attrs) &&
            attrs.ValueKind ==
                JsonValueKind.Object &&
            attrs.TryGetProperty(
                "threadId",
                out var threadIdValue) &&
            threadIdValue.ValueKind ==
                JsonValueKind.String &&
            Guid.TryParseExact(
                threadIdValue.GetString(),
                "D",
                out var threadId) &&
            threadId !=
                Guid.Empty
        )
        {
            threadIds.Add(
                threadId);
        }

        foreach (
            var property
            in element.EnumerateObject()
        )
        {
            CollectCommentThreadIds(
                property.Value,
                threadIds);
        }
    }
}
