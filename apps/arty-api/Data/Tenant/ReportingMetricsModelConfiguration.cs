using Arty.Api.Data.Tenant.Reporting;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public static class ReportingMetricsModelConfiguration
{
    public static void Configure(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProviderMetricsReadModel>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);
            });


        modelBuilder.Entity<OrganizationMetricsReadModel>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);

                entity.HasIndex(
                    x =>
                        x.OrganizationId);
            });
    }
}
