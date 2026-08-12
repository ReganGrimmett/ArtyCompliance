using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Arty.Api.Data.Tenant;

public sealed class TenantDbContextFactory
    : IDesignTimeDbContextFactory<TenantDbContext>
{
    public TenantDbContext CreateDbContext(
        string[] args)
    {
        /*
         * Scaffolding does not connect to the
         * database. The environment override is
         * available for commands that do require
         * a live design-time connection.
         */
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ARTY_TENANT_DESIGNTIME_CONNECTION")
            ??
            "Host=localhost;Database=arty_design_time;Username=arty_design_time";

        var options =
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseNpgsql(connectionString)
                .Options;

        return new TenantDbContext(options);
    }
}