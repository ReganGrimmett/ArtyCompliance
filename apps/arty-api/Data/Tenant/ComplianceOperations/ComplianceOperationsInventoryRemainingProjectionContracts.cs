using Arty.Application.ComplianceOperations;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public sealed class ComplianceGroupMembershipObservationPayload
{
    public string GroupSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string GroupSourceObjectId { get; set; } =
        string.Empty;

    public string MemberKind { get; set; } =
        ComplianceOperationsPrincipalKinds.User;

    public string MemberSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string MemberSourceObjectId { get; set; } =
        string.Empty;

    public string MembershipType { get; set; } =
        "Unknown";

    public string? SourceRelationshipId { get; set; }

    public DateTime? AddedAtSourceUtc { get; set; }
}

public sealed class ComplianceGroupOwnerObservationPayload
{
    public string GroupSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string GroupSourceObjectId { get; set; } =
        string.Empty;

    public string UserSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string UserSourceObjectId { get; set; } =
        string.Empty;

    public string? SourceRelationshipId { get; set; }
}

public sealed class CompliancePrivilegedAssignmentObservationPayload
{
    public string UserSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string UserSourceObjectId { get; set; } =
        string.Empty;

    public string GroupSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string? GroupSourceObjectId { get; set; }

    public string? SourceAssignmentId { get; set; }

    public string RoleStableKey { get; set; } =
        string.Empty;

    public string? RoleDisplayName { get; set; }

    public string AssignmentState { get; set; } =
        ComplianceOperationsPrivilegedAssignmentStates.Active;

    public string AssignmentPath { get; set; } =
        ComplianceOperationsPrivilegedAssignmentPaths.Direct;

    public string? ScopeType { get; set; }
    public string? ScopeObjectId { get; set; }
    public string? ScopeDisplayName { get; set; }

    public bool IsPimAssignment { get; set; }

    public DateTime? AssignmentDateUtc { get; set; }
    public DateTime? ExpirationUtc { get; set; }
}

public sealed class ComplianceSoftwareProductObservationPayload
{
    public string NormalizedKey { get; set; } =
        string.Empty;

    public string DisplayName { get; set; } =
        string.Empty;

    public string? Publisher { get; set; }
}

public sealed class ComplianceSoftwareVersionObservationPayload
{
    public string ProductNormalizedKey { get; set; } =
        string.Empty;

    public string ProductDisplayName { get; set; } =
        string.Empty;

    public string? Publisher { get; set; }

    public string NormalizedVersion { get; set; } =
        string.Empty;

    public string DisplayVersion { get; set; } =
        string.Empty;
}

public sealed class ComplianceSoftwareInstallationObservationPayload
{
    public string? SourceInstallationKey { get; set; }

    public List<ComplianceDeviceIdentifierObservationPayload>
        DeviceIdentifiers { get; set; } = [];

    public string ProductNormalizedKey { get; set; } =
        string.Empty;

    public string ProductDisplayName { get; set; } =
        string.Empty;

    public string? Publisher { get; set; }

    public string? NormalizedVersion { get; set; }
    public string? DisplayVersion { get; set; }
}

public sealed class ComplianceSharePointAccessObservationPayload
{
    public string PrincipalKind { get; set; } =
        ComplianceOperationsPrincipalKinds.User;

    public string PrincipalSourceKey { get; set; } =
        ComplianceOperationsSourceKeys.Entra;

    public string PrincipalSourceObjectId { get; set; } =
        string.Empty;

    public string? SourceRelationshipId { get; set; }

    public string ResourceKind { get; set; } =
        ComplianceOperationsSharePointResourceKinds.Site;

    public string SourceResourceId { get; set; } =
        string.Empty;

    public string? ResourceDisplayName { get; set; }

    public string PermissionSummaryJson { get; set; } =
        "{}";
}