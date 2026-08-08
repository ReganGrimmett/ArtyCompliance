using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Arty.Api.Data.Tenant;

public class TenantDbContextFactory
    : IDesignTimeDbContextFactory<TenantDbContext>
{
    public TenantDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder =
            new DbContextOptionsBuilder<TenantDbContext>();

        optionsBuilder.UseNpgsql(
            "Host=localhost;Port=5432;Database=arty_tenant_migrations;Username=artyadmin;Password=ArtyDevPassword123!");

        return new TenantDbContext(optionsBuilder.Options);
    }
}