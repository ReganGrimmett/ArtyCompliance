namespace Arty.Application.Tags;

public sealed record TagDto(
    Guid Id,
    string Name,
    string? Description,
    string? Color,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed record CreateTagRequest(
    string Name,
    string? Description,
    string? Color);

public sealed record AssignTagRequest(
    Guid TagId,
    string EntityType,
    Guid EntityId);
