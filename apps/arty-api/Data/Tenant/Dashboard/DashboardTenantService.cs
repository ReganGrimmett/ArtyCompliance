using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Dashboard;

public sealed class DashboardTenantService
{
    private readonly DashboardQueries _queries;

    public DashboardTenantService(
        DashboardQueries queries)
    {
        _queries = queries;
    }

    public async Task<OrganizationDashboardDto>
        GetOrganizationAsync(
            TenantDbContext db,
            CancellationToken cancellationToken)
    {
        var assessments =
            _queries.Assessments(db);

        return new OrganizationDashboardDto(
            await assessments.CountAsync(
                x => !x.IsFinalized,
                cancellationToken),

            await assessments.CountAsync(
                x => x.IsFinalized,
                cancellationToken),

            await assessments
                .Select(x => (decimal?)x.ProgressPercent)
                .AverageAsync(
                    cancellationToken)
                ?? 0,

            await assessments
                .Select(x => x.ReadinessPercent)
                .AverageAsync(
                    cancellationToken)
                ?? 0,

            await _queries.Artifacts(db)
                .CountAsync(
                    cancellationToken),

            await _queries.Artifacts(db)
                .CountAsync(
                    cancellationToken),

            0,
            0);
    }


    public async Task<AssessmentDashboardDto?>
        GetAssessmentAsync(
            TenantDbContext db,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        var assessment =
            await _queries.Assessments(db)
                .SingleOrDefaultAsync(
                    x => x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        return new AssessmentDashboardDto(
            assessment.Id,
            assessment.Name,
            assessment.WorkflowState,
            assessment.ProgressPercent,
            assessment.ReadinessPercent,
            assessment.CurrentScore,
            assessment.MaximumScore,
            assessment.IsFinalized,
            await _queries.Artifacts(db)
                .CountAsync(
                    cancellationToken),
            0,
            0,
            0);
    }
}
