namespace Arty.Application.Queries;

public sealed record QueryFilter(
    string Field,
    string Operator,
    string? Value);
