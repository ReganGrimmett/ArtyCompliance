using Arty.Domain.Security;

namespace Arty.Application.Security;

public sealed record ActiveSecurityContext(
    Guid UserId,
    Guid TargetOrganizationId,
    Guid? ActorOrganizationId,
    Guid? AssessmentId,
    AccessPath AccessPath,
    AccessDesignation? Designation,
    Guid? AccessGrantId,
    IReadOnlySet<string> Permissions)
{
    public bool HasPermission(string permission) =>
        Permissions.Contains(permission);
}
