using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationInvocationModelConfiguration
{
    public static void ConfigureArtimationInvocationPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationActionInvocation>(entity =>
        {
            entity.ToTable("artimation_action_invocations", table =>
            {
                table.HasCheckConstraint("ck_artimation_invocation_state",
                    "\"State\" IN ('Running','Succeeded','Failed','InDoubt')");
                table.HasCheckConstraint("ck_artimation_invocation_version", "\"ActionVersion\" > 0");
                table.HasCheckConstraint("ck_artimation_invocation_outcome",
                    "(\"State\" = 'Running' AND \"CompletedAtUtc\" IS NULL AND \"OutputsJson\" IS NULL AND \"OutcomeFingerprint\" IS NULL) OR " +
                    "(\"State\" IN ('Succeeded','Failed') AND \"CompletedAtUtc\" IS NOT NULL AND \"CompletedAtUtc\" >= \"StartedAtUtc\" AND \"OutputsJson\" IS NOT NULL AND \"OutcomeFingerprint\" IS NOT NULL) OR " +
                    "(\"State\" = 'InDoubt' AND \"CompletedAtUtc\" IS NOT NULL AND \"CompletedAtUtc\" >= \"StartedAtUtc\" AND \"OutputsJson\" IS NULL AND \"OutcomeFingerprint\" IS NULL)");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.InvocationKey).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(x => x.FramePath).HasMaxLength(512).IsRequired();
            entity.Property(x => x.NodeId).HasMaxLength(128).IsRequired();
            entity.Property(x => x.ActionType).HasMaxLength(128).IsRequired();
            entity.Property(x => x.PlanFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(x => x.InputFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(x => x.InputsJson).HasColumnType("jsonb");
            entity.Property(x => x.OutcomeFingerprint).HasMaxLength(64).IsFixedLength();
            entity.Property(x => x.State).HasMaxLength(20).IsRequired();
            entity.Property(x => x.OutputsJson).HasColumnType("jsonb");
            entity.Property(x => x.FailureCode).HasMaxLength(128);
            entity.Property(x => x.FailureMessage).HasMaxLength(2000);
            entity.Property(x => x.ConcurrencyToken).IsConcurrencyToken().IsRequired();
            entity.HasIndex(x => new { x.JobId, x.InvocationKey }).IsUnique();
            entity.HasIndex(x => new { x.JobId, x.State });
            entity.HasOne(x => x.Job).WithMany().HasForeignKey(x => x.JobId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Attempt).WithMany().HasForeignKey(x => x.AttemptId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArtimationInvocationEvent>(entity =>
        {
            entity.ToTable("artimation_invocation_events", table =>
            {
                table.HasCheckConstraint("ck_artimation_invocation_event_sequence",
                    "(\"SequenceNumber\" = 1 AND \"State\" = 'Running') OR " +
                    "(\"SequenceNumber\" = 2 AND \"State\" IN ('Succeeded','Failed','InDoubt'))");
            });
            entity.HasKey(x => x.Id);
            entity.Property(x => x.State).HasMaxLength(20).IsRequired();
            entity.Property(x => x.OutcomeFingerprint).HasMaxLength(64).IsFixedLength();
            entity.HasIndex(x => new { x.InvocationId, x.SequenceNumber }).IsUnique();
            entity.HasOne(x => x.Invocation).WithMany().HasForeignKey(x => x.InvocationId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Attempt).WithMany().HasForeignKey(x => x.AttemptId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
