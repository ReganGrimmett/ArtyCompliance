namespace Arty.Api.Services.Administration;

public sealed record ApplicationUserDirectoryTarget(string Kind, Guid Id);

public sealed class ApplicationUserDirectoryQuery
{
    public string? Search { get; init; }
    public string? Status { get; init; }
    public string? Sort { get; init; }
    public string? Direction { get; init; }
    public Guid? RoleId { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}

public sealed record ApplicationUserDirectoryItem(
    string UserId,
    string DisplayName,
    string? Email,
    bool HasActiveAccess,
    string? PrimaryRoleName,
    int ActiveAssignmentCount,
    bool HasDirectMembership);

public sealed record ApplicationUserDirectoryResult(
    string TargetKind,
    Guid TargetId,
    string TargetName,
    DateTime ReadAtUtc,
    int Page,
    int PageSize,
    int TotalCount,
    IReadOnlyList<ApplicationUserDirectoryItem> Items);

public sealed record ApplicationUserAccessAssignment(
    Guid AssignmentId,
    string AccessPath,
    string RoleName,
    Guid RoleId,
    string? ActorOrganizationName,
    Guid? AssessmentId,
    string? Designation,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? EffectiveFromUtc,
    DateTime? ExpiresAtUtc,
    DateTime? RevokedAtUtc,
    IReadOnlyList<ApplicationUserPermissionGrant> RolePermissions);

public sealed record ApplicationUserPermissionGrant(string Key, string DisplayName);

public sealed record ApplicationUserAuthenticationLink(
    string Provider,
    string AuthorityOrganizationName,
    bool AuthorityEnabled,
    DateTime LinkedAtUtc);

public sealed record ApplicationUserDirectoryDetail(
    string TargetKind,
    Guid TargetId,
    string TargetName,
    DateTime ReadAtUtc,
    string UserId,
    string DisplayName,
    string? Email,
    bool AccountActive,
    bool HasActiveAccess,
    DateTime CreatedAtUtc,
    int AssignmentCount,
    bool AssignmentsTruncated,
    IReadOnlyList<ApplicationUserAccessAssignment> Assignments,
    IReadOnlyList<ApplicationUserAuthenticationLink> AuthenticationLinks);

public sealed record ApplicationPrincipalOption(
    string Kind,
    string Id,
    string DisplayName,
    string? Detail);

public sealed record ApplicationPrincipalOptions(
    string TargetKind,
    Guid TargetId,
    string Kind,
    IReadOnlyList<ApplicationPrincipalOption> Items);

public sealed class ApplicationUserDirectoryException(
    int statusCode, string code, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}
