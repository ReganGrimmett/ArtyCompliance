using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Technologies;

public static class TechnologyDefinitionScopes
{
    public const string Baseline = "Baseline";
    public const string Organization = "Organization";
    public const string Provider = "Provider";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Baseline,
                Organization,
                Provider
            },
            StringComparer.Ordinal);
}

public static class TechnologyDefinitionVersionStates
{
    public const string Draft = "Draft";
    public const string Published = "Published";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Draft,
                Published
            },
            StringComparer.Ordinal);
}

public static class TechnologyTaxonomyKinds
{
    public const string Category = "Category";
    public const string Type = "Type";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Category,
                Type
            },
            StringComparer.Ordinal);
}

public static class TechnologyCloudEnvironments
{
    public const string Commercial = "Commercial";
    public const string GCC = "GCC";
    public const string GCCHigh = "GCCHigh";
    public const string PrivateCloud = "PrivateCloud";
    public const string OnPremises = "OnPremises";
    public const string Other = "Other";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Commercial,
                GCC,
                GCCHigh,
                PrivateCloud,
                OnPremises,
                Other
            },
            StringComparer.Ordinal);
}

public static class TechnologyServiceModels
{
    public const string SaaS = "SaaS";
    public const string PaaS = "PaaS";
    public const string IaaS = "IaaS";
    public const string OnPremises = "OnPremises";
    public const string Hybrid = "Hybrid";
    public const string Other = "Other";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                SaaS,
                PaaS,
                IaaS,
                OnPremises,
                Hybrid,
                Other
            },
            StringComparer.Ordinal);
}

public static class TechnologyOfferingAvailabilityStates
{
    public const string Available = "Available";
    public const string Limited = "Limited";
    public const string Unavailable = "Unavailable";
    public const string Unknown = "Unknown";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Available,
                Limited,
                Unavailable,
                Unknown
            },
            StringComparer.Ordinal);
}

public static class TechnologyMappingTypes
{
    public const string Framework = "Framework";
    public const string Control = "Control";
    public const string Artifact = "Artifact";
    public const string Document = "Document";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Framework,
                Control,
                Artifact,
                Document
            },
            StringComparer.Ordinal);
}

public static class TechnologyReferenceModes
{
    public const string Live = "Live";
    public const string Pinned = "Pinned";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Live,
                Pinned
            },
            StringComparer.Ordinal);
}

public static class TechnologyConnectorCapabilityTypes
{
    public const string Discovery = "Discovery";
    public const string Evidence = "Evidence";
    public const string Configuration = "Configuration";
    public const string Inventory = "Inventory";
    public const string Identity = "Identity";
    public const string Telemetry = "Telemetry";
    public const string Remediation = "Remediation";
}

public static class TechnologyConnectorDirections
{
    public const string Read = "Read";
    public const string Write = "Write";
    public const string Bidirectional = "Bidirectional";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Read,
                Write,
                Bidirectional
            },
            StringComparer.Ordinal);
}

public sealed record TechnologyDefinitionDraft(
    string Name,
    string Vendor,
    string Product,
    string CategoryKey,
    string TypeKey,
    string? Description,
    Guid? CustomFieldSchemaId,
    Guid? CustomFieldSchemaVersionId,
    string? CustomFieldsJson);

public sealed record TechnologyValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors);

public static class TechnologyRegistryValidator
{
    private static readonly Regex KeyPattern =
        new(
            "^[a-z0-9][a-z0-9._-]{1,99}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static TechnologyValidationResult ValidateDefinition(
        TechnologyDefinitionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var errors = new List<string>();

        RequireText(
            draft.Name,
            "Technology name",
            200,
            errors);

        RequireText(
            draft.Vendor,
            "Technology vendor",
            200,
            errors);

        RequireText(
            draft.Product,
            "Technology product",
            200,
            errors);

        ValidateKey(
            draft.CategoryKey,
            "Category key",
            errors);

        ValidateKey(
            draft.TypeKey,
            "Type key",
            errors);

        if (
            draft.Description is { Length: > 4000 })
        {
            errors.Add(
                "Technology description exceeds 4000 characters.");
        }

        var hasSchema =
            draft.CustomFieldSchemaId.HasValue;

        var hasSchemaVersion =
            draft.CustomFieldSchemaVersionId.HasValue;

        if (hasSchema != hasSchemaVersion)
        {
            errors.Add(
                "Custom field schema and schema version must be supplied together.");
        }

        if (!string.IsNullOrWhiteSpace(
                draft.CustomFieldsJson))
        {
            try
            {
                using var document =
                    JsonDocument.Parse(
                        draft.CustomFieldsJson);

                if (
                    document.RootElement.ValueKind !=
                    JsonValueKind.Object)
                {
                    errors.Add(
                        "Technology custom fields must be a JSON object.");
                }

                if (
                    document.RootElement.EnumerateObject()
                        .Any() &&
                    !hasSchema)
                {
                    errors.Add(
                        "Non-empty Technology custom fields require a schema and exact schema version.");
                }
            }
            catch (JsonException)
            {
                errors.Add(
                    "Technology custom fields contain invalid JSON.");
            }
        }

        return new TechnologyValidationResult(
            errors.Count == 0,
            errors);
    }

