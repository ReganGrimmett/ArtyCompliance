namespace Arty.Contracts.ComplianceOperations;

public sealed record ComplianceOperationsAccessResponse(
    string TargetKind,
    Guid TargetId,
    string TargetName,
    Guid UserId,
    Guid ActorOrganizationId,
    string ActorOrganizationName,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    IReadOnlyList<string> GrantedPermissions,
    IReadOnlyDictionary<string, IReadOnlyList<string>> PermissionRequirements,
    DateTime EvaluatedAtUtc);
