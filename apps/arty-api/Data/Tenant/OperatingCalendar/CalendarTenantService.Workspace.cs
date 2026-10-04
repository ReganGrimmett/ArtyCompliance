using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.OperatingCalendar;

public sealed record CalendarWorkspaceEntry(Guid Id, Guid? AssessmentId, string Title, string KindKey,
    string Status, DateTime AtUtc, string TimeZoneId);
public sealed record CalendarWorkspacePage(int Skip, int Take, int Total, IReadOnlyList<CalendarWorkspaceEntry> Items);

public sealed partial class CalendarTenantService
{
    public async Task<CalendarWorkspacePage> ListWorkspaceAsync(TenantDbContext db, Guid target,
        DateTime fromUtc, DateTime toUtc, int skip = 0, int take = 25, CancellationToken token = default)
    {
        var current = await RequireContextAsync(target, token);
        if (!current.HasPermission(ArtyPermissions.Calendar.View))
            throw new CalendarTenantException(403, "Calendar access is required.");
        if (fromUtc.Kind != DateTimeKind.Utc || toUtc.Kind != DateTimeKind.Utc || toUtc <= fromUtc ||
            toUtc - fromUtc > TimeSpan.FromDays(90) || skip is < 0 or > 100000 || take is < 1 or > 100)
            throw new CalendarTenantException(400, "A bounded UTC range and page are required.");
        var query = db.Set<ComplianceCalendarItem>().AsNoTracking().Where(i => !i.IsArchived &&
            (i.DueAtUtc ?? i.StartAtUtc) >= fromUtc && (i.DueAtUtc ?? i.StartAtUtc) < toUtc);
        if (current.AssessmentId.HasValue) query = query.Where(i => i.AssessmentId == current.AssessmentId);
        if (!current.HasPermission(ArtyPermissions.Assessment.View)) query = query.Where(i => i.AssessmentId == null);
        var total = await query.CountAsync(token);
        var items = await query.OrderBy(i => i.DueAtUtc ?? i.StartAtUtc).ThenBy(i => i.Id).Skip(skip).Take(take)
            .Select(i => new CalendarWorkspaceEntry(i.Id, i.AssessmentId, i.Title, i.KindKey, i.Status,
                (i.DueAtUtc ?? i.StartAtUtc)!.Value, i.TimeZoneId)).ToArrayAsync(token);
        return new(skip, take, total, items);
    }
}
