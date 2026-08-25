namespace Arty.Application.Findings.Contracts;


public sealed record RemediationAgingReadModel
{

    public required Guid OrganizationId { get; init; }


    public int DueWithinThirtyDays { get; init; }


    public int OverdueThirtyDays { get; init; }


    public int OverdueSixtyDays { get; init; }


    public int OverdueNinetyDays { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
