namespace Arty.Application.Calendar.Contracts;


public sealed record AssessmentTimelineEventReadModel
{

    public required Guid AssessmentId { get; init; }


    public required Guid OrganizationId { get; init; }


    public required string MilestoneType { get; init; }


    public required string Title { get; init; }


    public required DateTime ScheduledDateUtc { get; init; }


    public required string Status { get; init; }

}
