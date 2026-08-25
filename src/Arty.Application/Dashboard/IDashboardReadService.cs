using Arty.Application.Dashboard.Contracts;

namespace Arty.Application.Dashboard;

public interface IDashboardReadService
{
    Task<DashboardReadModel> GetDashboardAsync(
        GetDashboardRequest request,
        CancellationToken cancellationToken);
}
