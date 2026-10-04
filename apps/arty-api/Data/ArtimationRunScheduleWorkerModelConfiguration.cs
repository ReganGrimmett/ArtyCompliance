using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

internal static class ArtimationRunScheduleWorkerModelConfiguration
{
    internal static void Configure(ModelBuilder builder) => builder.Entity<ArtimationRunScheduleWorkerCheckpoint>(entity =>
    {
        entity.ToTable("artimation_run_schedule_worker_checkpoint",table =>
        {
            table.HasCheckConstraint("CK_artimation_schedule_worker_partition","\"PartitionKey\" = 'default'");
            table.HasCheckConstraint("CK_artimation_schedule_worker_claim","(\"ClaimId\" IS NULL) = (\"ClaimExpiresAtUtc\" IS NULL)");
            table.HasCheckConstraint("CK_artimation_schedule_worker_code","\"LastFailureCode\" IS NULL OR \"LastFailureCode\" IN ('TenantUnavailable','WorkerUnavailable')");
        });
        entity.HasKey(value=>value.PartitionKey); entity.Property(value=>value.PartitionKey).HasMaxLength(32);
        entity.Property(value=>value.LastFailureCode).HasMaxLength(32);
        entity.Property(value=>value.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
    });
}