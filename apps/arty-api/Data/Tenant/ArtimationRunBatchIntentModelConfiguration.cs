using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationRunBatchIntentModelConfiguration
{
    internal static void Configure(ModelBuilder builder)
    {
        builder.Entity<ArtimationRunAdmission>(e=>
        {
            e.Property(x=>x.BatchFingerprint).HasMaxLength(64).IsFixedLength();
            e.Property(x=>x.BatchItemFingerprint).HasMaxLength(64).IsFixedLength();
            e.HasIndex(x=>new{x.TargetOrganizationId,x.BatchId,x.BatchItemId}).IsUnique().HasFilter("\"BatchId\" IS NOT NULL");
            e.ToTable("artimation_run_admissions",t=>t.HasCheckConstraint("CK_artimation_run_admissions_batch",
                "(\"OperationKind\" = 'Bulk' AND \"BatchId\" IS NOT NULL AND \"BatchItemId\" IS NOT NULL AND \"BatchFingerprint\" IS NOT NULL AND \"BatchItemFingerprint\" IS NOT NULL AND \"BatchFingerprint\" ~ '^[0-9a-f]{64}$' AND \"BatchItemFingerprint\" ~ '^[0-9a-f]{64}$') OR (\"OperationKind\" <> 'Bulk' AND \"BatchId\" IS NULL AND \"BatchItemId\" IS NULL AND \"BatchFingerprint\" IS NULL AND \"BatchItemFingerprint\" IS NULL)"));
            foreach(var p in e.Metadata.GetProperties().Where(x=>x.Name.StartsWith("Batch",StringComparison.Ordinal))) p.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        builder.Entity<ArtimationRunBatchIntent>(e=>
        {
            e.ToTable("artimation_run_batch_intents",t=>t.HasCheckConstraint("CK_artimation_run_batch_intents_hashes",
                "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"RequestFingerprint\" ~ '^[0-9a-f]{64}$' AND \"BatchFingerprint\" IS NOT NULL AND \"BatchItemFingerprint\" IS NOT NULL AND \"BatchFingerprint\" ~ '^[0-9a-f]{64}$' AND \"BatchItemFingerprint\" ~ '^[0-9a-f]{64}$'"));
            e.HasKey(x=>x.Id); e.Property(x=>x.Id).ValueGeneratedNever();
            foreach(var name in new[]{"Fingerprint","RequestFingerprint","BatchFingerprint","BatchItemFingerprint"}) e.Property<string>(name).HasMaxLength(64).IsFixedLength().IsRequired();
            e.HasIndex(x=>new{x.TargetOrganizationId,x.BatchId,x.BatchItemId}).IsUnique();
            e.HasIndex(x=>x.AdmissionId).IsUnique();
            e.HasOne<ArtimationRunAdmission>().WithMany().HasForeignKey(x=>new{x.TargetOrganizationId,x.AdmissionId,x.ExecutionBindingId,x.JobId})
                .HasPrincipalKey(x=>new{x.TargetOrganizationId,x.Id,x.ExecutionBindingId,x.JobId}).OnDelete(DeleteBehavior.Restrict);
            foreach(var p in e.Metadata.GetProperties().Where(x=>!x.IsPrimaryKey())) p.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}
public partial class TenantDbContext
{
    public DbSet<ArtimationRunBatchIntent> ArtimationRunBatchIntents=>Set<ArtimationRunBatchIntent>();
    private void EnforceArtimationRunBatchIntentHistory()
    {
        if(ChangeTracker.Entries<ArtimationRunBatchIntent>().Any(e=>e.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Target-local batch intent and result are immutable.");
    }
}
