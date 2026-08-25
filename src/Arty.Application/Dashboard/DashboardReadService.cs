using Arty.Application.Dashboard.Authorization;
using Arty.Application.Dashboard.Contracts;

namespace Arty.Application.Dashboard;

public sealed class DashboardReadService :
    IDashboardReadService
{
    private readonly IDashboardAccessGuard _accessGuard;


    public DashboardReadService(
        IDashboardAccessGuard accessGuard)
    {
        _accessGuard = accessGuard;
    }


    public Task<DashboardReadModel> GetDashboardAsync(
        GetDashboardRequest request,
        CancellationToken cancellationToken)
    {
        _accessGuard.Validate(
            request.SecurityContext);


        var model =
            new DashboardReadModel
            {
                OrganizationId =
                    request.SecurityContext
                        .TargetOrganizationId,

                ActiveAssessments = 0,

                ReadinessPercent = 0,

                EvidenceHealthPercent = 0,

                OpenFindings = 0,

                GeneratedAtUtc =
                    DateTime.UtcNow
            };


        return Task.FromResult(model);
    }
}
