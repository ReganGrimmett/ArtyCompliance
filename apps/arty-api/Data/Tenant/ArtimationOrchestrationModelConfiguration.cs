using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationOrchestrationModelConfiguration
{
    public static void
        ConfigureArtimationOrchestrationPersistence(
            this ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigureArtimationHumanReviewPersistence();
        modelBuilder.ConfigureArtimationInvocationPersistence();
        modelBuilder.ConfigureArtimationRunAdmissionPersistence();
        modelBuilder.ConfigureArtimationRunSchedulePersistence();
        modelBuilder.ConfigureArtimationRunScheduleOccurrencePersistence();
        modelBuilder.Entity<ArtimationJob>(
            entity =>
            {
                entity.ToTable(
                    "artimation_jobs");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.IdempotencyKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.BindingFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();
                entity.Property(
                        x => x.ExecutablePlanJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x => x.ExecutablePlanFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        x => x.WorkflowCompatibilityMode)
                    .HasMaxLength(50);

                entity.Property(
                        x => x.SchedulingLimitsJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x => x.InitialVariablesJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x => x.ExecutionContractFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        x => x.RuntimeContextFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(x => x.RunnerType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.CloudEnvironment)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.ExecutionBindingId)
                    .IsUnique();

                entity.HasIndex(x => x.ExecutionId)
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.IdempotencyKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(
                    x => new
                    {
                        x.State,
                        x.NextAttemptAtUtc
                    });

                entity.HasOne(x => x.ExecutionBinding)
                    .WithMany()
                    .HasForeignKey(
                        x => x.ExecutionBindingId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(x => x.Attempts)
                    .WithOne(x => x.Job)
                    .HasForeignKey(x => x.JobId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(x => x.Transitions)
                    .WithOne(x => x.Job)
                    .HasForeignKey(x => x.JobId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasMany(x => x.NodeStates)
                    .WithOne(x => x.Job)
                    .HasForeignKey(x => x.JobId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtimationJobNodeState>(
            entity =>
            {
                entity.ToTable(
                    "artimation_job_node_states");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.NodeId)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.NodeType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.SelectedSuccessorId)
                    .HasMaxLength(128);

                entity.Property(x => x.CheckpointJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.FailureCode)
                    .HasMaxLength(128);

                entity.Property(x => x.FailureMessage)
                    .HasMaxLength(2000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.JobId,
                            x.NodeId
                        })
                    .IsUnique();

                entity.HasIndex(x => x.State);

                entity.HasIndex(x => x.LastAttemptId);
            });
        modelBuilder.Entity<ArtimationJobAttempt>(
            entity =>
            {
                entity.ToTable("artimation_job_attempts", table => table.HasCheckConstraint(
                    "CK_artimation_attempt_workload_pin",
                    "(\"WorkloadBindingId\" IS NULL AND \"WorkloadIdentityFingerprint\" IS NULL) OR " +
                    "(\"WorkloadBindingId\" IS NOT NULL AND \"WorkloadBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid " +
                    "AND \"WorkloadIdentityFingerprint\" IS NOT NULL AND \"WorkloadIdentityFingerprint\" ~ '^[0-9a-f]{64}$')"));

                entity.HasKey(x => x.Id);

                entity.Property(x => x.WorkloadIdentityFingerprint).HasMaxLength(64).IsFixedLength();

                entity.Property(x => x.WorkloadClaimRequestFingerprint).HasMaxLength(64).IsFixedLength();
                entity.ToTable("artimation_job_attempts", table => table.HasCheckConstraint(
                    "CK_artimation_attempt_claim_request_pin",
                    "(\"WorkloadClaimRequestId\" IS NULL AND \"WorkloadClaimRequestFingerprint\" IS NULL) OR " +
                    "(\"WorkloadClaimRequestId\" IS NOT NULL AND \"WorkloadClaimRequestId\" <> '00000000-0000-0000-0000-000000000000'::uuid " +
                    "AND \"WorkloadClaimRequestFingerprint\" IS NOT NULL AND \"WorkloadClaimRequestFingerprint\" ~ '^[0-9a-f]{64}$' " +
                    "AND \"WorkloadBindingId\" IS NOT NULL AND \"WorkloadIdentityFingerprint\" IS NOT NULL)"));
                entity.HasIndex(x => new { x.WorkloadBindingId, x.WorkloadClaimRequestId })
                    .HasDatabaseName("UX_artimation_attempt_workload_claim_request")
                    .IsUnique().HasFilter("\"WorkloadClaimRequestId\" IS NOT NULL");

                entity.Property(
                        x =>
                            x.RunnerApplicationVersion)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.RunnerBuildSha256)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.FailureCode)
                    .HasMaxLength(128);

                entity.Property(x => x.FailureMessage)
                    .HasMaxLength(2000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.JobId,
                            x.AttemptNumber
                        })
                    .IsUnique();

                entity.HasIndex(x => x.LeaseToken)
                    .IsUnique();

                entity.HasIndex(
                    x => x.RunnerInstanceId);

                entity.HasIndex(
                    x => x.LeaseExpiresAtUtc);

                entity.HasIndex(
                    x => x.State);
            });

        modelBuilder.Entity<ArtimationJobTransition>(
            entity =>
            {
                entity.ToTable(
                    "artimation_job_transitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.FromState)
                    .HasMaxLength(30);

                entity.Property(x => x.ToState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ReasonCode)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.JobId,
                            x.SequenceNumber
                        })
                    .IsUnique();

                entity.HasIndex(x => x.AttemptId);

                entity.HasIndex(x => x.OccurredAtUtc);
            });
    }
}
