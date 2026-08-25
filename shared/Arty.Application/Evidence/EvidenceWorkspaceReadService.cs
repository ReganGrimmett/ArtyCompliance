using Arty.Application.Evidence.Authorization;
using Arty.Application.Evidence.Contracts;


namespace Arty.Application.Evidence;


public sealed class EvidenceWorkspaceReadService :
    IEvidenceWorkspaceReadService
{

    private readonly IEvidenceAccessGuard _accessGuard;



    public EvidenceWorkspaceReadService(
        IEvidenceAccessGuard accessGuard)
    {
        _accessGuard = accessGuard;
    }



    public Task<EvidenceWorkspaceReadModel> GetAsync(
        GetEvidenceWorkspaceRequest request,
        CancellationToken cancellationToken)
    {

        var context =
            new EvidenceAccessContext
            {

                ActorOrganizationId =
                    request.ActorOrganizationId,


                TargetOrganizationId =
                    request.TargetOrganizationId,


                IsProviderAccess =
                    request.IsProviderAccess,


                CanViewOrganizationEvidence =
                    true,


                CanViewProviderOwnedDefinitions =
                    request.IsProviderAccess

            };


        _accessGuard.Validate(
            context);



        var model =
            new EvidenceWorkspaceReadModel
            {

                OrganizationId =
                    request.TargetOrganizationId,


                TotalEvidenceItems =
                    0,


                ApprovedEvidenceItems =
                    0,


                PendingReviewItems =
                    0,


                MissingEvidenceItems =
                    0,


                EvidenceHealthPercent =
                    0,


                GeneratedAtUtc =
                    DateTime.UtcNow

            };


        return Task.FromResult(model);

    }

}
