using Arty.Application.Organizations.Contracts;

namespace Arty.Application.Organizations;

public sealed class OrganizationWorkspaceReadService :
    IOrganizationWorkspaceReadService
{
    public Task<OrganizationWorkspaceReadModel> GetAsync(
        GetOrganizationWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        var model =
            new OrganizationWorkspaceReadModel
            {
                OrganizationId =
                    request.TargetOrganizationId,

                OrganizationName =
                    "Organization",

                ActiveAssessments = 0,

                ReadinessPercent = 0,

                OpenFindings = 0,

                EvidenceItems = 0,

                GeneratedAtUtc =
                    DateTime.UtcNow
            };


        return Task.FromResult(model);
    }
}
