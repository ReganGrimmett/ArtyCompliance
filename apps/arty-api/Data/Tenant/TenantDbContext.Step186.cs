using Arty.Api.Data.Tenant.OperatingCalendar.ExternalSync;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<CalendarExternalSynchronization> CalendarExternalSynchronizations
        => Set<CalendarExternalSynchronization>();

    public DbSet<CalendarSynchronizationHistory> CalendarSynchronizationHistory
        => Set<CalendarSynchronizationHistory>();
}