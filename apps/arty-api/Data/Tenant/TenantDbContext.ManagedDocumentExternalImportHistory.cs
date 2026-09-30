using Arty.Api.Data.Tenant.Integrations;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void
        EnforceManagedDocumentExternalImportHistoryInvariants()
    {
        if (
            ChangeTracker
                .Entries<
                    ManagedDocumentExternalImport>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Completed external document-import lineage is immutable and cannot be modified or deleted.");
        }
    }
}