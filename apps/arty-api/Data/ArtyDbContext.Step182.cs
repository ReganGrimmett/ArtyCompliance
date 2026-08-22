using Arty.Api.Data.Deployment;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public partial class ArtyDbContext
{
    public DbSet<OrganizationStorageBinding>
        OrganizationStorageBindings =>
            Set<OrganizationStorageBinding>();

    public DbSet<OrganizationStorageBindingEvent>
        OrganizationStorageBindingEvents =>
            Set<OrganizationStorageBindingEvent>();

    private void EnforceStep182ImmutableHistory()
    {
        if (
            ChangeTracker
                .Entries<
                    OrganizationStorageBindingEvent>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Organization storage-binding history is immutable.");
        }
    }
}