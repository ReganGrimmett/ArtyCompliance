using Arty.Application.Evidence.Authorization;
using Arty.Application.Evidence.Contracts;

namespace Arty.Application.Evidence;

public sealed class EvidenceWorkspaceReadService :
    IEvidenceWorkspaceReadService
{
    private readonly IEvidenceAccessGuard _accessGuard;
    private readonly IEvidenceWorkspaceProjectionReader
        _projectionReader;

    public EvidenceWorkspaceReadService(
        IEvidenceAccessGuard accessGuard,
        IEvidenceWorkspaceProjectionReader projectionReader)
    {
        _accessGuard =
            accessGuard ??
            throw new ArgumentNullException(
                nameof(accessGuard));

        _projectionReader =
            projectionReader ??
            throw new ArgumentNullException(
                nameof(projectionReader));
    }

    public async Task<EvidenceWorkspaceReadModel> GetAsync(
        GetEvidenceWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            request);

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
            await _projectionReader.ReadAsync(
                request.TargetOrganizationId,
                cancellationToken);

        if (
            model.OrganizationId !=
                request.TargetOrganizationId
        )
        {
            throw new InvalidOperationException(
                "Evidence workspace projection returned data outside the requested target Organization boundary.");
        }

        return model;
    }
}