using Arty.Api.Services;
namespace Arty.Api.Data.Tenant.Reporting;

public sealed class AssessmentReportingProjectionService
{
    private readonly TenantDbContextResolver _resolver;

    public AssessmentReportingProjectionService(
        TenantDbContextResolver resolver)
    {
        _resolver = resolver;
    }

    public Task RefreshAsync(
        Guid organizationId,
        CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}


