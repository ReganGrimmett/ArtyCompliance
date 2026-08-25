namespace Arty.Application.Findings.Contracts;


public sealed record PoamMilestoneReadModel
{

    public required Guid MilestoneId { get; init; }


    public required Guid PoamId { get; init; }


    public required string Name { get; init; }


    public DateTime? DueDate { get; init; }


    public bool Completed { get; init; }

}
