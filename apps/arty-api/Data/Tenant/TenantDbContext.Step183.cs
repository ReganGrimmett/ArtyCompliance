using Arty.Api.Data.Tenant.OperatingCalendar;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceStep183CalendarHistoryInvariants()
    {
        var invalid =
            ChangeTracker
                .Entries<CalendarSchedulingAuditEvent>()
                .FirstOrDefault(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted);

        if (invalid is not null)
        {
            throw new InvalidOperationException(
                "Calendar scheduling audit history is immutable.");
        }
    }
}