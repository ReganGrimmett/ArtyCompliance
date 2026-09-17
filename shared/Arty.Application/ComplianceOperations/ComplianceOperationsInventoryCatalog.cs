namespace Arty.Application.ComplianceOperations;

public static class ComplianceOperationsSourceKeys
{
    public const string Entra = "Entra";
    public const string Intune = "Intune";
    public const string Defender = "Defender";
    public const string Azure = "Azure";
    public const string SharePoint = "SharePoint";

    public static IReadOnlyList<string> All { get; } =
        Array.AsReadOnly(
            new[]
            {
                Entra,
                Intune,
                Defender,
                Azure,
                SharePoint
            });

    public static bool IsDefined(string? value) =>
        value is
            Entra or
            Intune or
            Defender or
            Azure or
            SharePoint;
}

public static class ComplianceOperationsSourceObjectKinds
{
    public const string User = "User";
    public const string Device = "Device";
    public const string Group = "Group";
    public const string GroupMembership = "GroupMembership";
    public const string GroupOwner = "GroupOwner";
    public const string PrivilegedAssignment = "PrivilegedAssignment";
    public const string SoftwareProduct = "SoftwareProduct";
    public const string SoftwareVersion = "SoftwareVersion";
    public const string SoftwareInstallation = "SoftwareInstallation";
    public const string AzureResource = "AzureResource";
    public const string AzureRoleAssignment = "AzureRoleAssignment";
    public const string SharePointPermission = "SharePointPermission";
    public const string SharePointAccess = "SharePointAccess";
}

public static class ComplianceOperationsSyncScopes
{
    public const string Users = "Users";
    public const string Groups = "Groups";
    public const string Devices = "Devices";
    public const string AzureResources = "AzureResources";
    public const string PrivilegedAccess = "PrivilegedAccess";
    public const string Software = "Software";
    public const string SharePointAccess = "SharePointAccess";
}

public static class ComplianceOperationsSourceHealthStatuses
{
    public const string Healthy = "Healthy";
    public const string Stale = "Stale";
    public const string Failed = "Failed";
    public const string Syncing = "Syncing";
    public const string NotConfigured = "NotConfigured";

    public static IReadOnlyList<string> All { get; } =
        Array.AsReadOnly(
            new[]
            {
                Healthy,
                Stale,
                Failed,
                Syncing,
                NotConfigured
            });
}

public static class ComplianceOperationsSyncModes
{
    public const string Event = "Event";
    public const string Delta = "Delta";
    public const string Full = "Full";
    public const string Manual = "Manual";
}

public static class ComplianceOperationsSyncRunStatuses
{
    public const string Pending = "Pending";
    public const string Running = "Running";
    public const string Succeeded = "Succeeded";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}

public static class ComplianceOperationsSourceBindingStates
{
    public const string Unbound = "Unbound";
    public const string Bound = "Bound";
    public const string PotentialDuplicate = "PotentialDuplicate";
    public const string Excluded = "Excluded";
}

public static class ComplianceOperationsDeviceIdentifierKinds
{
    public const string EntraDeviceId = "EntraDeviceId";
    public const string IntuneManagedDeviceId = "IntuneManagedDeviceId";
    public const string DefenderMachineId = "DefenderMachineId";
    public const string AzureResourceId = "AzureResourceId";
    public const string SerialNumber = "SerialNumber";
    public const string HardwareUuid = "HardwareUuid";
}

public static class ComplianceOperationsDeviceReconciliationStatuses
{
    public const string Open = "Open";
    public const string Resolved = "Resolved";
}

public static class ComplianceOperationsDeviceReconciliationDispositions
{
    public const string ConfirmedSameDevice =
        "ConfirmedSameDevice";

    public const string ConfirmedSeparateDevices =
        "ConfirmedSeparateDevices";

    public const string ExcludedDuplicate =
        "ExcludedDuplicate";

    public const string NeedsMoreInformation =
        "NeedsMoreInformation";
}

public static class ComplianceOperationsPrivilegedAssignmentStates
{
    public const string Active = "Active";
    public const string Eligible = "Eligible";
}

public static class ComplianceOperationsPrivilegedAssignmentPaths
{
    public const string Direct = "Direct";
    public const string GroupBased = "GroupBased";
}

