using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Execution;

public static class
    AssessmentObjectiveOperationalModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            AssessmentObjectiveOperationalState>(
            entity =>
            {
                entity.ToTable(
                    "assessment_objective_operational_states",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_assessment_objective_operational_state_trending",
                            "\"TrendingDetermination\" IS NULL OR \"TrendingDetermination\" IN ('NotSet', 'Met', 'NotMet', 'NotApplicable')");

                table.HasCheckConstraint(
                    "CK_assessment_objective_operational_state_implementation_schema",
                    "\"ImplementationStatementSchemaVersion\" IS NULL OR \"ImplementationStatementSchemaVersion\" > 0");
table.HasCheckConstraint(
                            "CK_assessment_objective_operational_state_summary_schema",
                            "\"SummaryNotesSchemaVersion\" IS NULL OR \"SummaryNotesSchemaVersion\" > 0");

                        table.HasCheckConstraint(
                            "CK_assessment_objective_operational_state_c3pao_notes_schema",
                            "\"C3PaoAssessmentNotesSchemaVersion\" IS NULL OR \"C3PaoAssessmentNotesSchemaVersion\" > 0");
                    });

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x =>
                            x.TrendingDetermination)
                    .HasMaxLength(
                        32);

                entity.Property(
                        x =>
                            x.ImplementationStatement)
                    .HasMaxLength(
                        16000);

            entity.Property(
                    x =>
                        x.ImplementationStatementJson)
                .HasColumnType(
                    "text");
                entity.Property(
                        x =>
                            x.SummaryNotesJson)
                    .HasColumnType(
                        "text");

                entity.Property(
                        x =>
                            x.C3PaoAssessmentNotesJson)
                    .HasColumnType(
                        "text");

                entity.Property(
                        x =>
                            x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.AssessmentId,
                                x.AssessmentFrameworkNodeId
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_objective_operational_state_assessment_node");

                entity.HasIndex(
                    x =>
                        x.AssessmentFrameworkNodeId);

                entity.HasIndex(
                    x =>
                        x.UpdatedAtUtc);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentId)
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
            AssessmentObjectivePreparationStatus>(
            entity =>
            {
                entity.ToTable(
                    "assessment_objective_preparation_statuses",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_assessment_objective_preparation_status_value",
                            "\"Status\" IN ('NotSet', 'Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");
                    });

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.Status)
                    .HasMaxLength(
                        50)
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.ObjectiveOperationalStateId,
                                x.Status
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_objective_preparation_status_state_value");

                entity.HasOne(
                        x =>
                            x.ObjectiveOperationalState)
                    .WithMany(
                        x =>
                            x.PreparationStatuses)
                    .HasForeignKey(
                        x =>
                            x.ObjectiveOperationalStateId)
                    .OnDelete(
                        DeleteBehavior.Cascade);
            });

        modelBuilder.Entity<
            AssessmentObjectiveC3PaoEvidenceStatus>(
            entity =>
            {
                entity.ToTable(
                    "assessment_objective_c3pao_evidence_statuses",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_assessment_objective_c3pao_evidence_status_value",
                            "\"Status\" IN ('NotSet', 'Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");
                    });

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.Status)
                    .HasMaxLength(
                        50)
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.ObjectiveOperationalStateId,
                                x.Status
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_objective_c3pao_evidence_status_state_value");

                entity.HasOne(
                        x =>
                            x.ObjectiveOperationalState)
                    .WithMany(
                        x =>
                            x.C3PaoEvidenceStatuses)
                    .HasForeignKey(
                        x =>
                            x.ObjectiveOperationalStateId)
                    .OnDelete(
                        DeleteBehavior.Cascade);
            });

        modelBuilder.Entity<
            AssessmentObjectiveOperationalRevision>(
            entity =>
            {
                entity.ToTable(
                    "assessment_objective_operational_revisions");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x =>
                            x.EventType)
                    .HasMaxLength(
                        100)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.BeforeJson)
                    .HasColumnType(
                        "text");

                entity.Property(
                        x =>
                            x.AfterJson)
                    .HasColumnType(
                        "text");

                entity.Property(
                        x =>
                            x.AccessPath)
                    .HasMaxLength(
                        50)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.Designation)
                    .HasMaxLength(
                        50);

                entity.HasIndex(
                    x =>
                        x.AssessmentId);

                entity.HasIndex(
                    x =>
                        x.AssessmentFrameworkNodeId);

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.AssessmentFrameworkNodeId,
                            x.OccurredAtUtc
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.OccurredAtUtc
                        });

                entity.HasOne(
                        x =>
                            x.ObjectiveOperationalState)
                    .WithMany(
                        x =>
                            x.Revisions)
                    .HasForeignKey(
                        x =>
                            x.ObjectiveOperationalStateId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentId)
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
    }
}