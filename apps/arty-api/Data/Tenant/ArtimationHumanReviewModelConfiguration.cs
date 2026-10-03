using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationHumanReviewModelConfiguration
{
    // STEP241D5EC_REVIEW_MODEL
    public static void ConfigureArtimationHumanReviewPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationHumanReviewRequest>(entity =>
        {
            entity.ToTable("artimation_human_review_requests");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.NodeId).HasMaxLength(128).IsRequired();
            entity.Property(value => value.FramePath)
                .HasMaxLength(ArtimationHumanReviewRules.MaximumFramePathLength).IsRequired();
            entity.Property(value => value.FrameFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ExecutablePlanFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.RuntimeContextFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.CauseFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.RequestFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken();
            // Index a bounded hash, not an arbitrarily long UTF-8 frame path.
            // Service-side replay still compares the exact frame and all pins.
            entity.HasIndex(value => new { value.JobId, value.FrameFingerprint }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.RequestedAtUtc });
            entity.HasOne<ArtimationJob>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.JobId, value.ExecutionId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id, value.ExecutionId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationJobAttempt>().WithMany()
                .HasForeignKey(value => new { value.JobId, value.AttemptId })
                .HasPrincipalKey(value => new { value.JobId, value.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArtimationHumanReviewDecision>(entity =>
        {
            entity.ToTable("artimation_human_review_decisions", table =>
                table.HasCheckConstraint("ck_artimation_human_review_decision_kind",
                    "\"Decision\" IN ('Continue', 'Reject', 'Cancel')"));
            entity.HasKey(value => value.Id);
            entity.Property(value => value.RequestFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.DecisionFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(value => value.Decision).HasMaxLength(20).IsRequired();
            entity.Property(value => value.Reason)
                .HasMaxLength(ArtimationHumanReviewRules.MaximumReasonLength).IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired();
            entity.Property(value => value.Designation).HasMaxLength(50);
            // A review has at most one immutable disposition. A duplicate key
            // does not automatically mean success; compare exact intent first.
            entity.HasIndex(value => value.RequestId).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.IdempotencyKey }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.DecidedAtUtc });
            entity.HasOne<ArtimationHumanReviewRequest>().WithMany()
                .HasForeignKey(value => new
                {
                    value.TargetOrganizationId, value.JobId, value.RequestId, value.RequestFingerprint
                })
                .HasPrincipalKey(value => new
                {
                    value.TargetOrganizationId, value.JobId, value.Id, value.RequestFingerprint
                })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
