using Arty.Api.Data.Tenant.Findings;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceOperationsAutomationModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(
            modelBuilder);

        modelBuilder.Entity<ComplianceAutomationCondition>(
            entity =>
            {
                entity.ToTable(
                    "compliance_automation_conditions",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_automation_condition_state",
                            "\"State\" IN ('Active','Resolved')");

                        table.HasCheckConstraint(
                            "CK_compliance_automation_condition_version",
                            "\"Version\" > 0");
                    });

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.ConditionKey)
                    .HasMaxLength(300)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.RuleKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SubjectKind)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.RelatedObjectKind)
                    .HasMaxLength(100);

                entity.Property(
                        value =>
                            value.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.LastEvidenceFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        value =>
                            value.LastDetailsJson)
                    .HasColumnType(
                        "jsonb")
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.ConditionKey
                            })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_compliance_automation_condition_key");

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.State,
                            value.RuleKey
                        });

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.SubjectKind,
                            value.SubjectObjectId
                        });

                entity.HasIndex(
                    value =>
                        value.FindingId);

                entity.HasOne<AssessmentFinding>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.FindingId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ComplianceAutomationConditionEvent>(
            entity =>
            {
                entity.ToTable(
                    "compliance_automation_condition_events");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.EventType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.RuleKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SubjectKind)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.RelatedObjectKind)
                    .HasMaxLength(100);

                entity.Property(
                        value =>
                            value.DetailsJson)
                    .HasColumnType(
                        "jsonb")
                    .IsRequired();

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.OccurredAtUtc
                        });

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.AutomationConditionId,
                            value.OccurredAtUtc
                        });

                entity.HasIndex(
                    value =>
                        value.FindingId);

                entity.HasOne<ComplianceAutomationCondition>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.AutomationConditionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<AssessmentFinding>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.FindingId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}