using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceOperationsChangeReviewModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        ConfigureNormalizedChanges(
            modelBuilder);

        ConfigureChangeReviews(
            modelBuilder);

        ConfigureRecipients(
            modelBuilder);

        ConfigureEvents(
            modelBuilder);

        // STEP240OBR32FC1_CLASSIFICATION_LINEAGE_MODEL
        ComplianceOperationsClassificationLineageModelConfiguration.Configure(modelBuilder);

    }

    private static void ConfigureNormalizedChanges(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceNormalizedChange>(
            entity =>
            {
                entity.ToTable(
                    "compliance_normalized_changes");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.IdempotencyKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ChangeType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.CategoryKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SubjectObjectKind)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.BeforeSnapshotJson)
                    .HasColumnType(
                        "jsonb");

                entity.Property(
                        value =>
                            value.AfterSnapshotJson)
                    .HasColumnType(
                        "jsonb");

                entity.Property(
                        value =>
                            value.TransitionFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ProcessingState)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ProcessingFailureCode)
                    .HasMaxLength(250);

                entity.Property(
                        value =>
                            value.ConcurrencyToken)
                    .IsConcurrencyToken();

                entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.IdempotencyKey
                            })
                    .IsUnique();

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.ProcessingState,
                            value.DetectedAtUtc
                        });

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.CategoryKey,
                            value.SubjectObjectId,
                            value.DetectedAtUtc
                        });

                entity.HasOne<ComplianceSourceBinding>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.SourceBindingId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceAutomationCondition>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.AutomationConditionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSoftwareGovernanceHistory>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.SoftwareGovernanceHistoryId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceServiceAccountGovernanceHistory>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.ServiceAccountGovernanceHistoryId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceObservation>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.BeforeObservationId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceObservation>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.TriggerObservationId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.ToTable(
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_normalized_changes_processing_state",
                            "\"ProcessingState\" IN ('Pending','Materialized','Suppressed','Failed')");

                        table.HasCheckConstraint(
                            "CK_compliance_normalized_changes_lineage",
                            ComplianceOperationsClassificationChangeContracts.ExtendLegacyLineage(
                                "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR " +
                            "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR " +
                            "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR " +
                            "(\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')"
                            ));
                    });
            });
    }

    private static void ConfigureChangeReviews(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceChangeReview>(
            entity =>
            {
                entity.ToTable(
                    "compliance_change_reviews");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.FriendlyNumber)
                    .HasMaxLength(32)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ChangeType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.CategoryKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SubjectObjectKind)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SourceKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SourceAuthorityKey)
                    .HasMaxLength(256)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.BeforeSnapshotJson)
                    .HasColumnType(
                        "jsonb");

                entity.Property(
                        value =>
                            value.AfterSnapshotJson)
                    .HasColumnType(
                        "jsonb");

                entity.Property(
                        value =>
                            value.Status)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.SupportCaseReference)
                    .HasMaxLength(500);

                entity.Property(
                        value =>
                            value.SupportCaseUrl)
                    .HasMaxLength(2000);

                entity.Property(
                        value =>
                            value.LinkedWorkKind)
                    .HasMaxLength(30);

                entity.Property(
                        value =>
                            value.DecisionReason)
                    .HasMaxLength(4000);

                entity.Property(
                        value =>
                            value.ConcurrencyToken)
                    .IsConcurrencyToken();

                entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.FriendlyNumber
                            })
                    .IsUnique();

                entity.HasIndex(
                        value =>
                            value.NormalizedChangeId)
                    .IsUnique();

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.Status,
                            value.DetectedAtUtc
                        });

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.CategoryKey,
                            value.DetectedAtUtc
                        });

                entity.HasOne<ComplianceNormalizedChange>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.NormalizedChangeId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceBinding>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.SourceBindingId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceAutomationCondition>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.AutomationConditionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSoftwareGovernanceHistory>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.SoftwareGovernanceHistoryId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceServiceAccountGovernanceHistory>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.ServiceAccountGovernanceHistoryId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceObservation>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.BeforeObservationId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ComplianceSourceObservation>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.TriggerObservationId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.ToTable(
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_compliance_change_reviews_status",
                            "\"Status\" IN ('Pending','Approved','Declined','Resolved')");

                        table.HasCheckConstraint(
                            "CK_compliance_change_reviews_lineage",
                            ComplianceOperationsClassificationChangeContracts.ExtendLegacyLineage(
                                "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NOT NULL AND \"TriggerObservationId\" IS NOT NULL) OR " +
                            "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NOT NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsAutomation' AND \"SourceAuthorityKey\" = 'System') OR " +
                            "(\"ServiceAccountGovernanceHistoryId\" IS NULL AND \"SoftwareGovernanceHistoryId\" IS NOT NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System') OR " +
                            "(\"ServiceAccountGovernanceHistoryId\" IS NOT NULL AND \"SoftwareGovernanceHistoryId\" IS NULL AND \"AutomationConditionId\" IS NULL AND \"SourceBindingId\" IS NULL AND \"BeforeObservationId\" IS NULL AND \"TriggerObservationId\" IS NULL AND \"SourceKey\" = 'ComplianceOperationsGovernance' AND \"SourceAuthorityKey\" = 'System')"
                            ));
                    });
            });
    }

    private static void ConfigureRecipients(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceChangeReviewRecipient>(
            entity =>
            {
                entity.ToTable(
                    "compliance_change_review_recipients");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.PrincipalKind)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.ResolutionSource)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        value =>
                            new
                            {
                                value.ChangeReviewId,
                                value.PrincipalKind,
                                value.PrincipalOrganizationId,
                                value.PrincipalId
                            })
                    .IsUnique();

                entity.HasIndex(
                    value =>
                        new
                        {
                            value.TargetOrganizationId,
                            value.PrincipalKind,
                            value.PrincipalId
                        });

                entity.HasOne<ComplianceChangeReview>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.ChangeReviewId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.ToTable(
                    table =>
                        table.HasCheckConstraint(
                            "CK_compliance_change_review_recipients_kind",
                            "\"PrincipalKind\" IN ('User','Role')"));
            });
    }

    private static void ConfigureEvents(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceChangeReviewEvent>(
            entity =>
            {
                entity.ToTable(
                    "compliance_change_review_events");

                entity.HasKey(
                    value =>
                        value.Id);

                entity.Property(
                        value =>
                            value.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(
                        value =>
                            value.AccessPath)
                    .HasMaxLength(50);

                entity.Property(
                        value =>
                            value.Designation)
                    .HasMaxLength(100);

                entity.Property(
                        value =>
                            value.Reason)
                    .HasMaxLength(4000);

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
                            value.ChangeReviewId,
                            value.OccurredAtUtc
                        });

                entity.HasOne<ComplianceChangeReview>()
                    .WithMany()
                    .HasForeignKey(
                        value =>
                            value.ChangeReviewId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
