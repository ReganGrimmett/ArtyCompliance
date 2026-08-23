namespace Arty.Api.Data.Audit;

public sealed record AuditHistoryItem(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string Action,
    Guid? UserId,
    DateTime OccurredAtUtc,
    string? Details);