    public static void ValidateTaxonomyKey(
        string key)
    {
        if (!KeyPattern.IsMatch(
                key?.Trim() ?? string.Empty))
        {
            throw new ArgumentException(
                "Technology taxonomy key is invalid.");
        }
    }

    public static string NormalizeKey(
        string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            value);

        return value.Trim()
            .ToLowerInvariant();
    }

    public static string ComputeFingerprint(
        TechnologyDefinitionDraft draft)
    {
        var canonical =
            JsonSerializer.Serialize(
                new
                {
                    Name =
                        draft.Name.Trim(),

                    Vendor =
                        draft.Vendor.Trim(),

                    Product =
                        draft.Product.Trim(),

                    CategoryKey =
                        NormalizeKey(
                            draft.CategoryKey),

                    TypeKey =
                        NormalizeKey(
                            draft.TypeKey),

                    Description =
                        NormalizeOptional(
                            draft.Description),

                    draft.CustomFieldSchemaId,
                    draft.CustomFieldSchemaVersionId,

                    CustomFieldsJson =
                        NormalizeJson(
                            draft.CustomFieldsJson)
                });

        return Convert.ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        canonical)))
            .ToLowerInvariant();
    }

    private static string NormalizeJson(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "{}";
        }

        using var document =
            JsonDocument.Parse(value);

        return JsonSerializer.Serialize(
            document.RootElement);
    }

    private static string? NormalizeOptional(
        string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static void ValidateKey(
        string value,
        string label,
        ICollection<string> errors)
    {
        if (!KeyPattern.IsMatch(
                value?.Trim() ?? string.Empty))
        {
            errors.Add(
                $"{label} is invalid.");
        }
    }

    private static void RequireText(
        string value,
        string label,
        int maxLength,
        ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(
                $"{label} is required.");

            return;
        }

        if (value.Trim().Length > maxLength)
        {
            errors.Add(
                $"{label} exceeds {maxLength} characters.");
        }
    }
}

public sealed record BaselineTechnologySeed(
    string StableKey,
    string Name,
    string Vendor,
    string Product,
    string CategoryKey,
    string TypeKey,
    string Description);

public static class BaselineTechnologyCatalog
{
    public static IReadOnlyList<BaselineTechnologySeed> Items { get; } =
        new[]
        {
            new BaselineTechnologySeed(
                "microsoft.entra-id",
                "Microsoft Entra ID",
                "Microsoft",
                "Entra ID",
                "identity",
                "identity-provider",
                "Cloud identity and access management."),

            new BaselineTechnologySeed(
                "microsoft.azure",
                "Microsoft Azure",
                "Microsoft",
                "Azure",
                "cloud-platform",
                "cloud-service",
                "Microsoft cloud platform."),

            new BaselineTechnologySeed(
                "microsoft.microsoft-365",
                "Microsoft 365",
                "Microsoft",
                "Microsoft 365",
                "productivity",
                "saas-suite",
                "Microsoft productivity and collaboration platform."),

            new BaselineTechnologySeed(
                "microsoft.intune",
                "Microsoft Intune",
                "Microsoft",
                "Intune",
                "endpoint-management",
                "device-management",
                "Endpoint and device management platform."),

            new BaselineTechnologySeed(
                "microsoft.defender-endpoint",
                "Microsoft Defender for Endpoint",
                "Microsoft",
                "Defender for Endpoint",
                "security",
                "endpoint-security",
                "Endpoint detection and response platform."),

            new BaselineTechnologySeed(
                "microsoft.purview",
                "Microsoft Purview",
                "Microsoft",
                "Purview",
                "security",
                "data-governance",
                "Data governance, information protection, and compliance platform.")
        };
}