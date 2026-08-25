namespace Arty.Application.Findings.Contracts;


public sealed record PoamWorkspaceReadModel
{

    public required Guid OrganizationId { get; init; }

    public int ActiveItems { get; init; }

    public int DueSoonItems { get; init; }

    public int OverdueItems { get; init; }

    public required DateTime GeneratedAtUtc { get; init; }

}
