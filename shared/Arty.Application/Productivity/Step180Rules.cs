using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Arty.Application.Productivity;

public static class Step180Rules
{
    public const int MaximumSearchTake =
        100;

    public const int MaximumRecentTake =
        100;

    public const int MaximumJsonBytes =
        32 * 1024;

    public static IReadOnlySet<string>
        AllowedItemTypes { get; } =
            new HashSet<string>(
                new[]
                {
                    "Assessment",
                    "Artifact",
                    "WorkItem",
                    "CalendarItem",
                    "Finding",
                    "PoamItem",
                    "ManagedDocument",
                    "AssuranceReview",
                    "AssuranceObservation"
                },
                StringComparer.Ordinal);

    public static string ScopeKey(
        Guid? assessmentId) =>
        assessmentId.HasValue
            ? "assessment:" +
                assessmentId.Value.ToString("N")
            : "organization";

    public static string NormalizeSearchQuery(
        string? value)
    {
        var normalized =
            RequireText(
                value,
                "Search query",
                200);

        if (normalized.Length < 2)
        {
            throw new ArgumentException(
                "Search query must contain at least two characters.");
        }

        return normalized;
    }

    public static int BoundedTake(
        int value,
        int maximum = MaximumSearchTake) =>
        Math.Clamp(
            value,
            1,
            maximum);

    public static string RequireText(
        string? value,
        string fieldName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                $"{fieldName} is required.");
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw new ArgumentException(
                $"{fieldName} cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    public static string? OptionalText(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        if (normalized.Length >
            maximumLength)
        {
            throw new ArgumentException(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    public static string NormalizeItemType(
        string? value)
    {
        var normalized =
            RequireText(
                value,
                "Item type",
                100);

        var match =
            AllowedItemTypes
                .FirstOrDefault(
                    x =>
                        string.Equals(
                            x,
                            normalized,
                            StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            throw new ArgumentException(
                $"Unsupported item type '{normalized}'.");
        }

        return match;
    }

    public static string CanonicalizeJson(
        string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return "{}";
        }

        if (
            Encoding.UTF8.GetByteCount(json) >
            MaximumJsonBytes
        )
        {
            throw new ArgumentException(
                $"JSON payload cannot exceed {MaximumJsonBytes} UTF-8 bytes.");
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    json,
                    new JsonDocumentOptions
                    {
                        AllowTrailingCommas = false,
                        CommentHandling =
                            JsonCommentHandling.Disallow,
                        MaxDepth = 64
                    });

            using var stream =
                new MemoryStream();

            using (
                var writer =
                    new Utf8JsonWriter(
                        stream,
                        new JsonWriterOptions
                        {
                            Indented = false
                        })
            )
            {
                WriteCanonical(
                    writer,
                    document.RootElement);

                writer.Flush();
            }

            return Encoding.UTF8.GetString(
                stream.ToArray());
        }
        catch (JsonException exception)
        {
            throw new ArgumentException(
                "JSON payload is invalid.",
                exception);
        }
    }

    public static string? OptionalCanonicalizeJson(
        string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? null
            : CanonicalizeJson(json);

    public static string Sha256Hex(
        byte[] content)
    {
        var hash =
            SHA256.HashData(content);

        return Convert
            .ToHexString(hash)
            .ToLowerInvariant();
    }

    public static string CsvEscape(
        string? value)
    {
        value ??= string.Empty;

        if (
            value.Contains(',') ||
            value.Contains('"') ||
            value.Contains('\r') ||
            value.Contains('\n')
        )
        {
            return
                "\"" +
                value.Replace(
                    "\"",
                    "\"\"") +
                "\"";
        }

        return value;
    }

    private static void WriteCanonical(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
            {
                writer.WriteStartObject();

                foreach (
                    var property
                    in element
                        .EnumerateObject()
                        .OrderBy(
                            x => x.Name,
                            StringComparer.Ordinal)
                )
                {
                    writer.WritePropertyName(
                        property.Name);

                    WriteCanonical(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();

                break;
            }

            case JsonValueKind.Array:
            {
                writer.WriteStartArray();

                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    WriteCanonical(
                        writer,
                        item);
                }

                writer.WriteEndArray();

                break;
            }

            case JsonValueKind.String:
                writer.WriteStringValue(
                    element.GetString());
                break;

            case JsonValueKind.Number:
                writer.WriteRawValue(
                    element.GetRawText());
                break;

            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;

            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;

            case JsonValueKind.Null:
                writer.WriteNullValue();
                break;

            default:
                throw new ArgumentException(
                    "Unsupported JSON value.");
        }
    }
}