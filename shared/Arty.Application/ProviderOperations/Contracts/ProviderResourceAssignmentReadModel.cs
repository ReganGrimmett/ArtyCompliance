namespace Arty.Application.ProviderOperations.Contracts;


public sealed record ProviderResourceAssignmentReadModel
{

    public required Guid AssignmentId { get; init; }


    public required Guid ProviderOrganizationId { get; init; }


    public required Guid ResourceId { get; init; }


    public required Guid AssessmentId { get; init; }


    public required string AssignmentRole { get; init; }


    public required string Status { get; init; }


    public required DateTime CreatedAtUtc { get; init; }

}
