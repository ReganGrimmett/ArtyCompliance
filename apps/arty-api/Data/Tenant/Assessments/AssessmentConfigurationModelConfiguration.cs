using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assessments;

public static class AssessmentConfigurationModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assessment>(
            entity =>
            {
                entity.HasIndex(
                    x => x.C3PaoOrganizationId);

                entity.HasIndex(
                    x => x.TenantReviewDueDate);

                entity.HasIndex(
                    x => x.ReadinessReviewDueDate);

                entity.HasIndex(
                    x => x.ArtifactDueDate);
            });

        modelBuilder.Entity<AssessmentAssessorAssignment>(
            entity =>
            {
                entity.ToTable(
                    "assessment_assessor_assignments");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.AssessorUserId,
                        x.IsActive
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.IsLead,
                        x.IsActive
                    });

                entity.HasOne(x => x.Assessment)
                    .WithMany(
                        x => x.AssessorAssignments)
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}