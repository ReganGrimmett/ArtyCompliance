namespace Arty.Application.ProviderOperations.Contracts;


public sealed record CreateProviderAssignmentRequest
{

    public required Guid ProviderOrganizationId { get; init; }


    public required Guid ResourceId { get; init; }


    public required Guid AssessmentId { get; init; }


    public required string AssignmentRole { get; init; }

}