public static class ComplianceOperationsServiceAccountDetectionStatuses
{
    // STEP240GEB_SERVICE_ACCOUNT_CANONICAL_STATUS
    public const string Possible = "Possible";
    public const string Likely = "Likely";
    public const string Confirmed = "Confirmed";
    public const string NotServiceAccount = "NotServiceAccount";

    public const string Candidate = Likely;
    public const string Excluded = NotServiceAccount;

    public const string LegacyCandidate = "Candidate";
    public const string LegacyExcluded = "Excluded";

    public static IReadOnlyList<string> CanonicalValues { get; } =
    [
        Possible,
        Likely,
        Confirmed,
        NotServiceAccount
    ];

    public static IReadOnlyList<string> AcceptedFilterValues { get; } =
    [
        Possible,
        Likely,
        Confirmed,
        NotServiceAccount,
        LegacyCandidate,
        LegacyExcluded
    ];

    public static string Normalize(
        string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Service-account detection status is required.",
                nameof(value));
        }

        return value.Trim() switch
        {
            LegacyCandidate => Likely,
            LegacyExcluded => NotServiceAccount,
            var normalized => normalized
        };
    }

    public static bool IsAutomatic(
        string value)
    {
        var normalized =
            Normalize(value);

        return normalized == Possible ||
               normalized == Likely;
    }
}

public static class ComplianceOperationsServiceAccountSubtypes
{
    public const string BreakGlass = "BreakGlass";
    public const string Automation = "Automation";
    public const string Application = "Application";
    public const string Integration = "Integration";
    public const string SharedTechnical = "SharedTechnical";
    public const string Other = "Other";

    /*
     * Persistence-only sentinel for Confirmed rows created before
     * Step 240GE introduced mandatory subtype governance.
     *
     * It is intentionally excluded from Values so no new governance
     * mutation can select it. A human review must replace it with one
     * of the six canonical subtypes.
     */
    public const string LegacyUnspecified =
        "LegacyUnspecified";

    public static IReadOnlyList<string> Values { get; } =
    [
        BreakGlass,
        Automation,
        Application,
        Integration,
        SharedTechnical,
        Other
    ];

    public static IReadOnlyList<string> PersistenceValues { get; } =
    [
        BreakGlass,
        Automation,
        Application,
        Integration,
        SharedTechnical,
        Other,
        LegacyUnspecified
    ];

    public static bool IsPersistenceSupported(
        string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        PersistenceValues.Contains(
            value.Trim(),
            StringComparer.Ordinal);
    public static bool IsSupported(
        string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        Values.Contains(
            value.Trim(),
            StringComparer.Ordinal);
}

public static class ComplianceOperationsServiceAccountDetectionRules
{
    public static string ResolveAutomaticStatus(
        int enabledSignalCount,
        int likelyThreshold)
    {
        if (enabledSignalCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(enabledSignalCount),
                "At least one enabled service-account signal is required.");
        }

        if (likelyThreshold < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(likelyThreshold),
                "Service-account likely threshold must be at least one.");
        }

        return enabledSignalCount >= likelyThreshold
            ? ComplianceOperationsServiceAccountDetectionStatuses.Likely
            : ComplianceOperationsServiceAccountDetectionStatuses.Possible;
    }
}

public static class ComplianceOperationsSoftwareGovernanceStatuses
{
    public const string ReviewRequired = "ReviewRequired";
    public const string Authorized = "Authorized";
    public const string Unauthorized = "Unauthorized";
    public const string Exception = "Exception";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                ReviewRequired,
                Authorized,
                Unauthorized,
                Exception
            },
            StringComparer.Ordinal);

    public static bool IsSupported(
        string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        All.Contains(
            value.Trim());
}

public static class ComplianceOperationsSoftwareGovernanceLevels
{
    public const string Product = "Product";
    public const string Version = "Version";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Product,
                Version
            },
            StringComparer.Ordinal);
}

public static class ComplianceOperationsPrincipalKinds
{
    public const string User = "User";
    public const string Group = "Group";
}

public static class ComplianceOperationsSharePointResourceKinds
{
    public const string Site = "Site";
    public const string Library = "Library";
}