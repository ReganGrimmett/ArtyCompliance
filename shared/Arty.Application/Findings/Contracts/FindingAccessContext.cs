namespace Arty.Application.Findings.Contracts;


public sealed record FindingAccessContext
{

    public required Guid ActorOrganizationId { get; init; }


    public required Guid TargetOrganizationId { get; init; }


    public bool IsProviderAccess { get; init; }


    public bool CanViewProviderInternalNotes { get; init; }


    public bool CanViewOrganizationRemediationData { get; init; }

}
