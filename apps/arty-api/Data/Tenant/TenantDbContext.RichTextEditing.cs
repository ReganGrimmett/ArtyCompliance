using Arty.Api.Data.Tenant.RichText;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<GovernedRichTextEditLease>
        GovernedRichTextEditLeases =>
            Set<GovernedRichTextEditLease>();

    public DbSet<
        GovernedRichTextEditLeaseAuditEvent>
        GovernedRichTextEditLeaseAuditEvents =>
            Set<
                GovernedRichTextEditLeaseAuditEvent>();
}
