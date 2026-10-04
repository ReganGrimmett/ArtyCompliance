using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data;

internal static class ArtimationRunBatchModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<ArtimationRunBatch>(e =>
        {
            e.ToTable("artimation_run_batches", t =>
            {
                t.HasCheckConstraint("CK_artimation_run_batches_bounds", "\"ItemCount\" BETWEEN 1 AND 100 AND \"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"RequestFingerprint\" ~ '^[0-9a-f]{64}$'");
                t.HasCheckConstraint("CK_artimation_run_batches_time", "\"CancelledAtUtc\" IS NULL OR \"CancelledAtUtc\" >= \"CreatedAtUtc\"");
            });
            e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedNever();
            e.HasAlternateKey(x => new { x.OwnerOrganizationId, x.Id });
            e.Property(x => x.Key).HasMaxLength(128).IsRequired();
            e.Property(x => x.Fingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(x => x.RequestFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
            e.HasIndex(x => new { x.OwnerOrganizationId, x.Key }).IsUnique();
            e.HasOne<Organization>().WithMany().HasForeignKey(x => x.OwnerOrganizationId).OnDelete(DeleteBehavior.Restrict);
            foreach(var p in e.Metadata.GetProperties().Where(p => !p.IsPrimaryKey() && p.Name is not (nameof(ArtimationRunBatch.CancelledAtUtc) or nameof(ArtimationRunBatch.ConcurrencyToken))))
                p.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        builder.Entity<ArtimationRunBatchItem>(e =>
        {
            e.ToTable("artimation_run_batch_items", t =>
            {
                t.HasCheckConstraint("CK_artimation_run_batch_items_bounds", "\"Ordinal\" BETWEEN 0 AND 99 AND \"Fingerprint\" ~ '^[0-9a-f]{64}$'");
                t.HasCheckConstraint("CK_artimation_run_batch_items_outcome", "(\"Outcome\" = 'Queued' AND \"AdmissionId\" IS NOT NULL AND \"JobId\" IS NOT NULL AND \"ExecutionBindingId\" IS NOT NULL) OR (\"Outcome\" IN ('Pending','Blocked','Uncertain') AND \"AdmissionId\" IS NULL AND \"JobId\" IS NULL AND \"ExecutionBindingId\" IS NULL)");
            });
            e.HasKey(x => x.Id); e.Property(x => x.Id).ValueGeneratedNever();
            e.Property(x => x.Fingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(x => x.AccessPath).HasMaxLength(50).IsRequired(); e.Property(x => x.Designation).HasMaxLength(50);
            e.Property(x => x.Outcome).HasMaxLength(20).IsRequired(); e.Property(x => x.DiagnosticCode).HasMaxLength(40).IsRequired();
            e.Property(x => x.ConcurrencyToken).IsConcurrencyToken();
            e.HasIndex(x => new { x.BatchId, x.Ordinal }).IsUnique();
            e.HasIndex(x => new { x.BatchId, x.TargetOrganizationId }).IsUnique();
            e.HasIndex(x => new { x.Outcome, x.NextAttemptAtUtc, x.LastAttemptAtUtc, x.Id });
            e.HasOne<ArtimationRunBatch>().WithMany().HasForeignKey(x => new { x.OwnerOrganizationId, x.BatchId })
                .HasPrincipalKey(x => new { x.OwnerOrganizationId, x.Id }).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Organization>().WithMany().HasForeignKey(x => x.TargetOrganizationId).OnDelete(DeleteBehavior.Restrict);
            var mutable = new[] { "Outcome", "DiagnosticCode", "LastAttemptAtUtc", "NextAttemptAtUtc", "AdmissionId", "JobId", "ExecutionBindingId", "ConcurrencyToken" };
            foreach(var p in e.Metadata.GetProperties().Where(p => !p.IsPrimaryKey() && !mutable.Contains(p.Name)))
                p.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}

public partial class ArtyDbContext
{
    public DbSet<ArtimationRunBatch> ArtimationRunBatches => Set<ArtimationRunBatch>();
    public DbSet<ArtimationRunBatchItem> ArtimationRunBatchItems => Set<ArtimationRunBatchItem>();
    private void EnforceArtimationRunBatchHistory()
    {
        if(ChangeTracker.Entries<ArtimationRunBatch>().Any(e => e.State == EntityState.Deleted) ||
            ChangeTracker.Entries<ArtimationRunBatchItem>().Any(e => e.State == EntityState.Deleted))
            throw new InvalidOperationException("Batch manifests and child history cannot be deleted.");
        foreach(var e in ChangeTracker.Entries<ArtimationRunBatch>().Where(e => e.State == EntityState.Modified))
            if(e.OriginalValues.GetValue<DateTime?>(nameof(ArtimationRunBatch.CancelledAtUtc)).HasValue &&
                e.Property(x => x.CancelledAtUtc).IsModified)
                throw new InvalidOperationException("Batch cancellation cannot be cleared or rewritten.");
        foreach(var e in ChangeTracker.Entries<ArtimationRunBatchItem>().Where(e => e.State == EntityState.Modified))
            if(e.OriginalValues.GetValue<string>(nameof(ArtimationRunBatchItem.Outcome)) == "Queued" &&
                (e.Property(x => x.Outcome).IsModified || e.Property(x => x.AdmissionId).IsModified ||
                 e.Property(x => x.JobId).IsModified || e.Property(x => x.ExecutionBindingId).IsModified))
                throw new InvalidOperationException("Verified child outcome cannot be rewritten.");
    }
}
