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
    public const string Candidate = "Candidate";
    public const string Confirmed = "Confirmed";
    public const string Excluded = "Excluded";
}

public static class ComplianceOperationsSoftwareGovernanceStatuses
{
    public const string ReviewRequired = "ReviewRequired";
    public const string Authorized = "Authorized";
    public const string Unauthorized = "Unauthorized";
    public const string Exception = "Exception";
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