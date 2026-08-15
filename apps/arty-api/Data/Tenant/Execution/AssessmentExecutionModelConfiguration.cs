using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public static class AssessmentExecutionModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            AssessmentExecutionNodeState>(
            entity =>
            {
                entity.ToTable(
                    "assessment_execution_node_states");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x => x.ImplementationStatement)
                    .HasMaxLength(16000);

                entity.Property(
                        x => x.AssessmentNotes)
                    .HasMaxLength(8000);

                entity.Property(
                        x => x.DeterminationRationale)
                    .HasMaxLength(8000);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_execution_node_state_node");

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentExecutionNodeHistory>(
            entity =>
            {
                entity.ToTable(
                    "assessment_execution_node_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.BeforeJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.AfterJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                    x =>
                        x.AssessmentFrameworkNodeId);

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.AssessmentFrameworkNodeId,
                            x.CreatedAtUtc
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.CreatedAtUtc
                        });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentExecutionNodeState>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ExecutionNodeStateId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}