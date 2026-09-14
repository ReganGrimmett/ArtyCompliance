using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Data.Tenant.WorkManagement;
using Arty.Application.WorkManagement;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public sealed partial class AssessmentExecutionTenantService
{
    private sealed record ExecutionWorkItemCounts(int TotalCount, int OpenCount);

    private static async Task<Dictionary<Guid, ExecutionWorkItemCounts>>
        LoadExecutionWorkItemCountsAsync(
            TenantDbContext db,
            Guid assessmentId,
            CancellationToken cancellationToken)
    {
        // Both the work item and the pinned target node must belong to this Assessment.
        // A revoked, archived, orphaned or cross-Assessment link cannot contribute.
        var rows = await (
            from link in db.Set<AssessmentWorkItemLink>().AsNoTracking()
            join item in db.Set<AssessmentWorkItem>().AsNoTracking()
                on link.WorkItemId equals item.Id
            join node in db.Set<AssessmentFrameworkNode>().AsNoTracking()
                on link.TargetId equals node.Id
            where item.AssessmentId == assessmentId
                && node.AssessmentId == assessmentId
                && link.LinkType == WorkItemLinkTypes.AssessmentNode
                && !link.IsRevoked
                && !item.IsArchived
            select new
            {
                NodeId = node.Id,
                WorkItemId = item.Id,
                item.CompletedAtUtc
            })
            .Distinct()
            .ToArrayAsync(cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();
        return rows
            .GroupBy(row => row.NodeId)
            .ToDictionary(
                group => group.Key,
                group => new ExecutionWorkItemCounts(
                    group.Select(row => row.WorkItemId).Distinct().Count(),
                    // The same persisted predicate used by the Assessment workspace.
                    // Status labels, due dates and assignment state are not lifecycle authority.
                    group.Where(row => row.CompletedAtUtc == null)
                        .Select(row => row.WorkItemId).Distinct().Count()));
    }
}
