using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class AssessmentWorkflowModelConfiguration
{
    public static void ConfigureAssessmentWorkflowPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assessment>(
            entity =>
            {
                entity.Property(x => x.WorkflowState)
                    .HasMaxLength(50)
                    .HasDefaultValue("InProgress")
                    .IsRequired();

                entity.Property(
                        x => x.WorkflowSequenceNumber)
                    .HasDefaultValue(0)
                    .IsRequired();

                entity.Property(
                        x => x.ArchivedFromWorkflowState)
                    .HasMaxLength(50);

                entity.HasIndex(x => x.WorkflowState);

                entity.HasIndex(
                    x => x.WorkflowStateChangedAtUtc);
            });

        modelBuilder.Entity<AssessmentWorkflowTransition>(
            entity =>
            {
                entity.ToTable(
                    "assessment_workflow_transitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.FromState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ToState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.TransitionType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Reason)
                    .HasMaxLength(2000);

                entity.Property(x => x.Comment)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.OccurredAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.SequenceNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(x => x.ToState);

                entity.HasOne(x => x.Assessment)
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}