using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactStorageAdmissionModelConfiguration
{
    internal static void ConfigureArtifactStorageAdmissionPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactStorageAdmissionBudget>(entity =>
        {
            entity.ToTable("artifact_storage_admission_budgets", table => table.HasCheckConstraint(
                "ck_artifact_storage_budget_target", "\"TargetOrganizationId\" <> '00000000-0000-0000-0000-000000000000'::uuid"));
            entity.HasKey(value => value.TargetOrganizationId);
        });
        modelBuilder.Entity<ArtifactStorageAdmissionReservation>(entity =>
        {
            entity.ToTable("artifact_storage_admission_reservations", table =>
            {
                table.HasCheckConstraint("ck_artifact_storage_reservation_identity", "\"SchemaVersion\" = 1 AND \"ExpectedBytes\" > 0 AND " +
                    "\"OwnerResourceId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND " +
                    "\"OwnerId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND " +
                    "\"OperationId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND " +
                    "\"StorageBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND " +
                    "\"ExpectedSha256\" ~ '^[0-9a-f]{64}$' AND \"StorageBindingFingerprint\" ~ '^[0-9a-f]{64}$' AND \"OwnerFingerprint\" ~ '^[0-9a-f]{64}$' AND \"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$'");
                table.HasCheckConstraint("ck_artifact_storage_reservation_owner", "(\"OwnerKind\" = 'OrdinaryUpload' AND " +
                    "\"ArtifactUploadSessionId\" IS NOT NULL AND \"ArtifactUploadSessionId\" = \"OwnerId\" AND \"InvocationOutputStageId\" IS NULL) OR " +
                    "(\"OwnerKind\" = 'InvocationStage' AND \"InvocationOutputStageId\" IS NOT NULL AND \"InvocationOutputStageId\" = \"OwnerId\" AND " +
                    "\"ArtifactUploadSessionId\" IS NULL AND \"BatchId\" IS NULL)");
                table.HasCheckConstraint("ck_artifact_storage_reservation_state", "(\"State\" IN ('Reserved','CleanupPending') AND " +
                    "\"SettledAtUtc\" IS NULL AND \"ArtifactVersionId\" IS NULL) OR (\"State\" = 'Materialized' AND " +
                    "\"SettledAtUtc\" IS NOT NULL AND \"ArtifactVersionId\" IS NOT NULL) OR (\"State\" = 'Released' AND " +
                    "\"SettledAtUtc\" IS NOT NULL AND \"ArtifactVersionId\" IS NULL)");
            });
            entity.HasKey(value => value.Id);
            entity.Property(value => value.OwnerKind).HasMaxLength(20).IsRequired();
            entity.Property(value => value.State).HasMaxLength(20).IsRequired();
            foreach (var name in new[] { nameof(ArtifactStorageAdmissionReservation.ExpectedSha256),
                nameof(ArtifactStorageAdmissionReservation.StorageBindingFingerprint), nameof(ArtifactStorageAdmissionReservation.OwnerFingerprint), nameof(ArtifactStorageAdmissionReservation.AdmissionFingerprint) })
                entity.Property<string>(name).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken().IsRequired();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.OwnerKind, value.OwnerId }).IsUnique();
            // Ordinary callers may legitimately reuse OperationId for different Artifacts.
            entity.HasIndex(value => new { value.TargetOrganizationId, value.OwnerKind, value.OwnerResourceId, value.OperationId }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.State });
            entity.HasIndex(value => new { value.TargetOrganizationId, value.BatchId, value.State });
            entity.HasOne<ArtifactStorageAdmissionBudget>().WithMany().HasForeignKey(value => value.TargetOrganizationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtifactUploadSession>().WithMany()
                .HasForeignKey(value => new { value.ArtifactUploadSessionId, value.TargetOrganizationId })
                .HasPrincipalKey(value => new { value.Id, value.OrganizationId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationInvocationOutputStage>().WithMany()
                .HasForeignKey(value => new { value.InvocationOutputStageId, value.TargetOrganizationId })
                .HasPrincipalKey(value => new { value.Id, value.TargetOrganizationId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtifactVersion>().WithMany().HasForeignKey(value => value.ArtifactVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ArtifactStorageAdmissionSettlement>(entity =>
        {
            entity.ToTable("artifact_storage_admission_settlements", table =>
            {
                table.HasCheckConstraint("ck_artifact_storage_settlement_transition", "\"SequenceNumber\" BETWEEN 1 AND 2 AND " +
                    "((\"FromState\" = 'Reserved' AND \"ToState\" IN ('CleanupPending','Materialized')) OR " +
                    "(\"FromState\" = 'CleanupPending' AND \"ToState\" = 'Released'))");
                table.HasCheckConstraint("ck_artifact_storage_settlement_integrity", "\"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$' AND " +
                    "\"ObservationFingerprint\" ~ '^[0-9a-f]{64}$' AND \"SettlementFingerprint\" ~ '^[0-9a-f]{64}$'");
            });
            entity.HasKey(value => value.Id);
            foreach (var name in new[] { nameof(ArtifactStorageAdmissionSettlement.FromState), nameof(ArtifactStorageAdmissionSettlement.ToState) })
                entity.Property<string>(name).HasMaxLength(20).IsRequired();
            foreach (var name in new[] { nameof(ArtifactStorageAdmissionSettlement.AdmissionFingerprint),
                nameof(ArtifactStorageAdmissionSettlement.ObservationFingerprint), nameof(ArtifactStorageAdmissionSettlement.SettlementFingerprint) })
                entity.Property<string>(name).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.HasIndex(value => new { value.ReservationId, value.SequenceNumber }).IsUnique();
            entity.HasOne<ArtifactStorageAdmissionReservation>().WithMany()
                .HasForeignKey(value => new { value.ReservationId, value.TargetOrganizationId })
                .HasPrincipalKey(value => new { value.Id, value.TargetOrganizationId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtifactVersion>().WithMany().HasForeignKey(value => value.ArtifactVersionId).OnDelete(DeleteBehavior.Restrict);
        });
        // New sessions receive these exact pins; NULL legacy metadata is never backfilled.
        modelBuilder.Entity<ArtifactUploadSession>().Property<Guid?>("StorageBindingId");
        modelBuilder.Entity<ArtifactUploadSession>().Property<string?>("StorageBindingFingerprint").HasMaxLength(64).IsFixedLength();
        modelBuilder.Entity<ArtifactUploadSession>().ToTable("artifact_upload_sessions", table => table.HasCheckConstraint(
            "ck_artifact_upload_storage_pin", "(\"StorageBindingId\" IS NULL AND \"StorageBindingFingerprint\" IS NULL) OR " +
            "(\"StorageBindingId\" IS NOT NULL AND \"StorageBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND " +
            "\"StorageBindingFingerprint\" IS NOT NULL AND \"StorageBindingFingerprint\" ~ '^[0-9a-f]{64}$')"));
    }
}
