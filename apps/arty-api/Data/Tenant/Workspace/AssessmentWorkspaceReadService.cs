using Arty.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Workspace;

public sealed class AssessmentWorkspaceReadService
{
    private readonly TenantDbContextResolver _resolver;

    public AssessmentWorkspaceReadService(
        TenantDbContextResolver resolver)
    {
        _resolver = resolver;
    }

    public async Task<AssessmentWorkspaceReadModel?>
        GetAsync(
            Guid organizationId,
            Guid assessmentId,
            CancellationToken cancellationToken = default)
    {
        await using var db =
            await _resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var assessment =
            await db.Assessments
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>                        x.Id == assessmentId,
                    cancellationToken);

        if (assessment is null)
        {
            return null;
        }

        return new AssessmentWorkspaceReadModel
        {
            AssessmentId =
                assessment.Id,

            LifecycleStatus =
                assessment.Status,

            UpdatedAtUtc =
                DateTime.UtcNow
        };
    }
}





