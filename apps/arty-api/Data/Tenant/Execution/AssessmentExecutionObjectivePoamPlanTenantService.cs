using Arty.Api.Data.Tenant.Poam;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class
    AssessmentExecutionTenantService
{
    public async Task<
        IReadOnlyList<
            AssessmentObjectivePoamPlanOptionResult>>
        GetObjectivePoamPlanOptionsAsync(
            TenantDbContext db,
            Guid organizationId,
            Guid assessmentId,
            Guid assessmentNodeId,
            CancellationToken cancellationToken =
                default)
    {
        var current =
            await RequireObjectiveContextAsync(
                organizationId,
                assessmentId,
                cancellationToken);

        RequireObjectivePermission(
            current,
            ArtyPermissions
                .AssessmentObjective
                .View);

        RequireObjectivePermission(
            current,
            ArtyPermissions.Poam.View);

        var context =
            await LoadObjectiveContextAsync(
                db,
                assessmentId,
                assessmentNodeId,
                cancellationToken);

        RequireOperationalObjectiveNode(
            context.Node);

        return await db
            .Set<AssessmentPoamPlan>()
            .AsNoTracking()
            .Where(
                plan =>
                    plan.AssessmentId ==
                        assessmentId &&
                    !plan.IsArchived)
            .OrderBy(
                plan =>
                    plan.PlanKey)
            .ThenBy(
                plan =>
                    plan.Title)
            .Select(
                plan =>
                    new
                        AssessmentObjectivePoamPlanOptionResult(
                            plan.Id,
                            plan.PlanKey,
                            plan.Title,
                            plan.Status,
                            plan.ConcurrencyToken))
            .ToArrayAsync(
                cancellationToken);
    }
}