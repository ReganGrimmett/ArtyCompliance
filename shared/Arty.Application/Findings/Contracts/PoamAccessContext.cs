namespace Arty.Application.Findings.Contracts;


public sealed record PoamAccessContext
{

    public required Guid ActorOrganizationId { get; init; }


    public required Guid TargetOrganizationId { get; init; }


    public bool IsProviderAccess { get; init; }


    public bool CanModifyRemediationPlan { get; init; }


    public bool CanApproveRiskAcceptance { get; init; }

}
