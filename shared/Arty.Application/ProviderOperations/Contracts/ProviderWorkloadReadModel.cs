namespace Arty.Application.ProviderOperations.Contracts;


public sealed record ProviderWorkloadReadModel
{

    public required Guid ProviderOrganizationId { get; init; }


    public int AssignedAssessments { get; init; }


    public int UnassignedAssessments { get; init; }


    public int AvailableResources { get; init; }


    public decimal UtilizationPercent { get; init; }


    public required DateTime GeneratedAtUtc { get; init; }

}
