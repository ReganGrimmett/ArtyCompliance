namespace Arty.Application.Evidence.Contracts;


public sealed record EvidenceAccessContext
{

    public required Guid ActorOrganizationId { get; init; }


    public required Guid TargetOrganizationId { get; init; }


    public bool IsProviderAccess { get; init; }


    public bool CanViewProviderOwnedDefinitions { get; init; }


    public bool CanViewOrganizationEvidence { get; init; }

}
