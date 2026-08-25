namespace Arty.Application.Findings.Contracts;


public sealed record PoamItemReadModel
{

    public required Guid PoamId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required Guid FindingId { get; init; }


    public required string Title { get; init; }


    public PoamLifecycleStatus Status { get; init; }


    public DateTime? TargetCompletionDate { get; init; }


    public int CompletionPercent { get; init; }


    public bool IsOverdue { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
