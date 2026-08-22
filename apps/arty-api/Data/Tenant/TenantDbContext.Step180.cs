using Arty.Api.Data.Tenant.Productivity;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<TenantSavedView>
        TenantSavedViews =>
        Set<TenantSavedView>();

    public DbSet<TenantPinnedItem>
        TenantPinnedItems =>
        Set<TenantPinnedItem>();

    public DbSet<TenantRecentItem>
        TenantRecentItems =>
        Set<TenantRecentItem>();

    public DbSet<TenantNotification>
        TenantNotifications =>
        Set<TenantNotification>();

    public DbSet<TenantReportExport>
        TenantReportExports =>
        Set<TenantReportExport>();

    public DbSet<
        Arty.Api.Data.Tenant.Integrations.SharePoint.ManagedDocumentExternalImport>
        ManagedDocumentExternalImports =>
            Set<
                Arty.Api.Data.Tenant.Integrations.SharePoint.ManagedDocumentExternalImport>();
}