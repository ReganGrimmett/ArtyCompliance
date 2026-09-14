using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.ComplianceOperations;

namespace Arty.Application.ComplianceOperations;

/// <summary>Logical ownership, never a caller-supplied physical database selector.</summary>
public sealed record ComplianceOperationsTarget(string Kind, Guid Id)
{
    public const string Organization = "Organization";
    public const string ProviderSelf = "ProviderSelf";

    public bool IsValid => Id != Guid.Empty &&
        Kind is Organization or ProviderSelf;
}

public static class ComplianceOperationsTargetPolicy
{
    public static bool Matches(
        ActiveSecurityContext? current,
        ComplianceOperationsTarget target)
    {
        if (current is null || !target.IsValid || current.UserId == Guid.Empty ||
            current.TargetOrganizationId != target.Id || current.AssessmentId.HasValue)
            return false;

        return current.AccessPath switch
        {
            AccessPath.DirectMember =>
                current.ActorOrganizationId == target.Id &&
                !current.AccessGrantId.HasValue && !current.Designation.HasValue,
            AccessPath.ProviderDelegated =>
                target.Kind == ComplianceOperationsTarget.Organization &&
                (!current.Designation.HasValue || Enum.IsDefined(current.Designation.Value)) &&
                current.ActorOrganizationId.HasValue &&
                current.ActorOrganizationId.Value != Guid.Empty &&
                current.ActorOrganizationId != target.Id &&
                current.AccessGrantId.HasValue &&
                current.AccessGrantId.Value != Guid.Empty,
            _ => false
        };
    }

    public static bool CanOperate(
        ActiveSecurityContext? current,
        ComplianceOperationsTarget target,
        IEnumerable<string>? livePermissions,
        string permission) =>
        CanUse(current, target, livePermissions) &&
        ComplianceOperationsPermissionCatalog.IsGranted(livePermissions, permission) &&
        (permission != P.Workspace.ViewPortfolio ||
            target.Kind == ComplianceOperationsTarget.ProviderSelf);

    public static bool CanUse(
        ActiveSecurityContext? current,
        ComplianceOperationsTarget target,
        IEnumerable<string>? livePermissions)
    {
        if (!Matches(current, target) ||
            !ComplianceOperationsPermissionCatalog.IsGranted(livePermissions, P.Workspace.View))
            return false;

        return target.Kind != ComplianceOperationsTarget.ProviderSelf ||
            ComplianceOperationsPermissionCatalog.IsGranted(
                livePermissions, P.Workspace.ViewProviderSelf);
    }
}
