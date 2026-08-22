using Arty.Api.Data.Tenant.Documents;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ManagedDocumentEditLease>
        ManagedDocumentEditLeases =>
            Set<ManagedDocumentEditLease>();

    public DbSet<ManagedDocumentContentRevision>
        ManagedDocumentContentRevisions =>
            Set<ManagedDocumentContentRevision>();
}