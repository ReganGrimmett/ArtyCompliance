using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings;


public sealed class FindingWorkspaceReadService :
    IFindingWorkspaceReadService
{

    public Task<FindingWorkspaceReadModel> GetAsync(
        GetFindingWorkspaceRequest request,
        CancellationToken cancellationToken)
    {

        return Task.FromResult(
            new FindingWorkspaceReadModel
            {

                OrganizationId =
                    request.TargetOrganizationId,

                TotalFindings = 0,

                OpenFindings = 0,

                CriticalFindings = 0,

                HighRiskFindings = 0,

                OverdueRemediations = 0,

                AcceptedRiskItems = 0,

                GeneratedAtUtc =
                    DateTime.UtcNow

            });

    }

}
