using Arty.Api.Data.Tenant.Closure;
using Arty.Api.Data.Tenant.Reporting;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public static class ClosureReportingModelConfiguration
{
    public static void Configure(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentClosureSnapshot>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);

                entity.Property(
                    x => x.Outcome)
                    .HasMaxLength(100);

                entity.Property(
                    x => x.SnapshotHash)
                    .HasMaxLength(256);

                entity.HasIndex(
                    x => x.AssessmentId);
            });

        modelBuilder.Entity<AssessmentPortfolioReadModel>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                    x => x.OrganizationId);
            });

        modelBuilder.Entity<EvidenceHealthReadModel>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);

                entity.HasIndex(
                    x => x.OrganizationId);
            });
    }
}
