namespace Arty.Application.Auditing;

public sealed record SecurityAuditWriteRequest(
    string EventType,
    string Outcome,
    string? UserId = null,
    Guid? TargetOrganizationId = null,
    Guid? ActorOrganizationId = null,
    string? AccessPath = null,
    string? Designation = null,
    Guid? AccessGrantId = null,
    string? Permission = null,
    string? Reason = null);
