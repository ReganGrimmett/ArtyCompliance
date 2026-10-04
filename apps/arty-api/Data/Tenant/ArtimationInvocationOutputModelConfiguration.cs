using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationInvocationOutputModelConfiguration
{
    internal static void ConfigureArtimationInvocationOutputPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationInvocationOutputStage>(entity =>
        {
            entity.ToTable("artimation_invocation_output_stages", table =>
            {
                table.HasCheckConstraint("ck_artimation_output_stage_state",
                    "\"State\" IN ('Created','Uploading','Completing','Quarantined','Aborted','Expired')");
                table.HasCheckConstraint("ck_artimation_output_stage_integrity",
                    "\"ExpectedBytes\" > 0 AND \"PartSizeBytes\" > 0 AND \"PartCount\" BETWEEN 1 AND 10000 AND " +
                    "\"PartCount\" = ((\"ExpectedBytes\" - 1) / \"PartSizeBytes\") + 1 AND \"ExpiresAtUtc\" > \"AdmittedAtUtc\" AND " +
                    "\"WorkloadBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND " +
                    "\"WorkloadIdentityFingerprint\" ~ '^[0-9a-f]{64}$' AND " +
                    "\"StorageBindingFingerprint\" ~ '^[0-9a-f]{64}$' AND \"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$'");
                table.HasCheckConstraint("ck_artimation_output_stage_completion",
                    "(\"State\" IN ('Created','Uploading','Completing') AND \"CompletedAtUtc\" IS NULL) OR " +
                    "(\"State\" IN ('Quarantined','Aborted','Expired') AND \"CompletedAtUtc\" IS NOT NULL AND \"CompletedAtUtc\" >= \"AdmittedAtUtc\")");
            });
            entity.HasKey(value => value.Id);
            entity.Property(value => value.AdmissionJson).HasColumnType("jsonb").IsRequired();
            foreach (var name in new[] { nameof(ArtimationInvocationOutputStage.WorkloadIdentityFingerprint),
                nameof(ArtimationInvocationOutputStage.StorageBindingFingerprint), nameof(ArtimationInvocationOutputStage.AdmissionFingerprint) })
                entity.Property<string>(name).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.OutputKey).HasMaxLength(128).IsRequired();
            entity.Property(value => value.State).HasMaxLength(20).IsRequired();
            entity.Property(value => value.ProviderSessionId).HasMaxLength(512);
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken().IsRequired();
            entity.HasIndex(value => value.UploadOperationId).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.InvocationId, value.OutputKey }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.State, value.ExpiresAtUtc });
            entity.HasOne<ArtimationExecutionBinding>().WithMany()
                .HasForeignKey(value => new { value.ExecutionBindingId, value.TargetOrganizationId, value.ExecutionId })
                .HasPrincipalKey(value => new { value.Id, value.TargetOrganizationId, value.ExecutionId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationJob>().WithMany()
                .HasForeignKey(value => new { value.JobId, value.TargetOrganizationId, value.ExecutionId, value.ExecutionBindingId })
                .HasPrincipalKey(value => new { value.Id, value.TargetOrganizationId, value.ExecutionId, value.ExecutionBindingId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationJobAttempt>().WithMany()
                .HasForeignKey(value => new { value.AttemptId, value.JobId, value.RunnerInstanceId })
                .HasPrincipalKey(value => new { value.Id, value.JobId, value.RunnerInstanceId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationActionInvocation>().WithMany()
                .HasForeignKey(value => new { value.InvocationId, value.JobId, value.AttemptId })
                .HasPrincipalKey(value => new { value.Id, value.JobId, value.AttemptId }).OnDelete(DeleteBehavior.Restrict);
            // Workload/storage bindings are central authority; no cross-database FK or caller credential row.
        });
        modelBuilder.Entity<ArtimationInvocationOutputPart>(entity =>
        {
            entity.ToTable("artimation_invocation_output_parts", table => table.HasCheckConstraint(
                "ck_artimation_output_part_integrity", "\"PartNumber\" BETWEEN 1 AND 10000 AND \"FileSizeBytes\" > 0 AND \"Sha256Hex\" ~ '^[0-9a-f]{64}$'"));
            entity.HasKey(value => value.Id);
            entity.Property(value => value.Sha256Hex).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ProviderETag).HasMaxLength(512).IsRequired();
            entity.HasIndex(value => new { value.StageId, value.PartNumber }).IsUnique();
            entity.HasOne<ArtimationInvocationOutputStage>().WithMany()
                .HasForeignKey(value => new { value.StageId, value.TargetOrganizationId })
                .HasPrincipalKey(value => new { value.Id, value.TargetOrganizationId }).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ArtimationInvocationOutputStageReceipt>(entity =>
        {
            entity.ToTable("artimation_invocation_output_stage_receipts", table => table.HasCheckConstraint(
                "ck_artimation_output_receipt_integrity", "\"SchemaVersion\" = 1 AND \"FileSizeBytes\" > 0 AND " +
                "\"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$' AND \"Sha256Hex\" ~ '^[0-9a-f]{64}$' AND \"PartsFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ReceiptFingerprint\" ~ '^[0-9a-f]{64}$'"));
            entity.HasKey(value => value.StageId);
            foreach (var name in new[] { nameof(ArtimationInvocationOutputStageReceipt.AdmissionFingerprint),
                nameof(ArtimationInvocationOutputStageReceipt.Sha256Hex), nameof(ArtimationInvocationOutputStageReceipt.PartsFingerprint), nameof(ArtimationInvocationOutputStageReceipt.ReceiptFingerprint) })
                entity.Property<string>(name).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ObjectKey).HasMaxLength(512).IsRequired();
            entity.Property(value => value.ObjectVersionId).HasMaxLength(512);
            entity.HasOne<ArtimationInvocationOutputStage>().WithOne()
                .HasForeignKey<ArtimationInvocationOutputStageReceipt>(value => new { value.StageId, value.TargetOrganizationId })
                .HasPrincipalKey<ArtimationInvocationOutputStage>(value => new { value.Id, value.TargetOrganizationId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}