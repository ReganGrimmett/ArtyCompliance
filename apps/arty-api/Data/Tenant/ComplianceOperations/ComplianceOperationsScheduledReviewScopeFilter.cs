using System.Text.Json;
using Arty.Application.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class ComplianceScheduledReviewScopeKeys
{
    public const string Users = "Users";
    public const string Devices = "Devices";
    public const string Groups = "Groups";
    public const string PrivilegedAccess = "PrivilegedAccess";
    public const string ServiceAccounts = "ServiceAccounts";
    public const string Software = "Software";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Users,
                Devices,
                Groups,
                PrivilegedAccess,
                ServiceAccounts,
                Software
            },
            StringComparer.Ordinal);
}

public static class ComplianceScheduledReviewSubjectKinds
{
    public const string User = "User";
    public const string Device = "Device";
    public const string Group = "Group";
    public const string PrivilegedAssignment =
        "PrivilegedAssignment";
    public const string PrivilegedUser =
        "PrivilegedUser";
    public const string ServiceAccount =
        "ServiceAccount";
    public const string SoftwareProduct =
        "SoftwareProduct";
    public const string SoftwareVersion =
        "SoftwareVersion";
}

public sealed class ComplianceScheduledReviewScopeFilter
{
    public IReadOnlyList<string> UserTypes { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<string> ClassificationKeys { get; init; } =
        Array.Empty<string>();

    public bool InactiveOnly { get; init; }

    public bool ExcludedFromInactivityOnly { get; init; }

    public IReadOnlyList<string> OperatingSystems { get; init; } =
        Array.Empty<string>();

    public bool MissingRequiredCoverageOnly { get; init; }

    public IReadOnlyList<Guid> GroupIds { get; init; } =
        Array.Empty<Guid>();

    public bool PrivilegedOnly { get; init; }

    public string PrivilegedSubjectLevel { get; init; } =
        "Assignment";

    public IReadOnlyList<string> AssignmentStates { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<string> AssignmentPaths { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<string> DetectionStatuses { get; init; } =
        Array.Empty<string>();

    public IReadOnlyList<string> Subtypes { get; init; } =
        Array.Empty<string>();

    public string SoftwareLevel { get; init; } =
        "Product";

    public IReadOnlyList<string> GovernanceStatuses { get; init; } =
        Array.Empty<string>();
}

public static class ComplianceScheduledReviewScopeFilters
{
    private const int MaximumValuesPerProperty =
        500;

    private const int MaximumValueLength =
        200;

    private static readonly IReadOnlyDictionary<
        string,
        IReadOnlySet<string>> AllowedProperties =
        new Dictionary<
            string,
            IReadOnlySet<string>>(
                StringComparer.Ordinal)
        {
            [ComplianceScheduledReviewScopeKeys.Users] =
                PropertySet(
                    "userTypes",
                    "classificationKeys",
                    "inactiveOnly",
                    "excludedFromInactivityOnly"),

            [ComplianceScheduledReviewScopeKeys.Devices] =
                PropertySet(
                    "classificationKeys",
                    "operatingSystems",
                    "inactiveOnly",
                    "missingRequiredCoverageOnly"),

            [ComplianceScheduledReviewScopeKeys.Groups] =
                PropertySet(
                    "groupIds",
                    "privilegedOnly"),

            [ComplianceScheduledReviewScopeKeys.PrivilegedAccess] =
                PropertySet(
                    "subjectLevel",
                    "assignmentStates",
                    "assignmentPaths"),

            [ComplianceScheduledReviewScopeKeys.ServiceAccounts] =
                PropertySet(
                    "detectionStatuses",
                    "subtypes"),

            [ComplianceScheduledReviewScopeKeys.Software] =
                PropertySet(
                    "softwareLevel",
                    "governanceStatuses")
        };

    private static readonly IReadOnlySet<string>
        PrivilegedSubjectLevels =
        PropertySet(
            "Assignment",
            "User");

    private static readonly IReadOnlySet<string>
        SoftwareLevels =
        PropertySet(
            "Product",
            "Version");

    private static readonly IReadOnlySet<string>
        AssignmentStates =
        PropertySet(
            ComplianceOperationsPrivilegedAssignmentStates.Active,
            ComplianceOperationsPrivilegedAssignmentStates.Eligible);

    private static readonly IReadOnlySet<string>
        AssignmentPaths =
        PropertySet(
            ComplianceOperationsPrivilegedAssignmentPaths.Direct,
            ComplianceOperationsPrivilegedAssignmentPaths.GroupBased);

    private static readonly IReadOnlySet<string>
        DetectionStatuses =
        PropertySet(
            ComplianceOperationsServiceAccountDetectionStatuses.Possible,
            ComplianceOperationsServiceAccountDetectionStatuses.Likely,
            ComplianceOperationsServiceAccountDetectionStatuses.Confirmed,
            ComplianceOperationsServiceAccountDetectionStatuses.NotServiceAccount,
            ComplianceOperationsServiceAccountDetectionStatuses.LegacyCandidate,
            ComplianceOperationsServiceAccountDetectionStatuses.LegacyExcluded);

    private static readonly IReadOnlySet<string>
        GovernanceStatuses =
        PropertySet(
            ComplianceOperationsSoftwareGovernanceStatuses.ReviewRequired,
            ComplianceOperationsSoftwareGovernanceStatuses.Authorized,
            ComplianceOperationsSoftwareGovernanceStatuses.Unauthorized,
            ComplianceOperationsSoftwareGovernanceStatuses.Exception);

    public static string Normalize(
        string scopeKey,
        string? scopeFilterJson)
    {
        if (
            !AllowedProperties.TryGetValue(
                scopeKey,
                out var allowed))
        {
            throw new ArgumentException(
                $"Unsupported Scheduled Review scope '{scopeKey}'.",
                nameof(scopeKey));
        }

        var json =
            string.IsNullOrWhiteSpace(
                scopeFilterJson)
                ? "{}"
                : scopeFilterJson;

        using var document =
            JsonDocument.Parse(
                json);

        if (
            document.RootElement.ValueKind !=
            JsonValueKind.Object)
        {
            throw new ArgumentException(
                "Scheduled Review scope filter must be a JSON object.",
                nameof(scopeFilterJson));
        }

        var seen =
            new HashSet<string>(
                StringComparer.Ordinal);

        var canonical =
            new SortedDictionary<
                string,
                object?>(
                    StringComparer.Ordinal);

        foreach (
            var property in
            document.RootElement
                .EnumerateObject())
        {
            if (!seen.Add(property.Name))
            {
                throw new ArgumentException(
                    $"Scheduled Review scope filter property '{property.Name}' is duplicated.",
                    nameof(scopeFilterJson));
            }

            if (!allowed.Contains(property.Name))
            {
                throw new ArgumentException(
                    $"Scheduled Review scope filter property '{property.Name}' is not valid for scope '{scopeKey}'.",
                    nameof(scopeFilterJson));
            }

            switch (property.Name)
            {
                case "userTypes":
                case "classificationKeys":
                case "operatingSystems":
                case "subtypes":
                    AddStrings(
                        canonical,
                        property.Name,
                        property.Value,
                        allowedValues:
                            null);
                    break;

                case "assignmentStates":
                    AddStrings(
                        canonical,
                        property.Name,
                        property.Value,
                        AssignmentStates);
                    break;

                case "assignmentPaths":
                    AddStrings(
                        canonical,
                        property.Name,
                        property.Value,
                        AssignmentPaths);
                    break;

                case "detectionStatuses":
                    AddStrings(
                        canonical,
                        property.Name,
                        property.Value,
                        DetectionStatuses);
                    break;

                case "governanceStatuses":
                    AddStrings(
                        canonical,
                        property.Name,
                        property.Value,
                        GovernanceStatuses);
                    break;

                case "groupIds":
                    AddGuids(
                        canonical,
                        property.Name,
                        property.Value);
                    break;

                case "inactiveOnly":
                case "excludedFromInactivityOnly":
                case "missingRequiredCoverageOnly":
                case "privilegedOnly":
                    AddTrueBoolean(
                        canonical,
                        property.Name,
                        property.Value);
                    break;

                case "subjectLevel":
                    AddEnum(
                        canonical,
                        property.Name,
                        property.Value,
                        PrivilegedSubjectLevels,
                        defaultValue:
                            "Assignment");
                    break;

                case "softwareLevel":
                    AddEnum(
                        canonical,
                        property.Name,
                        property.Value,
                        SoftwareLevels,
                        defaultValue:
                            "Product");
                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unhandled Scheduled Review scope-filter property '{property.Name}'.");
            }
        }

        return JsonSerializer.Serialize(
            canonical,
            ComplianceOperationsSettingsDefaults
                .JsonOptions);
    }

    public static ComplianceScheduledReviewScopeFilter Parse(
        string scopeKey,
        string? scopeFilterJson)
    {
        var normalized =
            Normalize(
                scopeKey,
                scopeFilterJson);

        using var document =
            JsonDocument.Parse(
                normalized);

        var root =
            document.RootElement;

        return new ComplianceScheduledReviewScopeFilter
        {
            UserTypes =
                ReadStrings(
                    root,
                    "userTypes"),

            ClassificationKeys =
                ReadStrings(
                    root,
                    "classificationKeys"),

            InactiveOnly =
                ReadBoolean(
                    root,
                    "inactiveOnly"),

            ExcludedFromInactivityOnly =
                ReadBoolean(
                    root,
                    "excludedFromInactivityOnly"),

            OperatingSystems =
                ReadStrings(
                    root,
                    "operatingSystems"),

            MissingRequiredCoverageOnly =
                ReadBoolean(
                    root,
                    "missingRequiredCoverageOnly"),

            GroupIds =
                ReadGuids(
                    root,
                    "groupIds"),

            PrivilegedOnly =
                ReadBoolean(
                    root,
                    "privilegedOnly"),

            PrivilegedSubjectLevel =
                ReadString(
                    root,
                    "subjectLevel")
                ??
                "Assignment",

            AssignmentStates =
                ReadStrings(
                    root,
                    "assignmentStates"),

            AssignmentPaths =
                ReadStrings(
                    root,
                    "assignmentPaths"),

            DetectionStatuses =
                ReadStrings(
                    root,
                    "detectionStatuses"),

            Subtypes =
                ReadStrings(
                    root,
                    "subtypes"),

            SoftwareLevel =
                ReadString(
                    root,
                    "softwareLevel")
                ??
                "Product",

            GovernanceStatuses =
                ReadStrings(
                    root,
                    "governanceStatuses")
        };
    }

    private static IReadOnlySet<string> PropertySet(
        params string[] values) =>
        new HashSet<string>(
            values,
            StringComparer.Ordinal);

    private static void AddStrings(
        IDictionary<string, object?> canonical,
        string name,
        JsonElement value,
        IReadOnlySet<string>? allowedValues)
    {
        if (
            value.ValueKind !=
            JsonValueKind.Array)
        {
            throw Invalid(
                name,
                "must be an array of strings");
        }

        var values =
            new SortedSet<string>(
                StringComparer.Ordinal);

        foreach (
            var item in
            value.EnumerateArray())
        {
            if (
                item.ValueKind !=
                JsonValueKind.String)
            {
                throw Invalid(
                    name,
                    "must contain only strings");
            }

            var text =
                item.GetString()?.Trim();

            if (
                string.IsNullOrWhiteSpace(
                    text) ||
                text.Length >
                    MaximumValueLength)
            {
                throw Invalid(
                    name,
                    $"contains a blank value or a value longer than {MaximumValueLength} characters");
            }

            if (
                allowedValues is not null &&
                !allowedValues.Contains(
                    text))
            {
                throw Invalid(
                    name,
                    $"contains unsupported value '{text}'");
            }

            values.Add(
                text);
        }

        if (
            values.Count >
            MaximumValuesPerProperty)
        {
            throw Invalid(
                name,
                $"cannot contain more than {MaximumValuesPerProperty} values");
        }

        if (values.Count > 0)
        {
            canonical[name] =
                values.ToArray();
        }
    }

    private static void AddGuids(
        IDictionary<string, object?> canonical,
        string name,
        JsonElement value)
    {
        if (
            value.ValueKind !=
            JsonValueKind.Array)
        {
            throw Invalid(
                name,
                "must be an array of GUID strings");
        }

        var values =
            new SortedSet<Guid>();

        foreach (
            var item in
            value.EnumerateArray())
        {
            if (
                item.ValueKind !=
                    JsonValueKind.String ||
                !Guid.TryParse(
                    item.GetString(),
                    out var parsed) ||
                parsed == Guid.Empty)
            {
                throw Invalid(
                    name,
                    "must contain only non-empty GUID values");
            }

            values.Add(
                parsed);
        }

        if (
            values.Count >
            MaximumValuesPerProperty)
        {
            throw Invalid(
                name,
                $"cannot contain more than {MaximumValuesPerProperty} values");
        }

        if (values.Count > 0)
        {
            canonical[name] =
                values.ToArray();
        }
    }

    private static void AddTrueBoolean(
        IDictionary<string, object?> canonical,
        string name,
        JsonElement value)
    {
        if (
            value.ValueKind is not
                (JsonValueKind.True or
                 JsonValueKind.False))
        {
            throw Invalid(
                name,
                "must be a Boolean");
        }

        if (value.GetBoolean())
        {
            canonical[name] =
                true;
        }
    }

    private static void AddEnum(
        IDictionary<string, object?> canonical,
        string name,
        JsonElement value,
        IReadOnlySet<string> allowedValues,
        string defaultValue)
    {
        if (
            value.ValueKind !=
            JsonValueKind.String)
        {
            throw Invalid(
                name,
                "must be a string");
        }

        var text =
            value.GetString();

        if (
            string.IsNullOrWhiteSpace(
                text) ||
            !allowedValues.Contains(
                text))
        {
            throw Invalid(
                name,
                $"contains unsupported value '{text}'");
        }

        if (
            !string.Equals(
                text,
                defaultValue,
                StringComparison.Ordinal))
        {
            canonical[name] =
                text;
        }
    }

    private static IReadOnlyList<string> ReadStrings(
        JsonElement root,
        string name)
    {
        if (
            !root.TryGetProperty(
                name,
                out var value))
        {
            return Array.Empty<string>();
        }

        return value
            .EnumerateArray()
            .Select(
                item =>
                    item.GetString()!)
            .ToArray();
    }

    private static IReadOnlyList<Guid> ReadGuids(
        JsonElement root,
        string name)
    {
        if (
            !root.TryGetProperty(
                name,
                out var value))
        {
            return Array.Empty<Guid>();
        }

        return value
            .EnumerateArray()
            .Select(
                item =>
                    Guid.Parse(
                        item.GetString()!))
            .ToArray();
    }

    private static bool ReadBoolean(
        JsonElement root,
        string name) =>
        root.TryGetProperty(
            name,
            out var value) &&
        value.GetBoolean();

    private static string? ReadString(
        JsonElement root,
        string name) =>
        root.TryGetProperty(
            name,
            out var value)
            ? value.GetString()
            : null;

    private static ArgumentException Invalid(
        string property,
        string reason) =>
        new(
            $"Scheduled Review scope filter property '{property}' {reason}.");
}