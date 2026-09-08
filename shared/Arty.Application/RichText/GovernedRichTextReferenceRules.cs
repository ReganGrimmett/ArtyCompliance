using System.Text.Json;

namespace Arty.Application.RichText;

public sealed record
    GovernedRichTextReferenceIdentity(
        string TargetObjectType,
        Guid TargetObjectId,
        Guid? TargetVersionId,
        string? TargetSectionId,
        string DisplayLabel);

public static class
    GovernedRichTextReferenceRules
{
    public const int MaximumDisplayLabelLength =
        300;

    public const int MaximumSectionIdentityLength =
        200;

    public static readonly
        IReadOnlySet<string>
        AllowedTargetObjectTypes =
            new HashSet<string>(
                new[]
                {
                    "Document",
                    "DocumentSection",
                    "Artifact",
                    "ArtifactVersion",
                    "Evidence",
                    "FrameworkRequirement",
                    "Objective",
                    "Assessment",
                    "Finding",
                    "Poam",
                    "Task"
                },
                StringComparer.Ordinal);

    private static readonly
        IReadOnlySet<string>
        AllowedAttributeNames =
            new HashSet<string>(
                new[]
                {
                    "targetObjectType",
                    "targetObjectId",
                    "targetVersionId",
                    "targetSectionId",
                    "displayLabel"
                },
                StringComparer.Ordinal);

    internal static void
        ValidateReferenceObject(
            JsonElement element,
            string referenceType)
    {
        if (
            !string.Equals(
                referenceType,
                "artyReference",
                StringComparison.Ordinal) &&
            !string.Equals(
                referenceType,
                "artyInternalLink",
                StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Unsupported governed rich-text reference type.");
        }

        if (
            !element.TryGetProperty(
                "attrs",
                out var attrs) ||
            attrs.ValueKind !=
                JsonValueKind.Object)
        {
            throw new ArgumentException(
                "Governed Arty references require an attrs object.");
        }

        foreach (
            var property
            in attrs.EnumerateObject())
        {
            if (
                !AllowedAttributeNames.Contains(
                    property.Name))
            {
                throw new ArgumentException(
                    $"Governed Arty reference attribute '{property.Name}' is not allowed.");
            }
        }

        var identity =
            ReadIdentity(
                attrs);

        ValidateIdentity(
            identity);

        if (
            string.Equals(
                referenceType,
                "artyReference",
                StringComparison.Ordinal) &&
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
                "Inline Arty reference nodes cannot contain child content.");
        }
    }

    internal static
        IReadOnlyList<
            GovernedRichTextReferenceIdentity>
        ExtractFromNormalizedJson(
            string contentJson)
    {
        using var document =
            JsonDocument.Parse(
                contentJson);

        var found =
            new Dictionary<
                string,
                GovernedRichTextReferenceIdentity>(
                StringComparer.Ordinal);

        Collect(
            document.RootElement,
            found);

        return found.Values
            .OrderBy(
                value =>
                    value.TargetObjectType,
                StringComparer.Ordinal)
            .ThenBy(
                value =>
                    value.DisplayLabel,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static void Collect(
        JsonElement element,
        IDictionary<
            string,
            GovernedRichTextReferenceIdentity>
            destination)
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
                (
                    string.Equals(
                        type.GetString(),
                        "artyReference",
                        StringComparison.Ordinal) ||
                    string.Equals(
                        type.GetString(),
                        "artyInternalLink",
                        StringComparison.Ordinal)
                ) &&
                element.TryGetProperty(
                    "attrs",
                    out var attrs) &&
                attrs.ValueKind ==
                    JsonValueKind.Object)
            {
                var identity =
                    ReadIdentity(
                        attrs);

                ValidateIdentity(
                    identity);

                destination[
                    IdentityKey(
                        identity)] =
                    identity;
            }

            foreach (
                var property
                in element.EnumerateObject())
            {
                Collect(
                    property.Value,
                    destination);
            }

            return;
        }

        if (
            element.ValueKind ==
                JsonValueKind.Array)
        {
            foreach (
                var item
                in element.EnumerateArray())
            {
                Collect(
                    item,
                    destination);
            }
        }
    }

    private static
        GovernedRichTextReferenceIdentity
        ReadIdentity(
            JsonElement attrs)
    {
        var targetObjectType =
            RequiredString(
                attrs,
                "targetObjectType");

        var targetObjectId =
            RequiredGuid(
                attrs,
                "targetObjectId");

        var targetVersionId =
            OptionalGuid(
                attrs,
                "targetVersionId");

        var targetSectionId =
            OptionalString(
                attrs,
                "targetSectionId");

        var displayLabel =
            RequiredString(
                attrs,
                "displayLabel");

        return new(
            targetObjectType,
            targetObjectId,
            targetVersionId,
            targetSectionId,
            displayLabel);
    }

    private static void
        ValidateIdentity(
            GovernedRichTextReferenceIdentity
                identity)
    {
        if (
            !AllowedTargetObjectTypes.Contains(
                identity.TargetObjectType))
        {
            throw new ArgumentException(
                $"Governed Arty reference target type '{identity.TargetObjectType}' is not supported.");
        }

        if (
            identity.TargetObjectId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Governed Arty reference targetObjectId must be a non-empty GUID.");
        }

        if (
            identity.TargetVersionId ==
                Guid.Empty)
        {
            throw new ArgumentException(
                "Governed Arty reference targetVersionId cannot be an empty GUID.");
        }

        if (
            string.IsNullOrWhiteSpace(
                identity.DisplayLabel) ||
            identity.DisplayLabel.Length >
                MaximumDisplayLabelLength ||
            identity.DisplayLabel.Any(
                char.IsControl))
        {
            throw new ArgumentException(
                "Governed Arty reference displayLabel is invalid.");
        }

        if (
            identity.TargetSectionId is not null &&
            (
                string.IsNullOrWhiteSpace(
                    identity.TargetSectionId) ||
                identity.TargetSectionId.Length >
                    MaximumSectionIdentityLength ||
                identity.TargetSectionId.Any(
                    char.IsControl)
            ))
        {
            throw new ArgumentException(
                "Governed Arty reference targetSectionId is invalid.");
        }
    }

    private static string IdentityKey(
        GovernedRichTextReferenceIdentity
            value)
    {
        return string.Join(
            "|",
            value.TargetObjectType,
            value.TargetObjectId.ToString(
                "D"),
            value.TargetVersionId?
                .ToString(
                    "D") ??
                string.Empty,
            value.TargetSectionId ??
                string.Empty);
    }

    private static string RequiredString(
        JsonElement attrs,
        string name)
    {
        if (
            !attrs.TryGetProperty(
                name,
                out var property) ||
            property.ValueKind !=
                JsonValueKind.String)
        {
            throw new ArgumentException(
                $"Governed Arty reference {name} is required.");
        }

        return property.GetString() ??
            string.Empty;
    }

    private static string? OptionalString(
        JsonElement attrs,
        string name)
    {
        if (
            !attrs.TryGetProperty(
                name,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null)
        {
            return null;
        }

        if (
            property.ValueKind !=
                JsonValueKind.String)
        {
            throw new ArgumentException(
                $"Governed Arty reference {name} must be a string or null.");
        }

        return property.GetString();
    }

    private static Guid RequiredGuid(
        JsonElement attrs,
        string name)
    {
        var value =
            RequiredString(
                attrs,
                name);

        if (
            !Guid.TryParse(
                value,
                out var parsed) ||
            parsed ==
                Guid.Empty)
        {
            throw new ArgumentException(
                $"Governed Arty reference {name} must be a non-empty GUID.");
        }

        return parsed;
    }

    private static Guid? OptionalGuid(
        JsonElement attrs,
        string name)
    {
        var value =
            OptionalString(
                attrs,
                name);

        if (value is null)
        {
            return null;
        }

        if (
            !Guid.TryParse(
                value,
                out var parsed) ||
            parsed ==
                Guid.Empty)
        {
            throw new ArgumentException(
                $"Governed Arty reference {name} must be a non-empty GUID or null.");
        }

        return parsed;
    }
}
