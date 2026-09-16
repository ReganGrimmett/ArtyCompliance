using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.ComplianceOperations;

public static class
    ComplianceOperationsScheduledReviewModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        ConfigureTemplateVersions(
            modelBuilder);

        ConfigureScheduleVersions(
            modelBuilder);

        ConfigureScheduleCursors(
            modelBuilder);

        ConfigureReviews(
            modelBuilder);

        ConfigureItems(
            modelBuilder);

        ConfigureRecipients(
            modelBuilder);

        ConfigureEvents(
            modelBuilder);
    }

    private static void ConfigureTemplateVersions(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReviewTemplateVersion>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_review_template_versions");

                    entity.HasKey(
                        value =>
                            value.Id);

                    entity.Property(
                            value =>
                                value.Name)
                        .HasMaxLength(200)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ScopeKey)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ResponsibilityArea)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.RecurrenceRule)
                        .HasMaxLength(2000)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.TimeZoneId)
                        .HasMaxLength(200)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.DefinitionFingerprint)
                        .HasMaxLength(64)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ScopeFilterJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ReminderOffsetsDaysJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.DefinitionJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.HasIndex(
                            value =>
                                new
                                {
                                    value.TargetOrganizationId,
                                    value.ReviewTemplateId,
                                    value.VersionNumber
                                })
                        .IsUnique();

                    entity.HasIndex(
                            value =>
                                new
                                {
                                    value.TargetOrganizationId,
                                    value.ReviewTemplateId,
                                    value.DefinitionFingerprint
                                })
                        .IsUnique();

                    entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.IsEnabled
                            });
                });
    }

    private static void ConfigureScheduleVersions(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReviewScheduleVersion>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_review_schedule_versions");

                    entity.HasKey(
                        value =>
                            value.Id);

                    entity.Property(
                            value =>
                                value.Name)
                        .HasMaxLength(200)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ScopeKey)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ResponsibilityArea)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.RecurrenceRule)
                        .HasMaxLength(2000)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.TimeZoneId)
                        .HasMaxLength(200)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.DefinitionFingerprint)
                        .HasMaxLength(64)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ScopeFilterJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.DefinitionJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.HasIndex(
                            value =>
                                new
                                {
                                    value.TargetOrganizationId,
                                    value.ReviewScheduleId,
                                    value.VersionNumber
                                })
                        .IsUnique();

                    entity.HasIndex(
                            value =>
                                new
                                {
                                    value.TargetOrganizationId,
                                    value.ReviewScheduleId,
                                    value.DefinitionFingerprint
                                })
                        .IsUnique();

                    entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.IsEnabled
                            });
                    entity.HasOne<
                            ComplianceScheduledReviewTemplateVersion>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.TemplateVersionId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }

    private static void ConfigureScheduleCursors(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReviewScheduleCursor>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_review_schedule_cursors");

                    entity.HasKey(
                        value =>
                            value.Id);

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
                                    value.ReviewScheduleId
                                })
                        .IsUnique();

                    entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.NextOccurrenceAtUtc
                            });

                    entity.HasOne<
                            ComplianceScheduledReviewScheduleVersion>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.CurrentScheduleVersionId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }

    private static void ConfigureReviews(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReview>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_reviews",
                        table =>
                        {
                            table.HasCheckConstraint(
                                "CK_compliance_scheduled_reviews_status",
                                "\"Status\" IN ('Pending','InProgress','Completed','Cancelled')");
                        });

                    entity.HasKey(
                        value =>
                            value.Id);

                    entity.Property(
                            value =>
                                value.FriendlyNumber)
                        .HasMaxLength(50)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.OccurrenceKey)
                        .HasMaxLength(100)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.Title)
                        .HasMaxLength(500)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ScopeKey)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ResponsibilityArea)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.Status)
                        .HasMaxLength(50)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.AttestedAccessPath)
                        .HasMaxLength(50);

                    entity.Property(
                            value =>
                                value.AttestedDesignation)
                        .HasMaxLength(100);

                    entity.Property(
                            value =>
                                value.AttestationSnapshotFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength();

                    entity.Property(
                            value =>
                                value.AttestationJson)
                        .HasColumnType(
                            "jsonb");

                    entity.Property(
                            value =>
                                value.ConcurrencyToken)
                        .IsConcurrencyToken()
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.ReminderOffsetsDaysJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.EscalateDaysPastDue);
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
                                new
                                {
                                    value.TargetOrganizationId,
                                    value.ReviewScheduleId,
                                    value.OccurrenceKey
                                })
                        .IsUnique();

                    entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.Status,
                                value.DueAtUtc
                            });

                    entity.HasIndex(
                        value =>
                            value.AssignedReviewerUserId);

                    entity.HasOne<
                            ComplianceScheduledReviewScheduleVersion>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.ScheduleVersionId)
                        .OnDelete(
                            DeleteBehavior.Restrict);

                    entity.HasOne<
                            ComplianceScheduledReviewTemplateVersion>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.TemplateVersionId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }

    private static void ConfigureItems(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReviewItem>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_review_items",
                        table =>
                        {
                            table.HasCheckConstraint(
                                "CK_compliance_scheduled_review_items_disposition",
                                "\"Disposition\" IN ('Pending','Approved','Exception')");

                            table.HasCheckConstraint(
                                "CK_compliance_scheduled_review_items_exception_reason",
                                "\"Disposition\" <> 'Exception' OR NULLIF(BTRIM(\"DispositionReason\"), '') IS NOT NULL");

                            table.HasCheckConstraint(
                                "CK_compliance_scheduled_review_items_remediation",
                                "(\"LinkedWorkKind\" IS NULL AND \"LinkedWorkId\" IS NULL) OR (\"Disposition\" = 'Exception' AND \"LinkedWorkKind\" IN ('Task','Finding','POAM') AND \"LinkedWorkId\" IS NOT NULL)");
                        });

                    entity.HasKey(
                        value =>
                            value.Id);

                    entity.Property(
                            value =>
                                value.ScopeKey)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.SubjectKind)
                        .HasMaxLength(80)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.SnapshotFingerprint)
                        .HasMaxLength(64)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.SnapshotJson)
                        .HasColumnType(
                            "jsonb")
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.Disposition)
                        .HasMaxLength(50)
                        .IsRequired();

                    entity.Property(
                            value =>
                                value.DispositionReason)
                        .HasMaxLength(4000);

                    entity.Property(
                            value =>
                                value.DispositionDetailsJson)
                        .HasColumnType(
                            "jsonb");

                    entity.Property(
                            value =>
                                value.LinkedWorkKind)
                        .HasMaxLength(50);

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
                                value.ConcurrencyToken)
                        .IsConcurrencyToken()
                        .IsRequired();

                    entity.HasIndex(
                            value =>
                                new
                                {
                                    value.TargetOrganizationId,
                                    value.ScheduledReviewId,
                                    value.SubjectKind,
                                    value.SubjectObjectId
                                })
                        .IsUnique();

                    entity.HasIndex(
                        value =>
                            new
                            {
                                value.TargetOrganizationId,
                                value.ScheduledReviewId,
                                value.Disposition
                            });

                    entity.HasOne<
                            ComplianceScheduledReview>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.ScheduledReviewId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }

    private static void ConfigureRecipients(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReviewRecipient>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_review_recipients",
                        table =>
                        {
                            table.HasCheckConstraint(
                                "CK_compliance_scheduled_review_recipients_kind",
                                "\"PrincipalKind\" IN ('User','Role')");
                        });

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
                                    value.TargetOrganizationId,
                                    value.ScheduledReviewId,
                                    value.PrincipalKind,
                                    value.PrincipalOrganizationId,
                                    value.PrincipalId
                                })
                        .IsUnique();

                    entity.HasOne<
                            ComplianceScheduledReview>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.ScheduledReviewId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }

    private static void ConfigureEvents(
        ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ComplianceScheduledReviewEvent>(
                entity =>
                {
                    entity.ToTable(
                        "compliance_scheduled_review_events",
                        table =>
                        {
                            table.HasCheckConstraint(
                                "CK_compliance_scheduled_review_events_type",
                                "\"EventType\" IN ('Generated','Viewed','ItemDispositioned','BulkDispositioned','Attested','Cancelled')");
                        });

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
                                value.ScheduledReviewId,
                                value.OccurredAtUtc
                            });

                    entity.HasIndex(
                        value =>
                            value.ScheduledReviewItemId);

                    entity.HasOne<
                            ComplianceScheduledReview>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.ScheduledReviewId)
                        .OnDelete(
                            DeleteBehavior.Restrict);

                    entity.HasOne<
                            ComplianceScheduledReviewItem>()
                        .WithMany()
                        .HasForeignKey(
                            value =>
                                value.ScheduledReviewItemId)
                        .OnDelete(
                            DeleteBehavior.Restrict);
                });
    }
}