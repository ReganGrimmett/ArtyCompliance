using Arty.Api.Data.Tenant.Productivity;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceStep180HistoryInvariants()
    {
        EnforceManagedDocumentExternalImportHistoryInvariants();
        var invalid =
            ChangeTracker
                .Entries<TenantReportExport>()
                .FirstOrDefault(
                    x =>
                        x.State ==
                            EntityState.Modified ||
                        x.State ==
                            EntityState.Deleted);

        if (invalid is not null)
        {
            throw new InvalidOperationException(
                "Report export history is append-only and cannot be modified or deleted.");
        }
    }
}